using System;

namespace DroneVision.Core
{
    public enum DroneStatus { Searching = 0, Calibrating = 1, Ready = 2 }

    /// <summary>What the player should do. The page shows these in Persian.</summary>
    public enum DroneHint
    {
        None = 0, StepBack = 1, FaceCamera = 2, ComeCloser = 3, MoveToCenter = 4,
        /// <summary>Both hands are down: raise them onto the steering wheel / wings.</summary>
        RaiseHands = 5,
        /// <summary>Only one hand is up: raise both.</summary>
        BothHands = 6,
    }

    /// <summary>Body geometry of one pose. Lengths are in frame-HEIGHT units (x aspect-corrected).</summary>
    public struct PoseMeasure
    {
        public double ShoulderWidth;
        public bool HasTorso;
        public double TorsoLen;
        public double CenterX;
        public double CenterY;
        /// <summary>Shoulder width as a fraction of frame width.</summary>
        public double Scale;
    }

    public sealed class DroneState
    {
        public DroneStatus Status = DroneStatus.Searching;
        /// <summary>Analog -1..1, + = turn / bank to the player's own right.</summary>
        public double Roll;
        /// <summary>Analog -1..1, + = up (0 in steering-wheel mode).</summary>
        public double Pitch;
        /// <summary>Smoothed steering wheel angle in degrees (+ = clockwise / turn right, - = counter-clockwise / turn left).</summary>
        public double WheelAngleDeg;
        /// <summary>Proportional boat throttle 0..1 driven by widening the steering wheel wrist span (0 in drone wings mode).</summary>
        public double Throttle;
        /// <summary>Filtered wrist-to-wrist distance in shoulder widths (steering wheel size).</summary>
        public double WheelSpanRatio;
        /// <summary>Wrist height difference in shoulder widths (rest tilt removed).</summary>
        public double RawRoll;
        /// <summary>Mean wrist height above the shoulder line, in shoulder widths.</summary>
        public double RawPitch;
        /// <summary>Roll zone: -1 left / 0 / +1 right (hysteresis + debounce). = keys A / D.</summary>
        public int Side;
        /// <summary>Pitch zone: -1 down / 0 / +1 up. = keys S / W (0 in steering-wheel mode).</summary>
        public int Vert;
        /// <summary>Zone entries while locked (monotonic counters).</summary>
        public int Turns;
        public int Climbs;
        public int Dives;
        /// <summary>Hands up: both wrists usable and above the hold line.</summary>
        public bool HandsHeld;
        public DroneHint Hint = DroneHint.None;
        /// <summary>= LockProgress.</summary>
        public double RestProgress;
        public bool Tracking;
        public bool Locked;
        public double LockProgress;
        /// <summary>Index of the player among the detected poses, or -1 (set by PlayerTracker).</summary>
        public int Operator = -1;
    }

    /// <summary>
    /// Gesture tracker ported 1:1 from the Shahed Drone WebGL vision core, with an exact
    /// Steering Wheel ("فرمون") equivalent on the WRISTS only:
    ///   - Spatial L/R wrist swap guard (prevents MediaPipe Lite front/back label flips).
    ///   - Grip: both wrists in the frame and above the hold line (forgiving at any natural wheel width).
    ///   - Steering: wrist height difference (lUp - rUp) in shoulder widths (zero noisy dx division),
    ///     with OneEuroFilter + velocity lead + Schmitt trigger hysteresis + raw-wrist glitch veto +
    ///     tight rebound-free resting tilt adaptation.
    /// Positive = the PLAYER'S OWN right / clockwise wheel turn. Landmarks: raw (unmirrored) image, 0..1.
    /// </summary>
    public sealed class DroneTracker
    {
        public readonly DroneConfig Config;
        public readonly DroneState State = new DroneState();

        private readonly OneEuroFilter _fRoll, _fLeft, _fRight, _fSpan;
        private bool _hasSeen;
        private double _lastSeen;
        private double _wRef;
        private bool _hasGrip;
        private double _lastGrip;
        private bool _hasGripSince;
        private double _gripSince;      // start of the current hands-up stretch (the lock timer)
        private double _tilt;           // learned resting tilt (left up - right up in shoulder widths)
        private bool _lostLocked;
        private readonly int[] _want = new int[2];   // debounce: pending zone and how many frames it has held
        private readonly int[] _count = new int[2];

        private struct Wrist
        {
            public bool Out;
            public bool Held;
            public double Up;
        }

        public DroneTracker(DroneConfig config = null)
        {
            Config = config ?? new DroneConfig();
            _fRoll = new OneEuroFilter(Config.minCutoff, Config.beta, Config.dCutoff);
            _fLeft = new OneEuroFilter(Config.minCutoff, Config.beta, Config.dCutoff);
            _fRight = new OneEuroFilter(Config.minCutoff, Config.beta, Config.dCutoff);
            _fSpan = new OneEuroFilter(1.5, 1.0, Config.dCutoff);
        }

        /// <summary>Call after changing <see cref="Config"/> filter fields at runtime.</summary>
        public void ApplyConfig()
        {
            foreach (OneEuroFilter f in new[] { _fRoll, _fLeft, _fRight })
            {
                f.MinCutoff = Config.minCutoff;
                f.Beta = Config.beta;
                f.DCutoff = Config.dCutoff;
            }
            _fSpan.DCutoff = Config.dCutoff;
        }

        /// <summary>
        /// Seamlessly switches between Boat Steering Wheel mode (L/R only) and Shahed Drone Wings mode
        /// (L/R bank + Up/Down pitch) WITHOUT dropping the current player lock or camera session.
        /// </summary>
        public void SetSteeringWheelMode(bool enabled)
        {
            if (Config.steeringWheelMode == enabled)
                return;

            Config.steeringWheelMode = enabled;
            ResetFilters();
            _want[0] = 0; _want[1] = 0;
            _count[0] = 0; _count[1] = 0;
            State.Side = 0;
            State.Vert = 0;
            State.Roll = 0;
            State.Pitch = 0;
            State.WheelAngleDeg = 0;
            State.Throttle = 0;
            State.WheelSpanRatio = 0;
        }

        private void ResetFilters()
        {
            _fRoll.Reset();
            _fLeft.Reset();
            _fRight.Reset();
            _fSpan.Reset();
        }

        /// <summary>Forget the current visitor's resting tilt and lock.</summary>
        public void Recalibrate()
        {
            ResetFilters();
            _wRef = 0;
            _tilt = 0;
            _hasGrip = false;
            _hasGripSince = false;
            _lostLocked = false;
            Release();
            State.Locked = false;
            State.LockProgress = 0;
        }

        /// <summary>The SAME player came back (recognised by the crowd tracker): lock back at once.</summary>
        public void Reclaim()
        {
            if (_lostLocked)
            {
                State.Locked = true;
                State.LockProgress = 1;
            }
            _lostLocked = false;
        }

        private void Release()
        {
            DroneState s = State;
            s.Roll = 0; s.Pitch = 0; s.RawRoll = 0; s.RawPitch = 0; s.WheelAngleDeg = 0;
            s.Throttle = 0; s.WheelSpanRatio = 0;
            s.Side = 0; s.Vert = 0;
            s.HandsHeld = false;
            _want[0] = 0; _want[1] = 0;
            _count[0] = 0; _count[1] = 0;
        }

        private int Debounce(int axis, int cur, int want)
        {
            if (want == cur)
            {
                _count[axis] = 0;
                return cur;
            }
            if (want != _want[axis])
            {
                _want[axis] = want;
                _count[axis] = 0;
            }
            _count[axis]++;
            if (_count[axis] >= Math.Max(1, Config.zoneFrames))
            {
                _count[axis] = 0;
                return want;
            }
            return cur;
        }

        /// <summary>Schmitt trigger on a signed value: -1 / 0 / +1.</summary>
        private static int Zone(double value, int cur, double enter, double release)
        {
            if (cur > 0) return value > release ? 1 : (value < -enter ? -1 : 0);
            if (cur < 0) return value < -release ? -1 : (value > enter ? 1 : 0);
            return value > enter ? 1 : value < -enter ? -1 : 0;
        }

        private static bool Visible(Landmark p, double min)
        {
            return p.Visibility >= min;
        }

        /// <summary>Body geometry (shoulders, optional hips). False when the shoulders are not usable.</summary>
        public static bool Measure(PoseFrame frame, DroneConfig cfg, out PoseMeasure m)
        {
            m = new PoseMeasure();
            Landmark[] lm = frame.Landmarks;
            double aspect = frame.Aspect;
            Landmark ls = lm[PoseFrame.LShoulder], rs = lm[PoseFrame.RShoulder];
            if (!Visible(ls, cfg.minVisibility) || !Visible(rs, cfg.minVisibility)) return false;
            double sx = (ls.X + rs.X) / 2, sy = (ls.Y + rs.Y) / 2;
            double wx = (ls.X - rs.X) * aspect, wy = rs.Y - ls.Y;
            m.ShoulderWidth = MathUtil.Hypot(wx, wy);
            Landmark lh = lm[PoseFrame.LHip], rh = lm[PoseFrame.RHip];
            if (Visible(lh, cfg.hipVisibility) && Visible(rh, cfg.hipVisibility))
            {
                double hx = (lh.X + rh.X) / 2, hy = (lh.Y + rh.Y) / 2;
                if (hy <= 1.02) // hips predicted below the frame edge are guesses
                {
                    double tx = (hx - sx) * aspect, ty = hy - sy;
                    double len = MathUtil.Hypot(tx, ty);
                    if (len > 1e-6) { m.HasTorso = true; m.TorsoLen = len; }
                }
            }
            m.CenterX = sx;
            m.CenterY = sy;
            m.Scale = m.ShoulderWidth / aspect;
            return true;
        }

        private Wrist MeasureWrist(Landmark p, PoseMeasure m, double torso)
        {
            DroneConfig cfg = Config;
            Wrist w = new Wrist();
            w.Out = p.X < cfg.edgeMargin || p.X > 1 - cfg.edgeMargin || p.Y < cfg.edgeMargin || p.Y > 1 - cfg.edgeMargin;
            bool ok = !w.Out && Visible(p, cfg.handVisibility);
            w.Held = ok && p.Y - m.CenterY < cfg.holdLine * torso;
            w.Up = ok ? (m.CenterY - p.Y) / _wRef : 0.0;
            return w;
        }

        /// <param name="frame">the player's pose, or null when nobody is detected</param>
        /// <param name="tMs">monotonic timestamp in milliseconds</param>
        public DroneState Update(PoseFrame frame, double tMs)
        {
            DroneConfig cfg = Config;
            DroneState s = State;

            PoseMeasure m = new PoseMeasure();
            bool hasM = frame != null && Measure(frame, cfg, out m);
            if (!hasM)
            {
                double gone = _hasSeen ? tMs - _lastSeen : double.PositiveInfinity;
                if (gone > cfg.resetMs)
                {
                    Recalibrate();
                    _hasSeen = false;
                }
                if (gone > cfg.graceMs)
                {
                    Release();
                    _hasGripSince = false;
                    s.Status = DroneStatus.Searching;
                    s.Hint = DroneHint.None;
                    s.Tracking = false;
                    // a locked player keeps the lock through a short occlusion (lockGraceMs)
                    if (!s.Locked || gone > cfg.lockGraceMs)
                    {
                        if (s.Locked) _lostLocked = true;
                        s.Locked = false;
                        s.LockProgress = 0;
                        s.RestProgress = 0;
                    }
                }
                return s;
            }

            bool hadPrev = _hasSeen;
            double prevSeen = _lastSeen;
            _hasSeen = true;
            _lastSeen = tMs;
            double dtS = hadPrev ? (tMs - prevSeen) / 1000 : 0;
            if (_wRef <= 0 || dtS <= 0) _wRef = m.ShoulderWidth;
            else _wRef += (m.ShoulderWidth - _wRef) * (1 - Math.Exp(-dtS / cfg.widthTauS));

            bool facing = !m.HasTorso || m.ShoulderWidth / m.TorsoLen >= cfg.minFacing;
            double torso = m.HasTorso ? m.TorsoLen : m.ShoulderWidth / 0.68;

            Landmark lw = frame.Landmarks[PoseFrame.LWrist];
            Landmark rw = frame.Landmarks[PoseFrame.RWrist];
            Landmark ls = frame.Landmarks[PoseFrame.LShoulder];
            Landmark rs = frame.Landmarks[PoseFrame.RShoulder];

            // Exact Shahed Drone Guard against intermittent MediaPipe Lite front/back anatomical L/R label swaps:
            // In a raw unmirrored front-facing image, the player's physical left hand is on +X
            // and physical right hand is on -X. Enforce spatial X ordering when separated,
            // falling back to shoulder X ordering when wrists are close (critical for steering wheel grip!).
            double minSpanFactor = cfg.steeringWheelMode ? 0.18 : 0.25;
            double minSpanX = minSpanFactor * (_wRef / Math.Max(0.25, frame.Aspect));
            bool swappedByWrists = (rw.X - lw.X) > minSpanX;
            bool wristsClose = Math.Abs(lw.X - rw.X) <= minSpanX;
            bool swappedByShoulders = wristsClose && (rs.X - ls.X) > 0.02;
            if (swappedByWrists || swappedByShoulders)
            {
                Landmark tmp = lw;
                lw = rw;
                rw = tmp;
            }

            Wrist L = MeasureWrist(lw, m, torso);
            Wrist R = MeasureWrist(rw, m, torso);
            bool grip = facing && L.Held && R.Held;

            DroneHint hint = m.Scale < cfg.minScale ? DroneHint.ComeCloser : DroneHint.None;
            if (!facing) hint = DroneHint.FaceCamera;
            else if (L.Out || R.Out) hint = DroneHint.StepBack;
            else if (!grip) hint = L.Held || R.Held ? DroneHint.BothHands : DroneHint.RaiseHands;

            if (grip)
            {
                double lUp = L.Up, rUp = R.Up;
                if (cfg.invert) { double tmp = lUp; lUp = rUp; rUp = tmp; }
                bool hadGrip = _hasGrip;
                double prevGrip = _lastGrip;
                _hasGrip = true;
                _lastGrip = tMs;
                if (!_hasGripSince) { _hasGripSince = true; _gripSince = tMs; }
                s.HandsHeld = true;
                if (hadGrip && tMs - prevGrip > cfg.filterResetGapMs) ResetFilters();

                double t = tMs / 1000.0;
                double rel = cfg.releaseRatio;

                // Exact Shahed Drone roll algorithm (wrist height difference in shoulder widths):
                // Turning steering wheel CLOCKWISE (right) raises left wrist (lUp+) and lowers right wrist (rUp-) -> rawRoll > 0.
                // Immune to horizontal wrist-span (dx) jitter that plagued atan2 steering-wheel angle calculation!
                double enter = cfg.steeringWheelMode ? cfg.wheelRollEnter : cfg.rollEnter;
                double full = cfg.steeringWheelMode ? cfg.wheelRollFull : cfg.rollFull;
                double restLim = cfg.steeringWheelMode ? cfg.wheelRestRollLimit : cfg.restRollLimit;

                double rawRoll = (lUp - rUp) - _tilt;
                double f = _fRoll.Apply(rawRoll, t);
                double v = f + MathUtil.Clamp(_fRoll.Dx * cfg.leadMs / 1000.0, -cfg.maxLead, cfg.maxLead);

                int side = Zone(v, s.Side, enter, enter * rel);
                // Raw-wrist glitch veto: filter tail of a 1-frame landmark jump never enters a new zone
                if (side != 0 && side != s.Side && rawRoll * side <= enter * rel) side = 0;
                side = Debounce(0, s.Side, side);

                int vert = 0;
                double rawPitch = 0.0;
                if (!cfg.steeringWheelMode)
                {
                    double lu = _fLeft.Apply(lUp, t), ru = _fRight.Apply(rUp, t);
                    double lo = Math.Min(lu, ru), hi = Math.Max(lu, ru);
                    if (s.Vert > 0) vert = lo > cfg.upMargin * rel ? 1 : 0;
                    else if (s.Vert < 0) vert = hi < -cfg.downMargin * rel ? -1 : 0;
                    else vert = 0;
                    if (vert == 0) vert = lo > cfg.upMargin ? 1 : hi < -cfg.downMargin ? -1 : 0;
                    if (vert > 0 && s.Vert <= 0 && Math.Min(lUp, rUp) <= cfg.upMargin * rel) vert = 0;
                    if (vert < 0 && s.Vert >= 0 && Math.Max(lUp, rUp) >= -cfg.downMargin * rel) vert = 0;
                    vert = Debounce(1, s.Vert, vert);
                    rawPitch = (lu + ru) / 2.0;
                }

                if (s.Locked)
                {
                    if (side != 0 && side != s.Side) s.Turns++;
                    if (vert != 0 && vert != s.Vert)
                    {
                        if (vert > 0) s.Climbs++;
                        else s.Dives++;
                    }
                }

                s.Side = side;
                s.Vert = vert;
                s.RawRoll = rawRoll;
                s.RawPitch = rawPitch;
                s.Roll = MathUtil.Clamp(f / Math.Max(0.1, full), -1.0, 1.0);
                s.WheelAngleDeg = s.Roll * 45.0;
                s.Pitch = cfg.steeringWheelMode ? 0.0 : MathUtil.Clamp(rawPitch / cfg.pitchFull, -1.0, 1.0);

                // Proportional Steering-Wheel Throttle ("گاز دادن"):
                // Euclidean wrist-to-wrist span in shoulder widths is rotation-invariant (turning the wheel
                // left/right never drops throttle) and distance-invariant (same feel near or far from camera).
                if (cfg.steeringWheelMode)
                {
                    double spanDx = (lw.X - rw.X) * frame.Aspect;
                    double spanDy = (lw.Y - rw.Y);
                    double rawSpan = MathUtil.Hypot(spanDx, spanDy) / Math.Max(0.05, _wRef);
                    double fSpan = _fSpan.Apply(rawSpan, t);
                    s.WheelSpanRatio = fSpan;

                    double spanRange = Math.Max(0.25, cfg.wheelThrottleFullSpan - cfg.wheelThrottleStartSpan);
                    double u = MathUtil.Clamp((fSpan - cfg.wheelThrottleStartSpan) / spanRange, 0.0, 1.0);
                    // Smooth progressive curve (gentle deadzone exit, rich analog control across the whole range)
                    s.Throttle = u * u * (3.0 - 2.0 * u);
                }
                else
                {
                    s.WheelSpanRatio = 0.0;
                    s.Throttle = 0.0;
                }

                // Resting tilt drifts in slowly ONLY while centered and strictly below release threshold (zero rebound)
                if (side == 0 && s.Locked && hadGrip && tMs - prevGrip <= cfg.filterResetGapMs)
                {
                    double a = 1 - Math.Exp(-(tMs - prevGrip) / 1000.0 / cfg.restAdaptTauS);
                    _tilt = MathUtil.Clamp(_tilt + ((lUp - rUp) - _tilt) * a, -restLim, restLim);
                }
            }
            else if (!_hasGrip || tMs - _lastGrip > cfg.handGraceMs)
            {
                Release();
                _hasGripSince = false;
                ResetFilters();
            }
            else
            {
                hint = DroneHint.None; // a wrist that blurs out for a moment keeps the grip (and the held keys)
            }
            s.Hint = hint;

            s.Tracking = true;
            if (!s.Locked)
            {
                // the lock only advances while hands are really up (not during the hand grace)
                if (!_hasGripSince) s.LockProgress = 0;
                else if (grip) s.LockProgress = MathUtil.Clamp((tMs - _gripSince) / cfg.lockMs, 0, 1);
                if (s.LockProgress >= 1) s.Locked = true;
            }
            else
            {
                s.LockProgress = 1;
            }
            s.RestProgress = s.LockProgress;
            s.Status = s.Locked ? DroneStatus.Ready : DroneStatus.Calibrating;
            return s;
        }
    }
}
