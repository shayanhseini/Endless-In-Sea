using System;
using UnityEngine;

public enum VesselType
{
    Almohandes = 0, // ابومهدی مهندس (ناوچه کاتاماران زرهی · سپر اولیه)
    Taregh = 1,     // طارق (قایق تندرو · سریع و چابک)
    Heydar110 = 2,  // حیدر ۱۱۰ (کاتاماران تندرو · فوق‌سریع)
    Azarakhsh = 3,  // آذرخش (شناور موشکی · متعادل و تهاجمی)

    // Backward-compatible aliases (0 = armored flagship, 1 = fast speedboat)
    USV = Almohandes,
    Speedboat = Taregh
}

[Serializable]
public struct SeaVesselProfile
{
    public const int VesselCount = 4;

    [Header("Identity")]
    public VesselType vesselType;
    public string displayName;
    public string persianName;
    public string roleSubtitle;

    [Header("Combat & Hull Class")]
    public bool hasStarterShield;
    public float shieldDurationMultiplier;
    public bool isHeavyHull;
    public bool usesTurbineAudio;
    public float enginePitchBias;

    [Header("Hull Dimensions, Visual Scale & Draft")]
    public Vector3 visualScale;
    public Vector3 colliderSize;
    public Vector3 colliderCenter;
    public float hullHalfLength;
    public float hullHalfBeam;
    public float waterlineOffset;

    [Header("Wake, Spray & Shield Fit")]
    public float wakeHalfBeam;
    public float wakeSternOffset;
    public float spraySternZ;
    [Tooltip("0 = flaring Deep-V twin-jet wake (Taregh), 0.36 = tight catamaran wake (Heydar), 0.68 = gunboat (Azarakhsh), 1 = heavy twin-hull warship wash (Almohandes).")]
    public float wakeStyleBlend;
    public float bowSprayFactor;
    public float carveSprayFactor;
    public float sternMistFactor;
    public Vector3 shieldDomePos;
    public Vector3 shieldDomeScale;
    public Vector3 shieldRingPos;
    public Vector3 shieldRingScale;

    [Header("Lateral Hydrodynamics (Left / Right)")]
    public float maxLateralSpeed;
    public float lateralAcceleration;
    public float lateralWaterDrag;
    public float inputResponsiveness;
    public float driftSlipFactor;

    [Header("Forward Speed Feel")]
    public float worldSpeedMultiplier;

    [Header("Turn Attitude (Realistic Roll & Yaw)")]
    [Tooltip("Positive = banks INWARD into turn (monohull V-hull). Negative = slight OUTWARD rail-stance (high-speed twin-hull catamaran).")]
    public float maxTurnRollDeg;
    public float rollStiffness;
    public float rollDamping;
    public float maxTurnYawDeg;
    public float yawSmoothSpeed;

    [Header("Planing Pitch & Speed Trim")]
    [Tooltip("Negative = bow rises upward out of water while planing.")]
    public float idlePitchDeg;
    public float cruisePlaningPitchDeg;
    public float boostPlaningPitchDeg;
    public float boostPitchKickDeg;
    public float turnBowDipDeg;
    public float pitchSmoothSpeed;

    [Header("Wave & Buoyancy Response")]
    public float waveHeaveMultiplier;
    public float wavePitchMultiplier;
    public float waveRollMultiplier;
    public float verticalSpringStiffness;
    public float verticalSpringDamping;
    [Tooltip("Damping ratio zeta: < 1.0 = lively playful crest-skip (Taregh), ~1.0 = taut skim (Heydar), > 1.15 = heavy overdamped plow (Almohandes).")]
    public float verticalDampingRatio;
    [Tooltip("Aerodynamic air-tunnel / planing ground-effect lift at speed (strongest on winged catamaran Heydar 110).")]
    public float groundEffectLift;
    [Tooltip("Max wave-crest immersion (m) allowed for wave-piercing bows before waterline safety lift kicks in.")]
    public float wavePierceAllowance;

    [Header("High-Speed Chop / Hull Character")]
    public float chopBounceAmplitude;
    public float chopBounceFrequency;
    public float chopRollJitterDeg;
    public float waveSlamOnTurn;

    [Header("Camera Coupling")]
    public float cameraFollowLag;
    public float cameraRollMultiplier;

    public static SeaVesselProfile CreateProfile(VesselType type)
    {
        switch (type)
        {
            case VesselType.Almohandes: return CreateAlmohandesProfile();
            case VesselType.Heydar110:  return CreateHeydar110Profile();
            case VesselType.Azarakhsh:  return CreateAzarakhshProfile();
            case VesselType.Taregh:
            default:                    return CreateTareghProfile();
        }
    }

    public static string GetPersianName(VesselType type)
    {
        switch (type)
        {
            case VesselType.Almohandes: return "ابومهدی مهندس";
            case VesselType.Heydar110:  return "حیدر ۱۱۰";
            case VesselType.Azarakhsh:  return "آذرخش";
            case VesselType.Taregh:
            default:                    return "طارق";
        }
    }

    public static SeaVesselProfile CreateUSVProfile() => CreateAlmohandesProfile();
    public static SeaVesselProfile CreateSpeedboatProfile() => CreateTareghProfile();

    /// <summary>
    /// ابومهدی مهندس (Almohandes): Heavy stealth wave-piercing twin-hull catamaran corvette.
    /// Slices straight THROUGH wave crests with overdamped hydraulic authority (low heave, rock-steady
    /// gun platform, minimal pitch/roll, wide sweeping warship inertia, and twin wave-piercing bow sheets).
    /// </summary>
    public static SeaVesselProfile CreateAlmohandesProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Almohandes,
            displayName = "Almohandes",
            persianName = "ابومهدی مهندس",
            roleSubtitle = "ناوچه موج‌شکن · زره سنگین",

            hasStarterShield = true,
            shieldDurationMultiplier = 1.35f,
            isHeavyHull = true,
            usesTurbineAudio = true,
            enginePitchBias = -0.05f,

            visualScale = new Vector3(1.42f, 1.38f, 1.46f),
            colliderSize = new Vector3(1.95f, 1.45f, 5.80f),
            colliderCenter = new Vector3(0f, 0.56f, 0f),
            hullHalfLength = 3.45f,
            hullHalfBeam = 1.12f,
            waterlineOffset = 0.24f,

            wakeHalfBeam = 1.24f,
            wakeSternOffset = 3.65f,
            spraySternZ = -3.45f,
            wakeStyleBlend = 1.00f,
            bowSprayFactor = 0.65f,
            carveSprayFactor = 0.55f,
            sternMistFactor = 0.95f,
            shieldDomePos = new Vector3(0f, 0.78f, 0.06f),
            shieldDomeScale = new Vector3(3.40f, 2.95f, 8.10f),
            shieldRingPos = new Vector3(0f, 0.14f, 0.06f),
            shieldRingScale = new Vector3(1.62f, 1.0f, 3.78f),

            maxLateralSpeed = 14.8f,
            lateralAcceleration = 21.5f,
            lateralWaterDrag = 9.4f,
            inputResponsiveness = 6.6f,
            driftSlipFactor = 0.08f,

            worldSpeedMultiplier = 0.98f,

            maxTurnRollDeg = 2.8f,
            rollStiffness = 28f,
            rollDamping = 14.2f,
            maxTurnYawDeg = 6.2f,
            yawSmoothSpeed = 6.2f,

            idlePitchDeg = -0.2f,
            cruisePlaningPitchDeg = -0.6f,
            boostPlaningPitchDeg = -1.7f,
            boostPitchKickDeg = -0.7f,
            turnBowDipDeg = 0.20f,
            pitchSmoothSpeed = 5.6f,

            waveHeaveMultiplier = 0.54f,
            wavePitchMultiplier = 0.24f,
            waveRollMultiplier = 0.18f,
            verticalSpringStiffness = 30f,
            verticalSpringDamping = 13.4f,
            verticalDampingRatio = 1.22f,
            groundEffectLift = 0.0f,
            wavePierceAllowance = 0.24f,

            chopBounceAmplitude = 0.004f,
            chopBounceFrequency = 2.2f,
            chopRollJitterDeg = 0.10f,
            waveSlamOnTurn = 0.005f,

            cameraFollowLag = 4.5f,
            cameraRollMultiplier = 0.12f
        };
    }

    /// <summary>
    /// طارق (Taregh / قایق تندرو): Lightweight high-speed Deep-V planing monohull interceptor.
    /// Bow lifts dramatically out of the water on plane, banks DEEP INWARD into corners with wild
    /// stern hydro-drift, playfully skips off wave crests, and throws dramatic flaring bow spray.
    /// </summary>
    public static SeaVesselProfile CreateTareghProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Taregh,
            displayName = "Taregh",
            persianName = "طارق",
            roleSubtitle = "تندرو سبک · دریفت و پرش روی موج",

            hasStarterShield = false,
            shieldDurationMultiplier = 1.00f,
            isHeavyHull = false,
            usesTurbineAudio = false,
            enginePitchBias = 0.0f,

            visualScale = new Vector3(0.86f, 0.86f, 0.86f),
            colliderSize = new Vector3(1.12f, 0.98f, 3.35f),
            colliderCenter = new Vector3(0f, 0.36f, 0f),
            hullHalfLength = 1.78f,
            hullHalfBeam = 0.54f,
            waterlineOffset = 0.18f,

            wakeHalfBeam = 0.64f,
            wakeSternOffset = 1.95f,
            spraySternZ = -1.82f,
            wakeStyleBlend = 0.00f,
            bowSprayFactor = 1.28f,
            carveSprayFactor = 2.25f,
            sternMistFactor = 1.22f,
            shieldDomePos = new Vector3(0f, 0.60f, 0.0f),
            shieldDomeScale = new Vector3(1.98f, 2.22f, 4.45f),
            shieldRingPos = new Vector3(0f, 0.12f, 0.0f),
            shieldRingScale = new Vector3(0.95f, 1.0f, 2.08f),

            maxLateralSpeed = 22.4f,
            lateralAcceleration = 47.0f,
            lateralWaterDrag = 3.7f,
            inputResponsiveness = 16.5f,
            driftSlipFactor = 0.64f,

            worldSpeedMultiplier = 1.12f,

            maxTurnRollDeg = 18.5f,
            rollStiffness = 74f,
            rollDamping = 11.4f,
            maxTurnYawDeg = 17.0f,
            yawSmoothSpeed = 8.8f,

            idlePitchDeg = -0.8f,
            cruisePlaningPitchDeg = -5.6f,
            boostPlaningPitchDeg = -9.2f,
            boostPitchKickDeg = -3.4f,
            turnBowDipDeg = 1.65f,
            pitchSmoothSpeed = 8.6f,

            waveHeaveMultiplier = 1.14f,
            wavePitchMultiplier = 1.08f,
            waveRollMultiplier = 0.96f,
            verticalSpringStiffness = 62f,
            verticalSpringDamping = 11.3f,
            verticalDampingRatio = 0.72f,
            groundEffectLift = 0.035f,
            wavePierceAllowance = 0.02f,

            chopBounceAmplitude = 0.068f,
            chopBounceFrequency = 8.2f,
            chopRollJitterDeg = 1.75f,
            waveSlamOnTurn = 0.038f,

            cameraFollowLag = 8.2f,
            cameraRollMultiplier = 0.62f
        };
    }

    /// <summary>
    /// حیدر ۱۱۰ (Heydar 110): Ultra-high-speed winged twin-hull ground-effect catamaran interceptor.
    /// Fastest forward speed in the fleet, rides an aerodynamic air-tunnel cushion across wave crests,
    /// corners razor-flat with authentic slight OUTWARD catamaran rail-stance and zero tail-slide.
    /// </summary>
    public static SeaVesselProfile CreateHeydar110Profile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Heydar110,
            displayName = "Heydar 110",
            persianName = "حیدر ۱۱۰",
            roleSubtitle = "کاتاماران بالدار · پرواز روی آب",

            hasStarterShield = false,
            shieldDurationMultiplier = 1.00f,
            isHeavyHull = false,
            usesTurbineAudio = false,
            enginePitchBias = 0.12f,

            visualScale = new Vector3(1.02f, 1.00f, 1.04f),
            colliderSize = new Vector3(1.48f, 1.12f, 4.15f),
            colliderCenter = new Vector3(0f, 0.42f, 0f),
            hullHalfLength = 2.25f,
            hullHalfBeam = 0.80f,
            waterlineOffset = 0.20f,

            wakeHalfBeam = 0.92f,
            wakeSternOffset = 2.45f,
            spraySternZ = -2.30f,
            wakeStyleBlend = 0.36f,
            bowSprayFactor = 0.82f,
            carveSprayFactor = 0.95f,
            sternMistFactor = 1.48f,
            shieldDomePos = new Vector3(0f, 0.58f, 0.02f),
            shieldDomeScale = new Vector3(2.65f, 2.20f, 5.45f),
            shieldRingPos = new Vector3(0f, 0.12f, 0.02f),
            shieldRingScale = new Vector3(1.26f, 1.0f, 2.55f),

            maxLateralSpeed = 20.6f,
            lateralAcceleration = 42.0f,
            lateralWaterDrag = 8.2f,
            inputResponsiveness = 14.8f,
            driftSlipFactor = 0.13f,

            worldSpeedMultiplier = 1.21f,

            maxTurnRollDeg = -3.2f, // Negative = authentic twin-hull catamaran slight outward rail stance!
            rollStiffness = 86f,
            rollDamping = 19.0f,
            maxTurnYawDeg = 11.8f,
            yawSmoothSpeed = 13.5f,

            idlePitchDeg = -0.4f,
            cruisePlaningPitchDeg = -2.4f,
            boostPlaningPitchDeg = -4.2f,
            boostPitchKickDeg = -1.2f,
            turnBowDipDeg = 0.30f,
            pitchSmoothSpeed = 10.5f,

            waveHeaveMultiplier = 0.88f,
            wavePitchMultiplier = 0.42f,
            waveRollMultiplier = 0.24f,
            verticalSpringStiffness = 70f,
            verticalSpringDamping = 16.0f,
            verticalDampingRatio = 0.96f,
            groundEffectLift = 0.165f,
            wavePierceAllowance = 0.04f,

            chopBounceAmplitude = 0.026f,
            chopBounceFrequency = 11.5f,
            chopRollJitterDeg = 0.35f,
            waveSlamOnTurn = 0.012f,

            cameraFollowLag = 8.8f,
            cameraRollMultiplier = 0.08f
        };
    }

    /// <summary>
    /// آذرخش (Azarakhsh): Mid-weight missile-armed monohull patrol gunboat.
    /// Deliberate weighty inward heel with authentic oceanic roll inertia, strong bow bite into corners,
    /// rhythmic full-swell naval riding, and +20% extended shield duration.
    /// </summary>
    public static SeaVesselProfile CreateAzarakhshProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Azarakhsh,
            displayName = "Azarakhsh",
            persianName = "آذرخش",
            roleSubtitle = "گشتی موشکی · مانور سنگین و متعادل",

            hasStarterShield = false,
            shieldDurationMultiplier = 1.20f,
            isHeavyHull = true,
            usesTurbineAudio = true,
            enginePitchBias = 0.08f,

            visualScale = new Vector3(1.20f, 1.18f, 1.24f),
            colliderSize = new Vector3(1.56f, 1.28f, 4.95f),
            colliderCenter = new Vector3(0f, 0.48f, 0f),
            hullHalfLength = 2.78f,
            hullHalfBeam = 0.82f,
            waterlineOffset = 0.22f,

            wakeHalfBeam = 0.96f,
            wakeSternOffset = 3.00f,
            spraySternZ = -2.85f,
            wakeStyleBlend = 0.68f,
            bowSprayFactor = 0.94f,
            carveSprayFactor = 1.38f,
            sternMistFactor = 1.08f,
            shieldDomePos = new Vector3(0f, 0.70f, 0.02f),
            shieldDomeScale = new Vector3(2.85f, 2.70f, 6.70f),
            shieldRingPos = new Vector3(0f, 0.14f, 0.02f),
            shieldRingScale = new Vector3(1.36f, 1.0f, 3.10f),

            maxLateralSpeed = 17.6f,
            lateralAcceleration = 29.0f,
            lateralWaterDrag = 5.4f,
            inputResponsiveness = 8.8f,
            driftSlipFactor = 0.30f,

            worldSpeedMultiplier = 1.07f,

            maxTurnRollDeg = 11.8f,
            rollStiffness = 38f,
            rollDamping = 9.8f,
            maxTurnYawDeg = 10.2f,
            yawSmoothSpeed = 7.4f,

            idlePitchDeg = -0.5f,
            cruisePlaningPitchDeg = -2.6f,
            boostPlaningPitchDeg = -4.8f,
            boostPitchKickDeg = -2.2f,
            turnBowDipDeg = 2.00f,
            pitchSmoothSpeed = 6.2f,

            waveHeaveMultiplier = 0.94f,
            wavePitchMultiplier = 0.86f,
            waveRollMultiplier = 0.78f,
            verticalSpringStiffness = 38f,
            verticalSpringDamping = 11.1f,
            verticalDampingRatio = 0.90f,
            groundEffectLift = 0.015f,
            wavePierceAllowance = 0.10f,

            chopBounceAmplitude = 0.016f,
            chopBounceFrequency = 4.2f,
            chopRollJitterDeg = 0.55f,
            waveSlamOnTurn = 0.024f,

            cameraFollowLag = 5.8f,
            cameraRollMultiplier = 0.38f
        };
    }
}
