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
    [Tooltip("Positive = leans INWARD into turn (planing V-hull). Lower = flatter, stabilized hull.")]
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
    public float turnBowDipDeg;
    public float pitchSmoothSpeed;

    [Header("Wave & Buoyancy Response")]
    public float waveHeaveMultiplier;
    public float wavePitchMultiplier;
    public float waveRollMultiplier;
    public float verticalSpringStiffness;
    public float verticalSpringDamping;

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
    /// ابومهدی مهندس (Almohandes): Heavy stealth twin-hull catamaran corvette.
    /// Slices flat through waves, launches with starter armored energy shield & +35% shield duration,
    /// minimal roll in turns, and deep stealth naval turbine audio.
    /// </summary>
    public static SeaVesselProfile CreateAlmohandesProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Almohandes,
            displayName = "Almohandes",
            persianName = "ابومهدی مهندس",
            roleSubtitle = "زرهی سنگین · سپر اولیه",

            hasStarterShield = true,
            shieldDurationMultiplier = 1.35f,
            isHeavyHull = true,
            usesTurbineAudio = true,
            enginePitchBias = -0.04f,

            visualScale = new Vector3(1.42f, 1.38f, 1.46f),
            colliderSize = new Vector3(1.95f, 1.45f, 5.80f),
            colliderCenter = new Vector3(0f, 0.56f, 0f),
            hullHalfLength = 3.45f,
            hullHalfBeam = 1.12f,
            waterlineOffset = 0.24f,

            wakeHalfBeam = 1.24f,
            wakeSternOffset = 3.65f,
            spraySternZ = -3.45f,
            shieldDomePos = new Vector3(0f, 0.78f, 0.06f),
            shieldDomeScale = new Vector3(3.40f, 2.95f, 8.10f),
            shieldRingPos = new Vector3(0f, 0.14f, 0.06f),
            shieldRingScale = new Vector3(1.62f, 1.0f, 3.78f),

            maxLateralSpeed = 15.2f,
            lateralAcceleration = 27f,
            lateralWaterDrag = 8.4f,
            inputResponsiveness = 9.2f,
            driftSlipFactor = 0.12f,

            worldSpeedMultiplier = 0.98f,

            maxTurnRollDeg = 4.2f,
            rollStiffness = 56f,
            rollDamping = 16.5f,
            maxTurnYawDeg = 6.5f,
            yawSmoothSpeed = 9.5f,

            idlePitchDeg = -0.3f,
            cruisePlaningPitchDeg = -1.2f,
            boostPlaningPitchDeg = -2.6f,
            turnBowDipDeg = 0.35f,
            pitchSmoothSpeed = 8.5f,

            waveHeaveMultiplier = 0.94f,
            wavePitchMultiplier = 0.42f,
            waveRollMultiplier = 0.35f,
            verticalSpringStiffness = 48f,
            verticalSpringDamping = 15.0f,

            chopBounceAmplitude = 0.008f,
            chopBounceFrequency = 2.8f,
            chopRollJitterDeg = 0.25f,
            waveSlamOnTurn = 0.008f,

            cameraFollowLag = 5.4f,
            cameraRollMultiplier = 0.18f
        };
    }

    /// <summary>
    /// طارق (Taregh / قایق تندرو): Lightweight high-speed V-hull planing craft.
    /// Bow lifts dramatically on plane, carves sharply inward into turns with lively hydro-drift,
    /// skips across wave crests, and delivers razor-sharp agility.
    /// </summary>
    public static SeaVesselProfile CreateTareghProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Taregh,
            displayName = "Taregh",
            persianName = "طارق",
            roleSubtitle = "قایق تندرو · چابک و دریفت",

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
            shieldDomePos = new Vector3(0f, 0.60f, 0.0f),
            shieldDomeScale = new Vector3(1.98f, 2.22f, 4.45f),
            shieldRingPos = new Vector3(0f, 0.12f, 0.0f),
            shieldRingScale = new Vector3(0.95f, 1.0f, 2.08f),

            maxLateralSpeed = 20.8f,
            lateralAcceleration = 39f,
            lateralWaterDrag = 5.2f,
            inputResponsiveness = 13.8f,
            driftSlipFactor = 0.42f,

            worldSpeedMultiplier = 1.11f,

            maxTurnRollDeg = 11.2f,
            rollStiffness = 78f,
            rollDamping = 16.0f,
            maxTurnYawDeg = 10.5f,
            yawSmoothSpeed = 8.4f,

            idlePitchDeg = -0.6f,
            cruisePlaningPitchDeg = -3.8f,
            boostPlaningPitchDeg = -6.2f,
            turnBowDipDeg = 1.0f,
            pitchSmoothSpeed = 7.8f,

            waveHeaveMultiplier = 1.00f,
            wavePitchMultiplier = 0.68f,
            waveRollMultiplier = 0.64f,
            verticalSpringStiffness = 64f,
            verticalSpringDamping = 17.2f,

            chopBounceAmplitude = 0.018f,
            chopBounceFrequency = 7.2f,
            chopRollJitterDeg = 0.95f,
            waveSlamOnTurn = 0.018f,

            cameraFollowLag = 7.5f,
            cameraRollMultiplier = 0.42f
        };
    }

    /// <summary>
    /// حیدر ۱۱۰ (Heydar 110): Ultra-high-speed winged twin-hull catamaran interceptor.
    /// Highest top forward speed in the fleet, aerodynamic flat skim over chop, crisp carving.
    /// </summary>
    public static SeaVesselProfile CreateHeydar110Profile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Heydar110,
            displayName = "Heydar 110",
            persianName = "حیدر ۱۱۰",
            roleSubtitle = "کاتاماران فوق‌سریع · رکوردشکن",

            hasStarterShield = false,
            shieldDurationMultiplier = 1.00f,
            isHeavyHull = false,
            usesTurbineAudio = false,
            enginePitchBias = 0.10f,

            visualScale = new Vector3(1.02f, 1.00f, 1.04f),
            colliderSize = new Vector3(1.48f, 1.12f, 4.15f),
            colliderCenter = new Vector3(0f, 0.42f, 0f),
            hullHalfLength = 2.25f,
            hullHalfBeam = 0.80f,
            waterlineOffset = 0.20f,

            wakeHalfBeam = 0.92f,
            wakeSternOffset = 2.45f,
            spraySternZ = -2.30f,
            shieldDomePos = new Vector3(0f, 0.58f, 0.02f),
            shieldDomeScale = new Vector3(2.65f, 2.20f, 5.45f),
            shieldRingPos = new Vector3(0f, 0.12f, 0.02f),
            shieldRingScale = new Vector3(1.26f, 1.0f, 2.55f),

            maxLateralSpeed = 19.4f,
            lateralAcceleration = 36f,
            lateralWaterDrag = 6.4f,
            inputResponsiveness = 12.6f,
            driftSlipFactor = 0.28f,

            worldSpeedMultiplier = 1.16f,

            maxTurnRollDeg = 7.8f,
            rollStiffness = 74f,
            rollDamping = 16.5f,
            maxTurnYawDeg = 9.0f,
            yawSmoothSpeed = 9.2f,

            idlePitchDeg = -0.5f,
            cruisePlaningPitchDeg = -2.8f,
            boostPlaningPitchDeg = -4.8f,
            turnBowDipDeg = 0.75f,
            pitchSmoothSpeed = 8.2f,

            waveHeaveMultiplier = 0.98f,
            wavePitchMultiplier = 0.56f,
            waveRollMultiplier = 0.50f,
            verticalSpringStiffness = 60f,
            verticalSpringDamping = 16.6f,

            chopBounceAmplitude = 0.014f,
            chopBounceFrequency = 6.4f,
            chopRollJitterDeg = 0.65f,
            waveSlamOnTurn = 0.014f,

            cameraFollowLag = 7.0f,
            cameraRollMultiplier = 0.32f
        };
    }

    /// <summary>
    /// آذرخش (Azarakhsh): Balanced missile-armed fast patrol attack boat.
    /// Confident speed, steady gun-platform wave tracking, and +20% extended shield duration.
    /// </summary>
    public static SeaVesselProfile CreateAzarakhshProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Azarakhsh,
            displayName = "Azarakhsh",
            persianName = "آذرخش",
            roleSubtitle = "گشتی موشکی · متعادل و پایدار",

            hasStarterShield = false,
            shieldDurationMultiplier = 1.20f,
            isHeavyHull = true,
            usesTurbineAudio = true,
            enginePitchBias = 0.07f,

            visualScale = new Vector3(1.20f, 1.18f, 1.24f),
            colliderSize = new Vector3(1.56f, 1.28f, 4.95f),
            colliderCenter = new Vector3(0f, 0.48f, 0f),
            hullHalfLength = 2.78f,
            hullHalfBeam = 0.82f,
            waterlineOffset = 0.22f,

            wakeHalfBeam = 0.96f,
            wakeSternOffset = 3.00f,
            spraySternZ = -2.85f,
            shieldDomePos = new Vector3(0f, 0.70f, 0.02f),
            shieldDomeScale = new Vector3(2.85f, 2.70f, 6.70f),
            shieldRingPos = new Vector3(0f, 0.14f, 0.02f),
            shieldRingScale = new Vector3(1.36f, 1.0f, 3.10f),

            maxLateralSpeed = 17.6f,
            lateralAcceleration = 32f,
            lateralWaterDrag = 7.2f,
            inputResponsiveness = 10.8f,
            driftSlipFactor = 0.22f,

            worldSpeedMultiplier = 1.06f,

            maxTurnRollDeg = 6.4f,
            rollStiffness = 66f,
            rollDamping = 16.2f,
            maxTurnYawDeg = 7.8f,
            yawSmoothSpeed = 8.8f,

            idlePitchDeg = -0.5f,
            cruisePlaningPitchDeg = -2.2f,
            boostPlaningPitchDeg = -4.0f,
            turnBowDipDeg = 0.60f,
            pitchSmoothSpeed = 8.0f,

            waveHeaveMultiplier = 0.96f,
            wavePitchMultiplier = 0.50f,
            waveRollMultiplier = 0.44f,
            verticalSpringStiffness = 54f,
            verticalSpringDamping = 15.8f,

            chopBounceAmplitude = 0.011f,
            chopBounceFrequency = 4.6f,
            chopRollJitterDeg = 0.45f,
            waveSlamOnTurn = 0.011f,

            cameraFollowLag = 6.2f,
            cameraRollMultiplier = 0.28f
        };
    }
}
