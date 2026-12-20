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
    /// Exhibition-hardened multi-person Active Player Locker (OperatorTracker).
    /// Keeps control locked onto ONE foreground player even in a crowded booth:
    ///   1. Foreground Depth Gate: rejects distant hallway passersby (minOperatorScale always enforced).
    ///   2. Central Player Podium: new players acquire only inside stageZone (center band).
    ///   3. Foreground + Steering-Intent Priority: among multiple people at the booth, prioritizes
    ///      the closest centered visitor who raises both hands in steering-wheel pose.
    ///   4. 5-Layer Anti-Hijack Tracking: constant-velocity prediction + vertical shoulder-Y weighting +
    ///      foreground anchor anti-shrink veto + fast clothing-color signature veto + raised-hands continuity.
    ///   5. Graceful Occlusion Memory: holds identity across brief walk-bys (reacquireMs / resetMs)
    ///      and cleanly hands off to the next visitor when the previous player steps away.
    /// </summary>
    public sealed class OperatorTracker
    {
        private readonly DroneConfig _cfg;
        private readonly List<PoseMeasure> _ms = new List<PoseMeasure>(4);
        private readonly List<bool> _ok = new List<bool>(4);
        private readonly List<bool> _handsUp = new List<bool>(4);
        private readonly double[] _sig = new double[3];

        public bool Active { get; private set; }
        private double _cx, _cy, _sw, _anchorSw, _vx, _vy, _lastT;
        private bool _hasSig;
        private int _sigFrames;
        private bool _wasHoldingHands;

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
        }

        private void Drop()
        {
            Active = false;
            _cx = _cy = _sw = _anchorSw = _vx = _vy = _lastT = 0;
            _hasSig = false;
            _sigFrames = 0;
            _wasHoldingHands = false;
        }

        /// <summary>Distance between two clothing-colour signatures (r,g,b 0..1): chromaticity + brightness.</summary>
        public static double ColorDistance(double ar, double ag, double ab, double br, double bg, double bb)
        {
            double sa = ar + ag + ab + 0.001, sb = br + bg + bb + 0.001;
            double dr = ar / sa - br / sb, dg = ag / sa - bg / sb;
            double la = sa / 3 + 0.05, lb = sb / 3 + 0.05;
            return Math.Sqrt(dr * dr + dg * dg) * 2 + Math.Abs(Math.Log(la / lb)) * 0.35;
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
            return lHeld && rHeld;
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
            }
            else
            {
                double dt = t - _lastT;
                if (dt > 0)
                {
                    _vx = 0.5 * _vx + 0.5 * (m.CenterX - _cx) / dt;
                    _vy = 0.5 * _vy + 0.5 * (m.CenterY - _cy) / dt;
                }
                _sw = 0.65 * _sw + 0.35 * m.ShoulderWidth;
                // Anchor scale adapts very slowly and ONLY cleanly when no crowd overlap threatens it
                double anchorAlpha = singleCandidate ? 0.08 : 0.02;
                _anchorSw = (1.0 - anchorAlpha) * _anchorSw + anchorAlpha * m.ShoulderWidth;

                if (sig.Valid)
                {
                    if (_hasSig)
                    {
                        double colAlpha = singleCandidate ? 0.10 : 0.03; // freeze colour template tighter during crossings!
                        _sig[0] = (1.0 - colAlpha) * _sig[0] + colAlpha * sig.R;
                        _sig[1] = (1.0 - colAlpha) * _sig[1] + colAlpha * sig.G;
                        _sig[2] = (1.0 - colAlpha) * _sig[2] + colAlpha * sig.B;
                    }
                    else
                    {
                        _sig[0] = sig.R; _sig[1] = sig.G; _sig[2] = sig.B;
                        _hasSig = true;
                    }
                    _sigFrames++;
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
            for (int i = 0; i < n; i++)
            {
                PoseMeasure m;
                bool ok = DroneTracker.Measure(poses[i], cfg, out m);
                _ms.Add(m);
                _ok.Add(ok);
                _handsUp.Add(ok && AreHandsRaised(poses[i], m, cfg));
            }

            OperatorResult r = new OperatorResult { Index = -1, Hint = OperatorHint.None, Acquired = false, Returned = false };

            if (!Active)
            {
                if (_hasMem && t - _memT > cfg.resetMs) _hasMem = false;

                // 1. Returning player recognition (same clothing colour + foreground scale inside podium)
                if (_hasMem)
                {
                    int back = -1;
                    double bestC = double.PositiveInfinity;
                    bool waiting = false;
                    for (int i = 0; i < n; i++)
                    {
                        if (!_ok[i]) continue;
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
                        Active = true;
                        Take(_ms[back], SigAt(sigs, back), _handsUp[back], t, fresh: true, singleCandidate: n == 1);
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
                for (int i = 0; i < n; i++)
                    if (_ok[i] && Math.Abs(_ms[i].CenterX - 0.5) <= cfg.stageZone / 2) inZone++;

                bool sizeGate = cfg.strictForegroundGate || inZone > 1;
                int best = -1;
                double bestScore = double.NegativeInfinity;
                bool far = false, off = false;

                for (int i = 0; i < n; i++)
                {
                    if (!_ok[i]) continue;
                    PoseMeasure m = _ms[i];
                    if (Math.Abs(m.CenterX - 0.5) > cfg.stageZone / 2) { off = true; continue; }
                    if (sizeGate && m.Scale < cfg.minOperatorScale) { far = true; continue; }

                    // Strongly prefer the closest foreground visitor centered at the booth,
                    // with a decisive priority boost for whoever already raised both hands on the wheel!
                    double proximity = Math.Pow(Math.Max(0.01, m.Scale), 1.45);
                    double centerWeight = Math.Max(0.15, 1.0 - 1.35 * Math.Abs(m.CenterX - 0.5));
                    double intentBoost = _handsUp[i] ? cfg.intentHandsBoost : 1.0;
                    double score = proximity * centerWeight * intentBoost;

                    if (score > bestScore) { bestScore = score; best = i; }
                }

                if (best < 0)
                {
                    r.Hint = off ? OperatorHint.MoveToCenter : far ? OperatorHint.ComeCloser : OperatorHint.None;
                    return r;
                }

                _hasMem = false;
                Active = true;
                Take(_ms[best], SigAt(sigs, best), _handsUp[best], t, fresh: true, singleCandidate: n == 1);
                r.Index = best;
                r.Acquired = true;
                return r;
            }

            // 3. Active Tracking with 5-Layer Exhibition Anti-Hijack Protection
            double dt = t - _lastT;
            double px = _cx + _vx * Math.Min(dt, 450.0); // cap prediction horizon so velocity never slingshots off-screen
            double py = _cy + _vy * Math.Min(dt, 450.0);
            double gate = cfg.jumpBase + cfg.jumpPerSec * dt / 1000.0;
            bool useColor = _hasSig && _sigFrames >= 3; // faster 3-frame lock-in (~150ms)

            int pick = -1;
            int validMatches = 0;
            double bestCost = double.PositiveInfinity;

            for (int i = 0; i < n; i++)
            {
                if (!_ok[i]) continue;
                PoseMeasure m = _ms[i];

                // Hard foreground floor: a distant background visitor can NEVER hijack an active player
                if (cfg.strictForegroundGate && m.Scale < cfg.minOperatorScale * 0.82)
                    continue;

                // Anti-background-shrink veto: rejects smaller/further people walking right behind the player
                if (_anchorSw > 1e-5 && m.ShoulderWidth < _anchorSw * cfg.antiBackgroundScaleRatio)
                    continue;

                // Weighted kinematic distance (vertical Y weighted 1.6x because people behind sit higher in frame)
                double dx = (m.CenterX - px) * aspect;
                double dy = (m.CenterY - py) * 1.6;
                double d = Math.Sqrt(dx * dx + dy * dy) / Math.Max(0.01, _sw);
                if (d > gate) continue;

                double ratio = m.ShoulderWidth / Math.Max(0.01, _sw);
                if (ratio < cfg.scaleMin || ratio > cfg.scaleMax) continue;

                double cost = d + Math.Abs(Math.Log(ratio)) * 2.4;

                // Anchor-scale consistency penalty (strongly prefers matching the locked foreground player's true size)
                if (_anchorSw > 1e-5)
                {
                    double anchorRatio = m.ShoulderWidth / _anchorSw;
                    cost += Math.Abs(Math.Log(anchorRatio)) * 1.2;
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
                    bool remember = _hasSig && _sigFrames >= 3;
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

            Take(_ms[pick], SigAt(sigs, pick), _handsUp[pick], t, fresh: false, singleCandidate: validMatches <= 1 && n <= 1);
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
