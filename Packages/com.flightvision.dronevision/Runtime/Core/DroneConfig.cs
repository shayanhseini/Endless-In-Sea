// DroneVision.Core — pure C# (no UnityEngine), C# 7.3, netstandard2.x.
// 1:1 port of the PC app's DroneConfig (Mashk/mashk/drone.py + churn.py Config, the
// fields the drone and the crowd tracker read). Both are checked against
// golden/drone_vectors.json. Change them together.
using System;

namespace DroneVision.Core
{
    [Serializable]
    public class DroneConfig
    {
        // roll (left / right): wrist height difference, in the player's own shoulder widths.
        // Arms open, a 0.5 difference is about a 10-15 degree tilt.
        public double rollEnter = 0.5;
        /// <summary>Difference that maps to Roll = ±1 (analog output).</summary>
        public double rollFull = 1.5;

        // steering wheel mode (sea): player holds hands like gripping a steering wheel; left/right only (angle-based)
        public bool steeringWheelMode = true;
        /// <summary>Wheel tilt angle (degrees) below which analog Roll stays 0 (center deadzone).</summary>
        public double wheelDeadzoneDeg = 7.0;
        /// <summary>Wheel tilt angle (degrees) to enter discrete Left / Right zone.</summary>
        public double wheelEnterDeg = 11.0;
        /// <summary>Wheel tilt angle (degrees) that maps to full analog Roll = ±1.</summary>
        public double wheelFullDeg = 26.0;
        /// <summary>Max resting wheel tilt (degrees) learned automatically while centered.</summary>
        public double wheelRestLimitDeg = 12.0;
        // pitch (up / down): both wrists above / below the shoulder line by this much
        public double upMargin = 0.25;
        public double downMargin = 0.3;
        /// <summary>Mean wrist height that maps to Pitch = ±1 (analog output).</summary>
        public double pitchFull = 1.0;
        /// <summary>A zone is left only below enter × this (no flicker).</summary>
        public double releaseRatio = 0.7;
        /// <summary>A zone change must hold this many frames (exhibition light jitter).</summary>
        public int zoneFrames = 2;
        // wings / steering wheel: both wrists above this fraction of the shoulder → hip distance (hanging arms ≈ 1.12-1.19)
        public double holdLine = 0.88;
        public double handVisibility = 0.35;
        public double handGraceMs = 250;
        public double edgeMargin = 0.01;
        /// <summary>Min 2D wrist separation in shoulder widths for steering-wheel grip (rejects clasped hands / phone).</summary>
        public double minWheelSpanRatio = 0.22;
        /// <summary>Max 2D wrist separation in shoulder widths (rejects cross-person ghost skeletons).</summary>
        public double maxWheelSpanRatio = 3.2;
        // smoothing + latency
        public double minCutoff = 1.5;
        public double beta = 1.5;
        public double dCutoff = 1.0;
        public double leadMs = 30;
        public double maxLead = 0.15;
        public double widthTauS = 1.0;
        // body quality gates
        public double minVisibility = 0.5;
        public double hipVisibility = 0.5;
        public double minFacing = 0.40;
        public double minScale = 0.06;
        // resting tilt (people and cameras are not level), learned after the lock
        public double restAdaptTauS = 3.0;
        public double restRollLimit = 0.35;
        /// <summary>Wings held this long → locked (green frame). No "hold still" step.</summary>
        public double lockMs = 450;
        // presence
        public double graceMs = 250;
        /// <summary>A LOCKED player may be hidden this long without losing the lock.</summary>
        public double lockGraceMs = 1000;
        /// <summary>Gone this long = a new visitor; until then a returning player is recognised.</summary>
        public double resetMs = 2200;
        public double filterResetGapMs = 200;
        public bool invert = false;
        // crowd / exhibition kiosk: who becomes the player, and keeping that same person locked (OperatorTracker)
        public double stageZone = 0.46;
        public double minOperatorScale = 0.145;
        /// <summary>Always enforce minOperatorScale (even for a lone distant passerby in an exhibition hall).</summary>
        public bool strictForegroundGate = true;
        /// <summary>Hard-reject any podium candidate smaller than this fraction of the closest foreground visitor.</summary>
        public double foregroundDominanceRatio = 0.78;
        /// <summary>How long (ms) a new visitor must stay stably inside the central podium before acquiring lock.</summary>
        public double acquireConfirmMs = 280;
        /// <summary>Modest tiebreaker for hands raised ONLY among peers of equal foreground depth.</summary>
        public double intentHandsBoost = 1.18;
        /// <summary>Reject a candidate whose shoulder scale drops below this ratio of the locked player's foreground anchor.</summary>
        public double antiBackgroundScaleRatio = 0.80;
        /// <summary>Cost reduction for keeping track of the candidate whose hands remain raised during a crowd crossing.</summary>
        public double handsContinuityBonus = 0.24;
        public double jumpBase = 0.58;
        public double jumpPerSec = 2.0;
        public double scaleMin = 0.74;
        public double scaleMax = 1.38;
        public double colorWeight = 3.8;
        public double colorVeto = 0.16;
        public double reacquireMs = 950;

        public DroneConfig Clone()
        {
            return (DroneConfig)MemberwiseClone();
        }
    }
}
