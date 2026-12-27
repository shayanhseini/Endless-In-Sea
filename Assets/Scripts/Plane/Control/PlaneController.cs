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
    [SerializeField] private GameObject usvVisualRoot;       // ابومهدی مهندس (Almohandes)
    [SerializeField] private GameObject speedboatVisualRoot; // طارق (Taregh)
    [SerializeField] private GameObject heydar110VisualRoot; // حیدر ۱۱۰ (Heydar 110)
    [SerializeField] private GameObject azarakhshVisualRoot; // آذرخش (Azarakhsh)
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
    /// <summary>Smoothed proportional boat throttle 0..1 driven by widening the CV steering wheel (or holding W/Up).</summary>
    public float CurrentThrottle { get; private set; }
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
    private float smoothedCvHorizontal;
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
    private bool wasBoosting;
    private float boostPitchKick;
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
        activeProfile = SeaVesselProfile.CreateProfile(vesselType);

        if (usvVisualRoot != null)
        {
            usvVisualRoot.SetActive(vesselType == VesselType.Almohandes);
            if (vesselType == VesselType.Almohandes && activeProfile.visualScale.sqrMagnitude > 0.01f)
                usvVisualRoot.transform.localScale = activeProfile.visualScale;
        }

        if (speedboatVisualRoot != null)
        {
            speedboatVisualRoot.SetActive(vesselType == VesselType.Taregh);
            if (vesselType == VesselType.Taregh && activeProfile.visualScale.sqrMagnitude > 0.01f)
                speedboatVisualRoot.transform.localScale = activeProfile.visualScale;
        }

        if (heydar110VisualRoot != null)
        {
            heydar110VisualRoot.SetActive(vesselType == VesselType.Heydar110);
            if (vesselType == VesselType.Heydar110 && activeProfile.visualScale.sqrMagnitude > 0.01f)
                heydar110VisualRoot.transform.localScale = activeProfile.visualScale;
        }

        if (azarakhshVisualRoot != null)
        {
            azarakhshVisualRoot.SetActive(vesselType == VesselType.Azarakhsh);
            if (vesselType == VesselType.Azarakhsh && activeProfile.visualScale.sqrMagnitude > 0.01f)
                azarakhshVisualRoot.transform.localScale = activeProfile.visualScale;
        }

        BoxCollider hullCollider = GetComponent<BoxCollider>();
        if (hullCollider != null && activeProfile.colliderSize.sqrMagnitude > 0.01f)
        {
            hullCollider.size = activeProfile.colliderSize;
            hullCollider.center = activeProfile.colliderCenter;
        }

        ResetTrailArray(usvWakeTrails, false);
        ResetTrailArray(speedboatWakeTrails, false);

        if (worldMovement != null)
            worldMovement.SetVesselSpeedMultiplier(activeProfile.worldSpeedMultiplier);

        // Reset transient angular state so switching on the start screen feels crisp
        rollAngularVelocity = 0f;
        heaveVelocity = 0f;
        prevHeaveVelocity = 0f;
        boostPitchKick = 0f;
        wasBoosting = false;
        CurrentThrottle = 0f;
        if (worldMovement != null)
            worldMovement.SetManualThrottle(0f);
        currentRoll = 0f;
        currentYaw = 0f;
        currentPitch = activeProfile.idlePitchDeg;
        float initWaveY = SeaWaveField.SampleHeight(transform.position.x, transform.position.z);
        currentHeaveY = SeaWaveField.SeaLevel + (initWaveY - SeaWaveField.SeaLevel) * activeProfile.waveHeaveMultiplier + activeProfile.waterlineOffset;
        Vector3 p = transform.position;
        p.y = currentHeaveY;
        transform.position = p;
        transform.rotation = initialRotation * Quaternion.Euler(currentPitch, currentYaw, currentRoll);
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

        // Defensive guarantee: if active gameplay started without EnableControl firing, restore steering immediately
        if (!canControl && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && !SeaRocketStrikeController.IsStrikeActive)
        {
            canControl = true;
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
            CurrentThrottle = Mathf.Lerp(CurrentThrottle, 0f, 6f * dt);
            if (worldMovement != null)
                worldMovement.SetManualThrottle(0f);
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
        smoothedCvHorizontal = 0f;
        smoothedSteer = 0f;
        lateralVelocity = 0f;
        prevHeaveVelocity = 0f;
        boostPitchKick = 0f;
        wasBoosting = false;
        CurrentThrottle = 0f;
        nextWaveSplashTime = Time.time + 0.8f;

        if (worldMovement != null)
        {
            worldMovement.SetVesselSpeedMultiplier(activeProfile.worldSpeedMultiplier);
            worldMovement.SetManualThrottle(0f);
        }

        SetActiveWakeEmission(true);
    }

    private void DisableControl()
    {
        canControl = false;
        isAutoPilot = false;
        finalTarget = null;
        Input = Vector2.zero;
        smoothedCvHorizontal = 0f;
        CurrentThrottle = 0f;
        if (worldMovement != null)
            worldMovement.SetManualThrottle(0f);
        SetActiveWakeEmission(false);
    }

    /// <summary>Locks steering cleanly during the non-collision standoff rocket salvo while keeping natural wave buoyancy active.</summary>
    public void BeginStandoffStrike()
    {
        canControl = false;
        isAutoPilot = false;
        finalTarget = null;
        Input = Vector2.zero;
        smoothedCvHorizontal = 0f;
        CurrentThrottle = 0f;
        if (worldMovement != null)
            worldMovement.SetManualThrottle(0f);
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

        bool leftPressed = false;
        bool rightPressed = false;
        bool throttleKeyPressed = false;

        if (Keyboard.current != null)
        {
            leftPressed |= Keyboard.current.aKey.isPressed
                        || Keyboard.current.leftArrowKey.isPressed
                        || Keyboard.current.numpad4Key.isPressed;
            rightPressed |= Keyboard.current.dKey.isPressed
                         || Keyboard.current.rightArrowKey.isPressed
                         || Keyboard.current.numpad6Key.isPressed;
            throttleKeyPressed |= Keyboard.current.wKey.isPressed
                               || Keyboard.current.upArrowKey.isPressed
                               || Keyboard.current.numpad8Key.isPressed;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        leftPressed |= UnityEngine.Input.GetKey(KeyCode.A)
                    || UnityEngine.Input.GetKey(KeyCode.LeftArrow)
                    || UnityEngine.Input.GetKey(KeyCode.Keypad4);
        rightPressed |= UnityEngine.Input.GetKey(KeyCode.D)
                     || UnityEngine.Input.GetKey(KeyCode.RightArrow)
                     || UnityEngine.Input.GetKey(KeyCode.Keypad6);
        throttleKeyPressed |= UnityEngine.Input.GetKey(KeyCode.W)
                           || UnityEngine.Input.GetKey(KeyCode.UpArrow)
                           || UnityEngine.Input.GetKey(KeyCode.Keypad8);
        float legacyAxis = UnityEngine.Input.GetAxisRaw("Horizontal");
        if (legacyAxis < -0.1f) leftPressed = true;
        if (legacyAxis > 0.1f) rightPressed = true;
#endif

        if (leftPressed) rawHorizontal -= 1f;
        if (rightPressed) rawHorizontal += 1f;

        // Steering Wheel Computer Vision horizontal control + proportional wrist-span throttle ("گاز دادن")
        float rawCvX = 0f;
        float rawCvThrottle = 0f;
        if (DroneVisionInput.Instance != null)
        {
            DroneVisionInput vision = DroneVisionInput.Instance;
            if (vision.IsLocked && vision.WingsOpen)
            {
                int h = vision.Horizontal;
                if (h != 0)
                {
                    float rollScale = Mathf.Lerp(0.75f, 1.0f, Mathf.Clamp01(Mathf.Abs(vision.Roll)));
                    rawCvX = Mathf.Sign(h) * rollScale;
                }
                if (vision.steeringWheelMode)
                {
                    rawCvThrottle = vision.Throttle;
                }
            }
        }

        float cvDt = Mathf.Min(dt, 0.05f);
        smoothedCvHorizontal = Mathf.Lerp(smoothedCvHorizontal, rawCvX, 1f - Mathf.Exp(-14f * cvDt));
        if (rawCvX == 0f && Mathf.Abs(smoothedCvHorizontal) < 0.002f)
            smoothedCvHorizontal = 0f;

        // Smooth asymmetric marine throttle spool-up (fast bite when widening wheel, silky water coast-down when narrowing)
        float targetThrottle = Mathf.Clamp01(Mathf.Max(rawCvThrottle, throttleKeyPressed ? 1f : 0f));
        float throttleRate = targetThrottle > CurrentThrottle ? 6.5f : 4.2f;
        CurrentThrottle = Mathf.Lerp(CurrentThrottle, targetThrottle, 1f - Mathf.Exp(-throttleRate * cvDt));
        if (targetThrottle < 0.001f && CurrentThrottle < 0.004f)
            CurrentThrottle = 0f;

        if (worldMovement != null)
            worldMovement.SetManualThrottle(CurrentThrottle);

        rawHorizontal += smoothedCvHorizontal;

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
                bool isHeavy = activeProfile.isHeavyHull;
                float hitIntensity = Mathf.Clamp01(Mathf.Abs(lateralVelocity) / Mathf.Max(1f, activeProfile.maxLateralSpeed));
                SeaDynamicAudioController.PlayHullBump(0.45f + hitIntensity * 0.35f, isRockScrape: false, isUsv: isHeavy);
                CameraWaterSplashController.TriggerWaveSplash(0.50f + hitIntensity * 0.3f, isHeavy, -1f);
            }
            pos.x = -xLimit;
            if (lateralVelocity < 0f) lateralVelocity = 0f;
        }
        else if (pos.x >= xLimit)
        {
            if (lateralVelocity > 2.2f)
            {
                bool isHeavy = activeProfile.isHeavyHull;
                float hitIntensity = Mathf.Clamp01(Mathf.Abs(lateralVelocity) / Mathf.Max(1f, activeProfile.maxLateralSpeed));
                SeaDynamicAudioController.PlayHullBump(0.45f + hitIntensity * 0.35f, isRockScrape: false, isUsv: isHeavy);
                CameraWaterSplashController.TriggerWaveSplash(0.50f + hitIntensity * 0.3f, isHeavy, 1f);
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
        if (canControl && isBoosting && !wasBoosting)
        {
            // Transient bow-surge kick when Speed Boost ignites (dramatic on Taregh, level on Almohandes)
            boostPitchKick = activeProfile.boostPitchKickDeg;
        }
        wasBoosting = canControl && isBoosting;
        boostPitchKick = Mathf.Lerp(boostPitchKick, 0f, 1f - Mathf.Exp(-3.0f * dt));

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

        // 2. High-speed planing / ground-effect cushion & chop signature per hull class:
        //    - Taregh: lively crest-skipping & chine chop patter
        //    - Heydar 110: strong aerodynamic air-tunnel ground-effect lift skimming ultra-flat at top speed
        //    - Azarakhsh: solid medium patrol gunboat ride
        //    - Almohandes: zero rattle, zero lift — pure heavy wave-piercing plow!
        chopPhase += activeProfile.chopBounceFrequency * (0.4f + speedRatio) * dt;
        float chopBounce = 0f;
        float chopRoll = 0f;
        float turnIntensity = Mathf.Abs(smoothedSteer);

        if (canControl)
        {
            float chopWave = 0.5f + 0.35f * Mathf.Sin(chopPhase) + 0.15f * Mathf.Sin(chopPhase * 1.73f);
            float groundEffect = activeProfile.groundEffectLift * speedRatio * speedRatio * (isBoosting ? 1.55f : 1.0f);
            float basePlaningLift = speedRatio * (isBoosting ? 0.045f : 0.020f) * (activeProfile.isHeavyHull ? 0.35f : 1.0f);
            chopBounce = groundEffect + basePlaningLift + chopWave * activeProfile.chopBounceAmplitude * speedRatio;
            chopRoll = Mathf.Cos(chopPhase * 0.82f) * activeProfile.chopRollJitterDeg * speedRatio;

            // Bow settle into hard carving turns
            chopBounce -= turnIntensity * activeProfile.waveSlamOnTurn * speedRatio * 0.50f;
        }

        // 3. Physically-tuned per-vessel spring-damper buoyancy:
        //    - Taregh (zeta=0.72): lively under-damped crest-rebound & playful hop off big swells
        //    - Heydar 110 (zeta=0.96): taut, flat high-speed catamaran skim
        //    - Azarakhsh (zeta=0.90): rhythmic oceanic gunboat swell riding
        //    - Almohandes (zeta=1.22): heavy overdamped wave-piercer that slices straight through crests
        float clampedDt = Mathf.Min(dt, 0.04f);
        float targetY = seaLevel + activeProfile.waterlineOffset + waveDeltaY + chopBounce;

        float stiffness = Mathf.Max(24f, activeProfile.verticalSpringStiffness);
        float dampRatio = activeProfile.verticalDampingRatio > 0.1f ? activeProfile.verticalDampingRatio : 1.02f;
        float damping = 2f * Mathf.Sqrt(stiffness) * dampRatio;

        float springForce = (targetY - currentHeaveY) * stiffness;
        float dampingForce = -heaveVelocity * damping;
        heaveVelocity += (springForce + dampingForce) * clampedDt;
        currentHeaveY += heaveVelocity * clampedDt;

        // Per-hull waterline safety floor:
        // Light planing hulls (Taregh) never submerge; heavy wave-piercers (Almohandes) can slice their
        // sharp twin bows cleanly through the top 0.24m of steep swell crests while keeping the deck dry!
        float localCenterWaveY = SeaWaveField.SampleHeight(transform.position.x, transform.position.z);
        float supportWaveY = Mathf.Max(avgWaveY, localCenterWaveY);
        float pierceAllow = Mathf.Max(0.02f, activeProfile.wavePierceAllowance);
        float minSafeWaterlineY = supportWaveY + activeProfile.waterlineOffset - pierceAllow;
        if (currentHeaveY < minSafeWaterlineY)
        {
            currentHeaveY = minSafeWaterlineY;
            if (heaveVelocity < 0f)
                heaveVelocity = 0f;
        }

        // Detect wave-crest landings, wave-piercing bow slices, & hard carving turns -> sea-spray & audio!
        if (canControl && speedRatio > 0.40f && Time.time >= nextWaveSplashTime)
        {
            bool isHeavy = activeProfile.isHeavyHull;
            float slamVelThreshold = isHeavy ? -0.22f : -0.34f;
            bool bottomedOut = prevHeaveVelocity < slamVelThreshold && heaveVelocity > prevHeaveVelocity;
            bool hardCarveSlam = turnIntensity > 0.66f && speedRatio > 0.55f && activeProfile.carveSprayFactor >= 0.9f;
            float crestPierceDepth = (supportWaveY + activeProfile.waterlineOffset) - currentHeaveY;
            bool wavePierced = pierceAllow > 0.08f && crestPierceDepth > 0.095f && speedRatio > 0.45f;

            if (bottomedOut || hardCarveSlam || wavePierced)
            {
                float pierceBoost = wavePierced ? Mathf.Clamp01(crestPierceDepth / pierceAllow) * 0.45f : 0f;
                float impactMag = Mathf.Clamp01((-prevHeaveVelocity - 0.10f) / (isHeavy ? 0.55f : 0.72f)
                                              + (isBoosting ? 0.28f : 0f)
                                              + (hardCarveSlam ? 0.26f : 0f)
                                              + pierceBoost);
                float clampedMag = Mathf.Max(0.30f, impactMag);
                CameraWaterSplashController.TriggerWaveSplash(clampedMag, isHeavy, smoothedSteer);
                SeaDynamicAudioController.PlayWaveSlam(clampedMag, isHeavy);
                if (boatSprayVfx != null)
                    boatSprayVfx.EmitWaveSlamBurst(clampedMag, isHeavy, smoothedSteer);
                if (SeaWorldCurvatureController.Instance != null)
                    SeaWorldCurvatureController.Instance.NotifyWaveSlam(Mathf.Max(0.42f, clampedMag));
                if (planeCameraController != null && clampedMag > 0.45f)
                    planeCameraController.AddImpulseShake((isHeavy ? 0.032f : 0.062f) * clampedMag, 0.13f);

                nextWaveSplashTime = Time.time + (isHeavy ? Random.Range(1.25f, 1.95f) : Random.Range(0.85f, 1.40f));
            }
        }
        prevHeaveVelocity = heaveVelocity;

        Vector3 pos = transform.position;
        pos.y = currentHeaveY;
        transform.position = pos;

        // 4. Roll (Heel angle):
        //    - Taregh (+18.5°): carves DEEP INWARD like a racing V-hull speedboat
        //    - Heydar 110 (-3.2°): razor-flat with authentic slight OUTWARD catamaran rail-stance
        //    - Azarakhsh (+11.8°): heavy deliberate inward monohull heel with slow oceanic inertia
        //    - Almohandes (+2.8°): rock-steady heavy warship platform
        float velNorm = CurrentLateralNormalized;
        float turnBlended = Mathf.Lerp(velNorm, smoothedSteer, 0.55f);
        float targetRoll = -turnBlended * activeProfile.maxTurnRollDeg
                           + waveRollDeg * activeProfile.waveRollMultiplier
                           + chopRoll;

        // Spring-damper roll gives genuine aquatic heel & settle feel
        float rollAccel = (targetRoll - currentRoll) * activeProfile.rollStiffness
                          - rollAngularVelocity * activeProfile.rollDamping;
        rollAngularVelocity += rollAccel * clampedDt;
        currentRoll += rollAngularVelocity * clampedDt;

        // 5. Yaw (Heading angle):
        //    - Taregh: aggressive stern hydro-drift (bow whips ahead of lateral velocity)
        //    - Heydar 110: razor-crisp on-rails catamaran cornering with almost zero tail-slide
        //    - Azarakhsh: authoritative balanced patrol turn
        //    - Almohandes: wide steady warship sweep
        float headingDrive = Mathf.Lerp(velNorm, smoothedSteer, activeProfile.driftSlipFactor);
        float targetYaw = headingDrive * activeProfile.maxTurnYawDeg;
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, 1f - Mathf.Exp(-activeProfile.yawSmoothSpeed * dt));

        // 6. Pitch (Bow trim, planing lift, manual throttle bow-rise & boost kick):
        float cruiseToThrottlePitch = Mathf.Lerp(
            activeProfile.cruisePlaningPitchDeg,
            activeProfile.boostPlaningPitchDeg,
            CurrentThrottle * 0.48f);
        float basePlaningPitch = canControl
            ? (isBoosting
                ? activeProfile.boostPlaningPitchDeg
                : Mathf.Lerp(activeProfile.idlePitchDeg, cruiseToThrottlePitch, speedRatio))
            : activeProfile.idlePitchDeg;

        float turnDip = turnIntensity * activeProfile.turnBowDipDeg * speedRatio;
        float chopPitch = canControl ? Mathf.Sin(chopPhase * 0.9f) * activeProfile.chopRollJitterDeg * 0.65f * speedRatio : 0f;
        float targetPitch = basePlaningPitch + boostPitchKick + turnDip + wavePitchDeg * activeProfile.wavePitchMultiplier + chopPitch;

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
