// DroneVision.Core — pure C# (no UnityEngine), C# 7.3, netstandard2.x.
// 1:1 port of the PC app / Shahed Drone WebGL CV core, extended with an exact
// Steering Wheel ("فرمون") equivalent using the same rock-solid wrist-height
// difference (lUp - rUp in shoulder widths) + spatial L/R wrist swap guard.
using System;

namespace DroneVision.Core
{
    [Serializable]
    public class DroneConfig
    {
        // roll (left / right): wrist height difference, in the player's own shoulder widths.
        // Arms open (wings), a 0.5 difference is about a 10-15 degree tilt.
        public double rollEnter = 0.5;
        /// <summary>Difference that maps to Roll = ±1 (analog output, wings mode).</summary>
        public double rollFull = 1.5;

        // steering wheel mode (sea): exact equivalent of Shahed Drone's wrist-height difference (lUp - rUp)
        // calibrated for natural steering-wheel hand span (~1.0-1.2 shoulder widths in front of chest).
        public bool steeringWheelMode = true;
        /// <summary>Wrist height difference (shoulder widths) to enter Left/Right steering turn (~14 deg wheel tilt).</summary>
        public double wheelRollEnter = 0.26;
        /// <summary>Wrist height difference (shoulder widths) that maps to full analog Roll = ±1 (~42 deg wheel tilt).</summary>
        public double wheelRollFull = 0.78;
        /// <summary>Max resting wheel tilt (shoulder widths) learned while centered — strictly below wheelRollEnter * releaseRatio so zero rebound.</summary>
        public double wheelRestRollLimit = 0.10;
        /// <summary>Wrist-to-wrist distance (in shoulder widths) where boat throttle begins engaging (normal grip stays 0%).</summary>
        public double wheelThrottleStartSpan = 1.32;
        /// <summary>Wrist-to-wrist distance (in shoulder widths) that reaches 100% proportional boat throttle.</summary>
        public double wheelThrottleFullSpan = 2.25;

        // Legacy degree fields kept for scene/inspector serialization compatibility
        public double wheelDeadzoneDeg = 7.0;
        public double wheelEnterDeg = 11.0;
        public double wheelFullDeg = 26.0;
        public double wheelRestLimitDeg = 8.0;

        // pitch (up / down): both wrists above / below the shoulder line by this much (unused in steering wheel mode)
        public double upMargin = 0.25;
        public double downMargin = 0.3;
        /// <summary>Mean wrist height that maps to Pitch = ±1 (analog output).</summary>
        public double pitchFull = 1.0;
        /// <summary>A zone is left only below enter × this (crisp hysteresis, no flicker).</summary>
        public double releaseRatio = 0.7;
        /// <summary>A zone change must hold this many frames (1 keeps 12-15fps transitions crisp, exact Shahed Drone tuning).</summary>
        public int zoneFrames = 1;
        // hands-up hold line: both wrists above this fraction of the shoulder → hip distance (hanging arms ≈ 1.12-1.19)
        public double holdLine = 0.90;
        public double handVisibility = 0.35;
        public double handGraceMs = 250;
        public double edgeMargin = 0.01;
        // Legacy wheel geometry fields kept for serialization compatibility (unused so steep turns never drop grip)
        public double minWheelSpanRatio = 0.12;
        public double maxWheelSpanRatio = 3.5;

        // smoothing + latency (exact Shahed Drone tuning for responsive WebGL inference)
        public double minCutoff = 2.0;
        public double beta = 2.0;
        public double dCutoff = 1.0;
        public double leadMs = 30;
        public double maxLead = 0.15;
        public double widthTauS = 1.0;
        // body quality gates (balanced for instant player response while rejecting sideways passersby)
        public double minVisibility = 0.5;
        public double hipVisibility = 0.5;
        public double minFacing = 0.38;
        public double minScale = 0.06;
        // resting tilt (people and cameras are not level), learned slowly after the lock
        // Tightened limit prevents holding a mild tilt from rebounding into the opposite turn
        public double restAdaptTauS = 5.0;
        public double restRollLimit = 0.18;
        /// <summary>Hands held up this long → locked (green frame). No "hold still" step.</summary>
        public double lockMs = 450;
        // presence
        public double graceMs = 250;
        /// <summary>A LOCKED player may be hidden this long without losing the lock.</summary>
        public double lockGraceMs = 1000;
        /// <summary>Gone this long = a new visitor; until then a returning player is recognised.</summary>
        public double resetMs = 2200;
        public double filterResetGapMs = 200;
        public bool invert = false;

        // exhibition single-player foreground lock (combines Shahed steering accuracy with 7-layer crowd protection)
        public double stageZone = 0.50;
        public double minOperatorScale = 0.135;
        public bool strictForegroundGate = true;
        public double foregroundDominanceRatio = 0.78;
        public double acquireConfirmMs = 220;
        public double intentHandsBoost = 1.18;
        public double antiBackgroundScaleRatio = 0.78;
        public double handsContinuityBonus = 0.24;
        public double jumpBase = 0.62;
        public double jumpPerSec = 2.2;
        public double scaleMin = 0.72;
        public double scaleMax = 1.40;
        public double colorWeight = 3.8;
        public double colorVeto = 0.16;
        public double reacquireMs = 950;

        public DroneConfig Clone()
        {
            return (DroneConfig)MemberwiseClone();
        }
    }
}
