using System;
using System.Collections.Generic;

namespace DroneVision.Core
{
    public enum OperatorHint { None = 0, ComeCloser = 1, MoveToCenter = 2 }

    public struct OperatorResult
    {
        /// <summary>Index of the player among the poses, or -1.</summary>
        public int Index;
        public OperatorHint Hint;
        /// <summary>A player was (re)acquired this frame.</summary>
        public bool Acquired;
        /// <summary>The (re)acquired player is the remembered previous player (keep their lock).</summary>
        public bool Returned;
    }

    /// <summary>
    /// Exhibition-hardened single-player Foreground Locker (OperatorTracker).
    /// Locks strictly onto ONE foreground player standing directly in front of the camera/TV:
    ///   1. Pose NMS Deduplication: collapses overlapping/split MediaPipe ghost detections on the same person.
    ///   2. Frontal &amp; Depth-Dominant Podium Gate: rejects hallway passersby (minOperatorScale), sideways/back-turned
    ///      visitors, and anyone smaller than foregroundDominanceRatio (78%) of the closest foreground person.
    ///   3. Acquisition Stability Dwell: requires a new visitor to stand stably inside the central podium
    ///      (acquireConfirmMs) before acquiring, eliminating walk-by flickers while allowing instant returning reclaim.
    ///   4. Zero-Drift Crowd-Freeze Anti-Hijack: freezes clothing colour + foreground anchor scale completely when
    ///      2+ people are present, tightens jump gates, enforces anti-shrink &amp; vertical-Y vetoes, and applies an
    ///      active podium leash so a departing player hands off cleanly to the next visitor.
    ///   5. True Steering-Wheel Geometry Gate: requires realistic 2D wrist separation centered on torso so clasped
    ///      hands or bystanders holding phones never trigger steering intent.
    /// </summary>
    public sealed class OperatorTracker
    {
        private readonly DroneConfig _cfg;
        private readonly List<PoseMeasure> _ms = new List<PoseMeasure>(4);
        private readonly List<bool> _ok = new List<bool>(4);
        private readonly List<bool> _handsUp = new List<bool>(4);
        private readonly List<bool> _suppressed = new List<bool>(4);
        private readonly List<double> _facingScore = new List<double>(4);
        private readonly double[] _sig = new double[3];

        public bool Active { get; private set; }
        private double _cx, _cy, _sw, _anchorSw, _vx, _vy, _lastT;
        private bool _hasSig;
        private int _sigFrames;
        private bool _wasHoldingHands;

        // Pending new-visitor stability dwell (prevents 1-frame walk-by hijacks)
        private bool _hasPend;
        private double _pendX, _pendY, _pendSw, _pendSince, _pendLastT;

        // The player who was briefly lost/occluded, remembered until resetMs
        private bool _hasMem;
        private readonly double[] _memSig = new double[3];
        private double _memSw, _memT;
        private int _memSigFrames;

        public OperatorTracker(DroneConfig cfg)
        {
            _cfg = cfg;
            Reset();
        }

        /// <summary>Forget the player completely (new exhibition visitor).</summary>
        public void Reset()
        {
            Drop();
            _hasMem = false;
            _hasPend = false;
        }

        private void Drop()
        {
            Active = false;
            _cx = _cy = _sw = _anchorSw = _vx = _vy = _lastT = 0;
            _hasSig = false;
            _sigFrames = 0;
            _wasHoldingHands = false;
            _hasPend = false;
        }

        /// <summary>Distance between two clothing-colour signatures (r,g,b 0..1): chromaticity + brightness.</summary>
        public static double ColorDistance(double ar, double ag, double ab, double br, double bg, double bb)
        {
            double sa = ar + ag + ab + 0.001, sb = br + bg + bb + 0.001;
            double dr = ar / sa - br / sb, dg = ag / sa - bg / sb;
            double la = sa / 3 + 0.05, lb = sb / 3 + 0.05;
            return Math.Sqrt(dr * dr + dg * dg) * 2 + Math.Abs(Math.Log(la / lb)) * 0.35;
        }

        private static bool EvaluateFacing(PoseFrame frame, PoseMeasure m, DroneConfig cfg, out double facingScore)
        {
            facingScore = 1.0;
            if (frame == null) return false;
            if (m.HasTorso && m.ShoulderWidth / m.TorsoLen < cfg.minFacing)
                return false;

            Landmark ls = frame.Landmarks[PoseFrame.LShoulder];
            Landmark rs = frame.Landmarks[PoseFrame.RShoulder];
            Landmark nose = frame.Landmarks[PoseFrame.Nose];

            // Reject back-turned people when head area is comfortably inside the camera frame
            if (ls.Y > 0.15 && rs.Y > 0.15 && nose.Visibility < 0.35)
                return false;

            // Favor true front-facing posture (raw unmirrored webcam has LShoulder.X > RShoulder.X and nose between shoulders)
            if (nose.Visibility >= 0.50)
            {
                double minSx = Math.Min(ls.X, rs.X) - 0.15 * m.Scale;
                double maxSx = Math.Max(ls.X, rs.X) + 0.15 * m.Scale;
                bool noseCentered = nose.X >= minSx && nose.X <= maxSx;
                bool naturalFacing = ls.X > rs.X;
                facingScore = noseCentered ? (naturalFacing ? 1.0 : 0.85) : 0.65;
            }
            else
            {
                facingScore = 0.72;
            }
            return true;
        }

        private static bool AreHandsRaised(PoseFrame frame, PoseMeasure m, DroneConfig cfg)
        {
            if (frame == null) return false;
            Landmark lw = frame.Landmarks[PoseFrame.LWrist];
            Landmark rw = frame.Landmarks[PoseFrame.RWrist];
            if (lw.Visibility < cfg.handVisibility || rw.Visibility < cfg.handVisibility)
                return false;
            if (lw.X < cfg.edgeMargin || lw.X > 1 - cfg.edgeMargin || lw.Y < cfg.edgeMargin || lw.Y > 1 - cfg.edgeMargin)
                return false;
            if (rw.X < cfg.edgeMargin || rw.X > 1 - cfg.edgeMargin || rw.Y < cfg.edgeMargin || rw.Y > 1 - cfg.edgeMargin)
                return false;

            double torso = m.HasTorso ? m.TorsoLen : m.ShoulderWidth / 0.68;
            bool lHeld = (lw.Y - m.CenterY) < cfg.holdLine * torso;
            bool rHeld = (rw.Y - m.CenterY) < cfg.holdLine * torso;
            if (!lHeld || !rHeld) return false;

            if (cfg.steeringWheelMode)
            {
                double aspect = frame.Aspect > 0.1 ? frame.Aspect : (16.0 / 9.0);
                double wdx = (lw.X - rw.X) * aspect;
                double wdy = lw.Y - rw.Y;
                double wDist = MathUtil.Hypot(wdx, wdy);
                double midX = ((lw.X + rw.X) * 0.5 - m.CenterX) * aspect;
                if (wDist < cfg.minWheelSpanRatio * m.ShoulderWidth || wDist > cfg.maxWheelSpanRatio * m.ShoulderWidth)
                    return false;
                if (Math.Abs(midX) > 1.30 * m.ShoulderWidth)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Suppress overlapping/duplicate MediaPipe detections on the same body (Pose NMS).
        /// Keeps the larger, higher-confidence pose and marks overlapping ghosts as suppressed.
        /// </summary>
        private int ApplyPoseNms(IList<PoseFrame> poses, double aspect)
        {
            int n = poses.Count;
            _suppressed.Clear();
            for (int i = 0; i < n; i++) _suppressed.Add(false);

            for (int i = 0; i < n; i++)
            {
                if (!_ok[i] || _suppressed[i]) continue;
                PoseMeasure mi = _ms[i];
                double qi = mi.Scale * (poses[i].Landmarks[PoseFrame.LShoulder].Visibility + poses[i].Landmarks[PoseFrame.RShoulder].Visibility);

                for (int j = i + 1; j < n; j++)
                {
                    if (!_ok[j] || _suppressed[j]) continue;
                    PoseMeasure mj = _ms[j];
                    double dx = (mi.CenterX - mj.CenterX) * aspect;
                    double dy = mi.CenterY - mj.CenterY;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    double refSw = Math.Max(0.01, Math.Max(mi.ShoulderWidth, mj.ShoulderWidth));

                    if (dist < 0.48 * refSw)
                    {
                        double qj = mj.Scale * (poses[j].Landmarks[PoseFrame.LShoulder].Visibility + poses[j].Landmarks[PoseFrame.RShoulder].Visibility);
                        if (qi >= qj) _suppressed[j] = true;
                        else { _suppressed[i] = true; break; }
                    }
                }
            }

            int distinct = 0;
            for (int i = 0; i < n; i++)
                if (_ok[i] && !_suppressed[i]) distinct++;
            return distinct;
        }

        private void Take(PoseMeasure m, ColorSig sig, bool handsUp, double t, bool fresh, bool singleCandidate)
        {
            if (fresh)
            {
                _vx = 0; _vy = 0;
                _sw = m.ShoulderWidth;
                _anchorSw = m.ShoulderWidth;
                _hasSig = sig.Valid;
                if (sig.Valid) { _sig[0] = sig.R; _sig[1] = sig.G; _sig[2] = sig.B; }
                _sigFrames = sig.Valid ? 1 : 0;
                _wasHoldingHands = handsUp;
                _hasPend = false;
            }
            else
            {
                double dt = t - _lastT;
                if (dt > 0)
                {
                    double vxNew = (m.CenterX - _cx) / dt;
                    double vyNew = (m.CenterY - _cy) / dt;
                    // Dampen velocity harder during crowds so jitter never slingshots onto a neighbor
                    double vAlpha = singleCandidate ? 0.45 : 0.25;
                    _vx = (1.0 - vAlpha) * _vx + vAlpha * vxNew;
                    _vy = (1.0 - vAlpha) * _vy + vAlpha * vyNew;
                }
                _sw = singleCandidate ? (0.65 * _sw + 0.35 * m.ShoulderWidth) : (0.82 * _sw + 0.18 * m.ShoulderWidth);

                // ZERO-DRIFT CROWD FREEZE: when another person is in view, freeze foreground anchor & clothing template!
                if (singleCandidate)
                {
                    _anchorSw = 0.92 * _anchorSw + 0.08 * m.ShoulderWidth;
                    if (sig.Valid)
                    {
                        if (_hasSig)
                        {
                            _sig[0] = 0.90 * _sig[0] + 0.10 * sig.R;
                            _sig[1] = 0.90 * _sig[1] + 0.10 * sig.G;
                            _sig[2] = 0.90 * _sig[2] + 0.10 * sig.B;
                        }
                        else
                        {
                            _sig[0] = sig.R; _sig[1] = sig.G; _sig[2] = sig.B;
                            _hasSig = true;
                        }
                        _sigFrames++;
                    }
                }
                else if (!_hasSig && sig.Valid)
                {
                    // Allow initial signature capture if we didn't have one yet, but never overwrite an established one in a crowd
                    _sig[0] = sig.R; _sig[1] = sig.G; _sig[2] = sig.B;
                    _hasSig = true;
                    _sigFrames = 1;
                }
                _wasHoldingHands = handsUp;
            }
            _cx = m.CenterX;
            _cy = m.CenterY;
            _lastT = t;
        }

        /// <param name="sigs">clothing signatures, same order as poses (may be null)</param>
        public OperatorResult Update(IList<PoseFrame> poses, IList<ColorSig> sigs, double aspect, double t)
        {
            DroneConfig cfg = _cfg;
            int n = poses.Count;
            _ms.Clear();
            _ok.Clear();
            _handsUp.Clear();
            _facingScore.Clear();
            for (int i = 0; i < n; i++)
            {
                PoseMeasure m;
                bool ok = DroneTracker.Measure(poses[i], cfg, out m);
                double fScore = 1.0;
                if (ok) ok = EvaluateFacing(poses[i], m, cfg, out fScore);
                _ms.Add(m);
                _ok.Add(ok);
                _facingScore.Add(fScore);
                _handsUp.Add(ok && AreHandsRaised(poses[i], m, cfg));
            }

            int distinctCount = ApplyPoseNms(poses, aspect > 0.1 ? aspect : (16.0 / 9.0));
            bool crowded = distinctCount >= 2;
            OperatorResult r = new OperatorResult { Index = -1, Hint = OperatorHint.None, Acquired = false, Returned = false };

            if (!Active)
            {
                if (_hasMem && t - _memT > cfg.resetMs) _hasMem = false;

                // 1. Returning player recognition (same clothing colour + foreground scale inside podium — instant reclaim)
                if (_hasMem)
                {
                    int back = -1;
                    double bestC = double.PositiveInfinity;
                    bool waiting = false;
                    for (int i = 0; i < n; i++)
                    {
                        if (!_ok[i] || _suppressed[i]) continue;
                        PoseMeasure m = _ms[i];
                        if (Math.Abs(m.CenterX - 0.5) > cfg.stageZone / 2) continue;
                        if (cfg.strictForegroundGate && m.Scale < cfg.minOperatorScale) continue;
                        double ratio = m.ShoulderWidth / _memSw;
                        if (ratio < cfg.scaleMin || ratio > cfg.scaleMax) continue;
                        ColorSig sig = SigAt(sigs, i);
                        if (!sig.Valid) { waiting = true; continue; }
                        double c = ColorDistance(sig.R, sig.G, sig.B, _memSig[0], _memSig[1], _memSig[2]);
                        if (c <= cfg.colorVeto && c < bestC) { bestC = c; back = i; }
                    }
                    if (back >= 0)
                    {
                        _hasMem = false;
                        _hasPend = false;
                        Active = true;
                        Take(_ms[back], SigAt(sigs, back), _handsUp[back], t, fresh: true, singleCandidate: !crowded);
                        _sig[0] = _memSig[0]; _sig[1] = _memSig[1]; _sig[2] = _memSig[2];
                        _hasSig = true;
                        _sigFrames = _memSigFrames;
                        r.Index = back;
                        r.Acquired = true;
                        r.Returned = true;
                        return r;
                    }
                    if (waiting) return r;
                }

                // 2. Acquire new active foreground player inside the central podium zone
                int inZone = 0;
                double maxForegroundScale = 0;
                for (int i = 0; i < n; i++)
                {
                    if (!_ok[i] || _suppressed[i]) continue;
                    PoseMeasure m = _ms[i];
                    if (Math.Abs(m.CenterX - 0.5) <= cfg.stageZone / 2)
                    {
                        inZone++;
                        if (m.Scale > maxForegroundScale) maxForegroundScale = m.Scale;
                    }
                }

                bool sizeGate = cfg.strictForegroundGate || inZone > 1;
                double dominanceFloor = maxForegroundScale * Math.Max(0.5, Math.Min(0.95, cfg.foregroundDominanceRatio));
                int best = -1;
                double bestScore = double.NegativeInfinity;
                bool far = false, off = false;

                for (int i = 0; i < n; i++)
                {
                    if (!_ok[i] || _suppressed[i]) continue;
                    PoseMeasure m = _ms[i];
                    if (Math.Abs(m.CenterX - 0.5) > cfg.stageZone / 2) { off = true; continue; }
                    if (sizeGate && m.Scale < cfg.minOperatorScale) { far = true; continue; }

                    // King-of-the-Foreground hard dominance gate: a background visitor can NEVER outscore the foreground player
                    if (inZone > 1 && m.Scale < dominanceFloor) { far = true; continue; }

                    // Depth-first, center-dominant scoring (hands boost acts only as tiebreaker among same-depth peers)
                    double proximity = Math.Pow(Math.Max(0.01, m.Scale), 2.2);
                    double centerWeight = Math.Max(0.08, 1.0 - 2.1 * Math.Abs(m.CenterX - 0.5));
                    double centerPow = Math.Pow(centerWeight, 1.6);
                    double intentBoost = _handsUp[i] ? cfg.intentHandsBoost : 1.0;
                    double score = proximity * centerPow * _facingScore[i] * intentBoost;

                    if (score > bestScore) { bestScore = score; best = i; }
                }

                if (best < 0)
                {
                    _hasPend = false;
                    r.Hint = off ? OperatorHint.MoveToCenter : far ? OperatorHint.ComeCloser : OperatorHint.None;
                    return r;
                }

                // Acquisition stability dwell: require the new visitor to stand stably in the central podium
                // (prevents quick walk-bys or brief occluders from ever stealing acquisition!)
                double confirmMs = _hasMem ? Math.Max(cfg.acquireConfirmMs, 450.0) : cfg.acquireConfirmMs;
                PoseMeasure bm = _ms[best];
                if (confirmMs > 0)
                {
                    bool samePending = _hasPend && (t - _pendLastT) <= 350.0;
                    if (samePending)
                    {
                        double pdx = (bm.CenterX - _pendX) * aspect;
                        double pdy = bm.CenterY - _pendY;
                        double pDist = Math.Sqrt(pdx * pdx + pdy * pdy) / Math.Max(0.01, _pendSw);
                        double pRatio = bm.ShoulderWidth / Math.Max(0.01, _pendSw);
                        samePending = pDist <= 0.45 && pRatio >= 0.78 && pRatio <= 1.28;
                    }

                    if (!samePending)
                    {
                        _hasPend = true;
                        _pendX = bm.CenterX;
                        _pendY = bm.CenterY;
                        _pendSw = bm.ShoulderWidth;
                        _pendSince = t;
                        _pendLastT = t;
                        return r;
                    }

                    _pendX = 0.65 * _pendX + 0.35 * bm.CenterX;
                    _pendY = 0.65 * _pendY + 0.35 * bm.CenterY;
                    _pendSw = 0.65 * _pendSw + 0.35 * bm.ShoulderWidth;
                    _pendLastT = t;
                    if (t - _pendSince < confirmMs)
                        return r;
                }

                _hasMem = false;
                _hasPend = false;
                Active = true;
                Take(bm, SigAt(sigs, best), _handsUp[best], t, fresh: true, singleCandidate: !crowded);
                r.Index = best;
                r.Acquired = true;
                return r;
            }

            // 3. Active Tracking with Exhibition Zero-Drift Anti-Hijack Protection
            double dt = t - _lastT;
            double horizon = crowded ? 120.0 : 380.0;
            double px = _cx + _vx * Math.Min(dt, horizon);
            double py = _cy + _vy * Math.Min(dt, horizon);
            double rawGate = cfg.jumpBase + cfg.jumpPerSec * dt / 1000.0;
            double gate = crowded ? Math.Min(rawGate * 0.68, 0.88) : rawGate;
            double activeHalfLeash = Math.Min(0.47, (cfg.stageZone * 0.5) + 0.14);
            bool useColor = _hasSig && _sigFrames >= 2; // fast 2-frame lock-in (~100ms)

            int pick = -1;
            int validMatches = 0;
            double bestCost = double.PositiveInfinity;

            for (int i = 0; i < n; i++)
            {
                if (!_ok[i] || _suppressed[i]) continue;
                PoseMeasure m = _ms[i];

                // Active podium leash: if the player walks completely out of the play area, release them cleanly
                if (Math.Abs(m.CenterX - 0.5) > activeHalfLeash)
                    continue;

                // Hard foreground floor: a distant background visitor can NEVER hijack an active player
                if (cfg.strictForegroundGate && m.Scale < cfg.minOperatorScale * 0.84)
                    continue;

                // Anti-background-shrink veto: rejects smaller/further people walking right behind the player
                if (_anchorSw > 1e-5 && m.ShoulderWidth < _anchorSw * cfg.antiBackgroundScaleRatio)
                    continue;

                // Vertical shoulder-Y cap during crowds (background visitors sit noticeably higher in frame)
                if (crowded && _anchorSw > 1e-5 && Math.Abs(m.CenterY - _cy) > 0.70 * _anchorSw)
                    continue;

                // Weighted kinematic distance (vertical Y weighted 1.7x because people behind sit higher in frame)
                double dx = (m.CenterX - px) * aspect;
                double dy = (m.CenterY - py) * 1.7;
                double d = Math.Sqrt(dx * dx + dy * dy) / Math.Max(0.01, _sw);
                if (d > gate) continue;

                double ratio = m.ShoulderWidth / Math.Max(0.01, _sw);
                if (ratio < cfg.scaleMin || ratio > cfg.scaleMax) continue;

                double cost = d + Math.Abs(Math.Log(ratio)) * 2.6;

                // Anchor-scale consistency penalty (strongly prefers matching the locked foreground player's true size)
                if (_anchorSw > 1e-5)
                {
                    double anchorRatio = m.ShoulderWidth / _anchorSw;
                    cost += Math.Abs(Math.Log(anchorRatio)) * 1.6;
                }

                // Clothing colour identity veto & matching cost
                ColorSig sig = SigAt(sigs, i);
                if (useColor && sig.Valid)
                {
                    double c = ColorDistance(sig.R, sig.G, sig.B, _sig[0], _sig[1], _sig[2]);
                    if (c > cfg.colorVeto) continue;
                    cost += c * cfg.colorWeight;
                }

                // Active steering-wheel continuity tiebreaker (crucial if two people wear identical dark jackets!)
                if (_wasHoldingHands && _handsUp[i])
                    cost -= cfg.handsContinuityBonus;

                validMatches++;
                if (cost < bestCost) { bestCost = cost; pick = i; }
            }

            if (pick < 0)
            {
                if (t - _lastT > cfg.reacquireMs)
                {
                    bool remember = _hasSig && _sigFrames >= 2;
                    if (remember)
                    {
                        _memSig[0] = _sig[0]; _memSig[1] = _sig[1]; _memSig[2] = _sig[2];
                        _memSw = _anchorSw > 1e-5 ? _anchorSw : _sw;
                        _memT = _lastT;
                        _memSigFrames = _sigFrames;
                    }
                    Drop();
                    _hasMem = remember;
                }
                return r;
            }

            Take(_ms[pick], SigAt(sigs, pick), _handsUp[pick], t, fresh: false, singleCandidate: !crowded && validMatches <= 1);
            r.Index = pick;
            return r;
        }

        private static ColorSig SigAt(IList<ColorSig> sigs, int i)
        {
            return sigs != null && i < sigs.Count ? sigs[i] : default(ColorSig);
        }
    }

    /// <summary>Mean clothing colour of a person's torso (0..1), from the page.</summary>
    public struct ColorSig
    {
        public bool Valid;
        public double R, G, B;

        public ColorSig(double r, double g, double b)
        {
            Valid = true;
            R = r; G = g; B = b;
        }
    }
}
