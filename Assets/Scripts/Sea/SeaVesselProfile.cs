using System;
using UnityEngine;

public enum VesselType
{
    USV = 0,       // شهپاد (Unmanned Surface Vessel)
    Speedboat = 1  // قایق تندرو (High-Speed Planing Boat)
}

[Serializable]
public struct SeaVesselProfile
{
    [Header("Identity")]
    public VesselType vesselType;
    public string displayName;
    public string persianName;

    [Header("Hull Dimensions & Draft")]
    public float hullHalfLength;
    public float hullHalfBeam;
    public float waterlineOffset;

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

    /// <summary>
    /// شهپاد (USV): Low-profile, wave-piercing, computer-stabilized hull.
    /// Slices flat through waves, heavier inertia with crisp zero-drift waterjet tracking,
    /// minimal roll in turns, and deep low-frequency swell heave.
    /// </summary>
    public static SeaVesselProfile CreateUSVProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.USV,
            displayName = "USV (Shahpad)",
            persianName = "شهپاد",

            hullHalfLength = 1.9f,
            hullHalfBeam = 0.95f,
            waterlineOffset = -0.06f,

            maxLateralSpeed = 14.5f,
            lateralAcceleration = 26f,
            lateralWaterDrag = 8.5f,
            inputResponsiveness = 9.0f,
            driftSlipFactor = 0.12f,

            worldSpeedMultiplier = 0.96f,

            maxTurnRollDeg = 4.5f,
            rollStiffness = 55f,
            rollDamping = 16f,
            maxTurnYawDeg = 6.8f,
            yawSmoothSpeed = 9.5f,

            idlePitchDeg = -0.5f,
            cruisePlaningPitchDeg = -2.0f,
            boostPlaningPitchDeg = -3.8f,
            turnBowDipDeg = 0.6f,
            pitchSmoothSpeed = 7.5f,

            waveHeaveMultiplier = 0.55f,
            wavePitchMultiplier = 0.42f,
            waveRollMultiplier = 0.35f,
            verticalSpringStiffness = 38f,
            verticalSpringDamping = 10.5f,

            chopBounceAmplitude = 0.015f,
            chopBounceFrequency = 3.2f,
            chopRollJitterDeg = 0.4f,
            waveSlamOnTurn = 0.02f,

            cameraFollowLag = 5.5f,
            cameraRollMultiplier = 0.20f
        };
    }

    /// <summary>
    /// قایق تندرو (Speedboat): Lightweight high-speed V-hull planing craft.
    /// Bow lifts dramatically on plane, carves sharply inward into turns with lively hydro-drift,
    /// skips and bounces actively across wave crests, and carries higher cruise speed.
    /// </summary>
    public static SeaVesselProfile CreateSpeedboatProfile()
    {
        return new SeaVesselProfile
        {
            vesselType = VesselType.Speedboat,
            displayName = "Speedboat",
            persianName = "قایق تندرو",

            hullHalfLength = 1.65f,
            hullHalfBeam = 0.78f,
            waterlineOffset = 0.16f,

            maxLateralSpeed = 20.5f,
            lateralAcceleration = 38f,
            lateralWaterDrag = 5.2f,
            inputResponsiveness = 13.5f,
            driftSlipFactor = 0.42f,

            worldSpeedMultiplier = 1.12f,

            maxTurnRollDeg = 13.0f,
            rollStiffness = 82f,
            rollDamping = 11.5f,
            maxTurnYawDeg = 11.0f,
            yawSmoothSpeed = 7.8f,

            idlePitchDeg = -1.5f,
            cruisePlaningPitchDeg = -9.5f,
            boostPlaningPitchDeg = -14.5f,
            turnBowDipDeg = 2.8f,
            pitchSmoothSpeed = 6.2f,

            waveHeaveMultiplier = 1.35f,
            wavePitchMultiplier = 1.25f,
            waveRollMultiplier = 1.05f,
            verticalSpringStiffness = 78f,
            verticalSpringDamping = 7.2f,

            chopBounceAmplitude = 0.095f,
            chopBounceFrequency = 10.5f,
            chopRollJitterDeg = 2.4f,
            waveSlamOnTurn = 0.11f,

            cameraFollowLag = 7.5f,
            cameraRollMultiplier = 0.50f
        };
    }
}
