using UnityEngine;
using UnityEngine.InputSystem;
using DroneVision;

/// <summary>
/// Sea vessel controller (keeps the PlaneController type name for scene/prefab reference compatibility).
/// Supports ONLY horizontal left/right steering (no vertical up/down control) with physically distinct
/// marine dynamics for USV (شهپاد) vs Speedboat (قایق تندرو).
/// </summary>
public class PlaneController : MonoBehaviour
{
    [Header("Movement Bounds (Wide Sea Strait — Left / Right Only)")]
    [SerializeField] private float xLimit = 10.5f;
    [SerializeField] private float edgeCushionWidth = 1.25f;

    [Header("Vessel Selection & Models")]
    [SerializeField] private GameObject usvVisualRoot;
    [SerializeField] private GameObject speedboatVisualRoot;
    [SerializeField] private Transform usvRudderPivot;
    [SerializeField] private Transform speedboatOutboardPivot;
    [SerializeField] private float maxRudderAngle = 18f;

    [Header("Wake Trails (Optional)")]
    [SerializeField] private TrailRenderer[] usvWakeTrails;
    [SerializeField] private TrailRenderer[] speedboatWakeTrails;

    [Header("Vessel Profiles")]
    [SerializeField] private bool useDefaultPresets = true;
    [SerializeField] private SeaVesselProfile usvProfile;
    [SerializeField] private SeaVesselProfile speedboatProfile;

    [Header("References")]
    [SerializeField] private WorldMovementManager worldMovement;
    [SerializeField] private SpeedPowerUpController speedPowerUp;
    [SerializeField] private PlaneCameraController planeCameraController;

    [Header("Final Auto Pilot (Water Surface)")]
    [SerializeField] private float autoPilotSpeed = 20f;
    [SerializeField] private float autoPilotRotationSpeed = 4f;

    // Public API preserved for PlaneCameraController & external consumers
    public Vector2 Input { get; private set; }
    public VesselType ActiveVesselType { get; private set; } = VesselType.Speedboat;
    public SeaVesselProfile ActiveProfile => activeProfile;
    public float CurrentRollDeg => currentRoll;
    public float CurrentLateralNormalized =>
        activeProfile.maxLateralSpeed > 0.01f
            ? Mathf.Clamp(lateralVelocity / activeProfile.maxLateralSpeed, -1f, 1f)
            : 0f;

    private SeaVesselProfile activeProfile;
    private Quaternion initialRotation;
    private float baseSeaY;
    private float lockedZ;

    private bool canControl;
    private bool isAutoPilot;
    private Transform finalTarget;

    // Hydrodynamic state
    private float externalHorizontalInput;
    private float smoothedSteer;
    private float lateralVelocity;
    private float currentRoll;
    private float rollAngularVelocity;
    private float currentPitch;
    private float currentYaw;
    private float currentHeaveY;
    private float heaveVelocity;
    private float prevHeaveVelocity;
    private float nextWaveSplashTime;
    private float chopPhase;
    private SeaBoatSprayVFX boatSprayVfx;

    private void Awake()
    {
        if (useDefaultPresets)
        {
            usvProfile = SeaVesselProfile.CreateUSVProfile();
            speedboatProfile = SeaVesselProfile.CreateSpeedboatProfile();
        }

        initialRotation = transform.rotation;
        baseSeaY = transform.position.y;
        lockedZ = transform.position.z;

        if (worldMovement == null)
            worldMovement = FindFirstObjectByType<WorldMovementManager>();

        if (speedPowerUp == null)
            speedPowerUp = GetComponent<SpeedPowerUpController>();

        canControl = false;
        isAutoPilot = false;
        currentHeaveY = baseSeaY;

        if (VesselSelectionManager.Instance != null)
            VesselSelectionManager.Instance.LoadSelection();

        ApplyVessel(VesselSelectionManager.SelectedVessel);

        // Attach 3D physical bow/stern spray VFX, near-miss detector & ensure dynamic sea audio + combat HUD feedback exist
        boatSprayVfx = SeaBoatSprayVFX.AttachTo(this);
        SeaNearMissDetector.AttachTo(this);
        SeaDynamicAudioController.EnsureInstance();
        SeaCombatHUDFeedback.EnsureInstance();
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += EnableControl;
        GameEvents.GameOver += DisableControl;
        VesselSelectionManager.VesselChanged += ApplyVessel;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= EnableControl;
        GameEvents.GameOver -= DisableControl;
        VesselSelectionManager.VesselChanged -= ApplyVessel;
    }

    public void ApplyVessel(VesselType vesselType)
    {
        ActiveVesselType = vesselType;
        activeProfile = vesselType == VesselType.USV ? usvProfile : speedboatProfile;

        if (activeProfile.maxLateralSpeed <= 0.01f)
        {
            activeProfile = vesselType == VesselType.USV
                ? SeaVesselProfile.CreateUSVProfile()
                : SeaVesselProfile.CreateSpeedboatProfile();
        }

        if (usvVisualRoot != null)
            usvVisualRoot.SetActive(vesselType == VesselType.USV);

        if (speedboatVisualRoot != null)
            speedboatVisualRoot.SetActive(vesselType == VesselType.Speedboat);

        ResetTrailArray(usvWakeTrails, vesselType == VesselType.USV);
        ResetTrailArray(speedboatWakeTrails, vesselType == VesselType.Speedboat);

        if (worldMovement != null)
            worldMovement.SetVesselSpeedMultiplier(activeProfile.worldSpeedMultiplier);

        // Reset transient angular state so switching on the start screen feels crisp
        rollAngularVelocity = 0f;
        heaveVelocity = 0f;
    }

    private void ResetTrailArray(TrailRenderer[] trails, bool active)
    {
        if (trails == null)
            return;

        // Legacy world-space TrailRenderers smear sideways when the boat steers while the sea scrolls in -Z.
        // Realistic aft Kelvin V-wake (water shader) + 3D SeaBoatSprayVFX replace them cleanly.
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] == null)
                continue;

            trails[i].Clear();
            trails[i].emitting = false;
            trails[i].enabled = false;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        if (isAutoPilot)
        {
            AutoPilot(dt);
            return;
        }

        if (canControl)
        {
            ReadHorizontalInput(dt);
            UpdateLateralHydrodynamics(dt);
        }
        else
        {
            // Idle floating on sea surface while on Start Panel
            Input = Vector2.zero;
            smoothedSteer = Mathf.Lerp(smoothedSteer, 0f, 6f * dt);
            lateralVelocity = Mathf.Lerp(lateralVelocity, 0f, 6f * dt);
        }

        UpdateBuoyancyAndAttitude(dt);
        UpdateSteeringVisuals(dt);
        UpdateWakeTrails();
    }

    private void EnableControl()
    {
        canControl = true;
        isAutoPilot = false;
        finalTarget = null;
        Input = Vector2.zero;
        smoothedSteer = 0f;
        lateralVelocity = 0f;
        prevHeaveVelocity = 0f;
        nextWaveSplashTime = Time.time + 0.8f;

        if (worldMovement != null)
            worldMovement.SetVesselSpeedMultiplier(activeProfile.worldSpeedMultiplier);

        SetActiveWakeEmission(true);
    }

    private void DisableControl()
    {
        canControl = false;
        isAutoPilot = false;
        finalTarget = null;
        Input = Vector2.zero;
        SetActiveWakeEmission(false);
    }

    private void SetActiveWakeEmission(bool emitting)
    {
        ResetTrailArray(usvWakeTrails, false);
        ResetTrailArray(speedboatWakeTrails, false);
    }

    public void StartFinalAutoPilot(Transform target)
    {
        if (target == null)
            return;

        canControl = false;
        isAutoPilot = true;
        finalTarget = target;
        Input = Vector2.zero;

        if (planeCameraController != null)
        {
            planeCameraController.StartCinematicFollow(transform);
        }
    }

    private void AutoPilot(float dt)
    {
        if (finalTarget == null)
            return;

        // Keep autopilot on the water surface plane toward the naval target
        Vector3 targetPos = finalTarget.position;
        float surfaceY = SeaWaveField.SampleHeight(transform.position.x, transform.position.z) + activeProfile.waterlineOffset;
        targetPos.y = surfaceY;

        Vector3 direction = targetPos - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        direction.Normalize();

        Vector3 nextPos = transform.position + direction * (autoPilotSpeed * dt);
        nextPos.y = Mathf.Lerp(transform.position.y, surfaceY, 1f - Mathf.Exp(-10f * dt));
        transform.position = nextPos;

        Quaternion flatHeading = Quaternion.LookRotation(direction, Vector3.up);
        Quaternion planingTilt = Quaternion.Euler(activeProfile.cruisePlaningPitchDeg, 0f, 0f);
        Quaternion targetRot = flatHeading * planingTilt;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            1f - Mathf.Exp(-autoPilotRotationSpeed * 2.5f * dt)
        );
    }

    public void SetExternalHorizontalInput(float value)
    {
        externalHorizontalInput = Mathf.Clamp(value, -1f, 1f);
    }

    /// <summary>
    /// Smoothly deflects the vessel away from island side walls without trapping it (CV-friendly).
    /// </summary>
    public void ApplyExternalLateralDeflection(float impulseVelocity, float dt)
    {
        if (!canControl || isAutoPilot)
            return;

        float sign = Mathf.Sign(impulseVelocity);
        if (Mathf.Sign(lateralVelocity) != sign || Mathf.Abs(lateralVelocity) < Mathf.Abs(impulseVelocity))
        {
            lateralVelocity = Mathf.Lerp(lateralVelocity, impulseVelocity, 1f - Mathf.Exp(-14f * dt));
        }

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + impulseVelocity * 0.45f * dt, -xLimit, xLimit);
        transform.position = pos;
    }

    private void ReadHorizontalInput(float dt)
    {
        float rawHorizontal = externalHorizontalInput;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                rawHorizontal -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                rawHorizontal += 1f;
        }

        // Steering Wheel Computer Vision horizontal control ONLY (vertical intentionally ignored on sea)
        if (DroneVisionInput.Instance != null)
        {
            DroneVisionInput vision = DroneVisionInput.Instance;
            if (vision.IsLocked && vision.WingsOpen)
            {
                rawHorizontal += vision.steeringWheelMode ? vision.Roll : vision.Horizontal;
            }
        }

        rawHorizontal = Mathf.Clamp(rawHorizontal, -1f, 1f);

        // Smooth steering response per vessel type (USV heavier/smoother, Speedboat snappier)
        float steerLerp = 1f - Mathf.Exp(-activeProfile.inputResponsiveness * dt);
        smoothedSteer = Mathf.Lerp(smoothedSteer, rawHorizontal, steerLerp);

        // Input.y stays 0f (no vertical altitude flight in sea mode)
        Input = new Vector2(smoothedSteer, 0f);
    }

    private void UpdateLateralHydrodynamics(float dt)
    {
        float desiredAccel = smoothedSteer * activeProfile.lateralAcceleration;
        lateralVelocity += desiredAccel * dt;

        // Hydrodynamic water resistance (USV damps cleanly with minimal slide; Speedboat carries lively drift)
        float dragDecay = Mathf.Exp(-activeProfile.lateralWaterDrag * dt);
        if (Mathf.Abs(smoothedSteer) < 0.05f)
        {
            lateralVelocity *= dragDecay;
        }
        else
        {
            // Mild opposing water resistance while carving
            lateralVelocity *= Mathf.Exp(-activeProfile.lateralWaterDrag * 0.45f * dt);
        }

        lateralVelocity = Mathf.Clamp(lateralVelocity, -activeProfile.maxLateralSpeed, activeProfile.maxLateralSpeed);

        Vector3 pos = transform.position;
        pos.x += lateralVelocity * dt;

        // Soft edge cushion near corridor limits
        float softStart = Mathf.Max(0.5f, xLimit - edgeCushionWidth);
        if (Mathf.Abs(pos.x) > softStart)
        {
            float sign = Mathf.Sign(pos.x);
            if (Mathf.Sign(lateralVelocity) == sign)
            {
                float over = Mathf.InverseLerp(softStart, xLimit, Mathf.Abs(pos.x));
                lateralVelocity *= Mathf.Lerp(1f, 0.2f, over);
            }
        }

        if (pos.x <= -xLimit)
        {
            if (lateralVelocity < -2.2f)
            {
                bool isUsv = ActiveVesselType == VesselType.USV;
                float hitIntensity = Mathf.Clamp01(Mathf.Abs(lateralVelocity) / Mathf.Max(1f, activeProfile.maxLateralSpeed));
                SeaDynamicAudioController.PlayHullBump(0.45f + hitIntensity * 0.35f, isRockScrape: false, isUsv: isUsv);
                CameraWaterSplashController.TriggerWaveSplash(0.50f + hitIntensity * 0.3f, isUsv, -1f);
            }
            pos.x = -xLimit;
            if (lateralVelocity < 0f) lateralVelocity = 0f;
        }
        else if (pos.x >= xLimit)
        {
            if (lateralVelocity > 2.2f)
            {
                bool isUsv = ActiveVesselType == VesselType.USV;
                float hitIntensity = Mathf.Clamp01(Mathf.Abs(lateralVelocity) / Mathf.Max(1f, activeProfile.maxLateralSpeed));
                SeaDynamicAudioController.PlayHullBump(0.45f + hitIntensity * 0.35f, isRockScrape: false, isUsv: isUsv);
                CameraWaterSplashController.TriggerWaveSplash(0.50f + hitIntensity * 0.3f, isUsv, 1f);
            }
            pos.x = xLimit;
            if (lateralVelocity > 0f) lateralVelocity = 0f;
        }

        pos.z = lockedZ;
        transform.position = pos;
    }

    private void UpdateBuoyancyAndAttitude(float dt)
    {
        float forwardSpeed = 0f;
        if (worldMovement != null && worldMovement.IsMovementEnabled)
        {
            forwardSpeed = worldMovement.WorldSpeed;
        }

        float speedRatio = Mathf.Clamp01(forwardSpeed / 18f);
        bool isBoosting = speedPowerUp != null && speedPowerUp.IsActive;

        // 1. Sample 4-point wave surface under hull
        SeaWaveField.SampleHullSurface(
            transform.position.x,
            transform.position.z,
            activeProfile.hullHalfLength,
            activeProfile.hullHalfBeam,
            out float avgWaveY,
            out float wavePitchDeg,
            out float waveRollDeg
        );

        float seaLevel = SeaWaveField.SeaLevel;
        float waveDeltaY = (avgWaveY - seaLevel) * activeProfile.waveHeaveMultiplier;

        // 2. High-speed planing chop / skip (stronger on Speedboat, minimal on wave-piercing USV)
        chopPhase += activeProfile.chopBounceFrequency * (0.4f + speedRatio) * dt;
        float chopBounce = 0f;
        float chopRoll = 0f;
        float turnIntensity = Mathf.Abs(smoothedSteer);

        if (canControl)
        {
            float chopWave = Mathf.Sin(chopPhase) * 0.65f + Mathf.Sin(chopPhase * 1.73f) * 0.35f;
            chopBounce = chopWave * activeProfile.chopBounceAmplitude * speedRatio;
            chopRoll = Mathf.Cos(chopPhase * 0.82f) * activeProfile.chopRollJitterDeg * speedRatio;

            // Cutting across waves at speed creates subtle hull slap dip
            chopBounce -= turnIntensity * activeProfile.waveSlamOnTurn * speedRatio * Mathf.Abs(Mathf.Sin(chopPhase * 0.5f));
        }

        // 3. Spring-damper vertical buoyancy (realistic hull inertia on water!)
        float targetY = seaLevel + activeProfile.waterlineOffset + waveDeltaY + chopBounce;
        float springForce = (targetY - currentHeaveY) * activeProfile.verticalSpringStiffness;
        float dampingForce = -heaveVelocity * activeProfile.verticalSpringDamping;
        heaveVelocity += (springForce + dampingForce) * dt;
        currentHeaveY += heaveVelocity * dt;

        // Detect physical wave-trough hull slam -> trigger lens water droplets, wake spray boost & subtle bump!
        if (canControl && speedRatio > 0.35f && Time.time >= nextWaveSplashTime)
        {
            bool isUsv = ActiveVesselType == VesselType.USV;
            float slamVelThreshold = isUsv ? -0.42f : -0.62f;
            bool bottomedOut = prevHeaveVelocity < slamVelThreshold && heaveVelocity > prevHeaveVelocity;
            bool hardCarveSlam = turnIntensity > 0.62f && heaveVelocity < (isUsv ? -0.26f : -0.36f);

            if (bottomedOut || hardCarveSlam)
            {
                float impactMag = Mathf.Clamp01((-prevHeaveVelocity - 0.25f) / (isUsv ? 0.65f : 1.05f) + (isBoosting ? 0.25f : 0f));
                float clampedMag = Mathf.Max(0.32f, impactMag);
                CameraWaterSplashController.TriggerWaveSplash(clampedMag, isUsv, smoothedSteer);
                SeaDynamicAudioController.PlayWaveSlam(clampedMag, isUsv);
                if (boatSprayVfx != null)
                    boatSprayVfx.EmitWaveSlamBurst(clampedMag, isUsv, smoothedSteer);
                if (SeaWorldCurvatureController.Instance != null)
                    SeaWorldCurvatureController.Instance.NotifyWaveSlam(Mathf.Max(0.45f, impactMag));
                if (planeCameraController != null && impactMag > 0.45f)
                    planeCameraController.AddImpulseShake(isUsv ? 0.035f : 0.075f * impactMag, 0.14f);

                nextWaveSplashTime = Time.time + (isUsv ? Random.Range(1.25f, 1.95f) : Random.Range(0.72f, 1.25f));
            }
        }
        prevHeaveVelocity = heaveVelocity;

        Vector3 pos = transform.position;
        pos.y = currentHeaveY;
        transform.position = pos;

        // 4. Roll (Heel angle):
        // Speedboat carves sharply INWARD (+roll on right turn -> negative Z euler in Unity)
        // USV stays flat & gyro-stabilized with gentle damped roll
        float velNorm = CurrentLateralNormalized;
        float turnBlended = Mathf.Lerp(velNorm, smoothedSteer, 0.55f);
        float targetRoll = -turnBlended * activeProfile.maxTurnRollDeg
                           + waveRollDeg * activeProfile.waveRollMultiplier
                           + chopRoll;

        // Spring-damper roll gives genuine aquatic heel & settle feel
        float rollAccel = (targetRoll - currentRoll) * activeProfile.rollStiffness
                          - rollAngularVelocity * activeProfile.rollDamping;
        rollAngularVelocity += rollAccel * dt;
        currentRoll += rollAngularVelocity * dt;

        // 5. Yaw (Heading angle):
        // Speedboat exhibits hydro-drift (bow leads into turn more aggressively than velocity vector)
        // USV tracks tightly with crisp waterjet rudder authority
        float headingDrive = Mathf.Lerp(velNorm, smoothedSteer, activeProfile.driftSlipFactor);
        float targetYaw = headingDrive * activeProfile.maxTurnYawDeg;
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, 1f - Mathf.Exp(-activeProfile.yawSmoothSpeed * dt));

        // 6. Pitch (Bow trim & planing attitude):
        // Speedboat lifts bow significantly when planing & surges higher on boost; dips slightly into sharp turns
        // USV slices flat through water
        float basePlaningPitch = canControl
            ? (isBoosting
                ? activeProfile.boostPlaningPitchDeg
                : Mathf.Lerp(activeProfile.idlePitchDeg, activeProfile.cruisePlaningPitchDeg, speedRatio))
            : activeProfile.idlePitchDeg;

        float turnDip = turnIntensity * activeProfile.turnBowDipDeg * speedRatio;
        float chopPitch = canControl ? Mathf.Sin(chopPhase * 0.9f) * activeProfile.chopRollJitterDeg * 0.65f * speedRatio : 0f;
        float targetPitch = basePlaningPitch + turnDip + wavePitchDeg * activeProfile.wavePitchMultiplier + chopPitch;

        currentPitch = Mathf.Lerp(currentPitch, targetPitch, 1f - Mathf.Exp(-activeProfile.pitchSmoothSpeed * dt));

        transform.rotation = initialRotation * Quaternion.Euler(currentPitch, currentYaw, currentRoll);
    }

    private void UpdateSteeringVisuals(float dt)
    {
        Transform pivot = ActiveVesselType == VesselType.USV ? usvRudderPivot : speedboatOutboardPivot;
        if (pivot == null)
            return;

        float targetAngle = -smoothedSteer * maxRudderAngle;
        Quaternion targetRot = Quaternion.Euler(0f, targetAngle, 0f);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetRot, 1f - Mathf.Exp(-14f * dt));
    }

    private void UpdateWakeTrails()
    {
        // Replaced by shader Kelvin V-wake + 3D SeaBoatSprayVFX (no sideways TrailRenderer ribbons)
    }
}
