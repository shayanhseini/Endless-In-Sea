using DroneVision;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Stage 2 Shahed-136 3D Drone Flight Controller (faithful to the 3D Shahed Drone project's
/// PlaneController feel & unified DroneVisionInput wings flight gesture: Left/Right roll + Up/Down pitch).
/// Supports both live Computer Vision wings gestures (via DroneVisionInput in non-wheel mode)
/// and full keyboard WASD / Arrow Keys seamlessly, with smooth banking, pitching, spinning pusher propeller,
/// wingtip contrails, engine audio loop, and terminal dive autopilot into the American AA Flagship.
/// </summary>
public class ShahedDroneController : MonoBehaviour
{
    [Header("Flight Corridor & Handling (Matches 3D Shahed Project)")]
    [SerializeField] private float lateralSpeed = 12.5f;
    [SerializeField] private float verticalSpeed = 9.5f;
    [SerializeField] private float movementSmoothness = 9.5f;
    [SerializeField] private float xLimit = 9.5f;
    [SerializeField] private float minAltitudeY = 10.5f;
    [SerializeField] private float maxAltitudeY = 24.5f;

    [Header("Aerodynamic Attitude")]
    [SerializeField] private float maxRollDeg = 28f;
    [SerializeField] private float maxPitchDeg = 17f;
    [SerializeField] private float maxYawDeg = 10f;
    [SerializeField] private float rotationSmoothness = 6.5f;

    [Header("Propeller & Audio")]
    [SerializeField] private Transform propellerTransform;
    [SerializeField] private float propellerRpmDegPerSec = 2400f;
    [SerializeField] private AudioClip engineLoopClip;

    [Header("Health & Auto-Regeneration")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float regenDelaySeconds = 2.4f;
    [SerializeField] private float regenRatePerSecond = 18f;
    [SerializeField] private float hitInvulnerabilitySeconds = 0.72f;

    [Header("Terminal Dive AutoPilot")]
    [SerializeField] private float diveSpeed = 48f;
    [SerializeField] private float diveTurnSpeed = 8f;

    public Vector2 FlightInput { get; private set; }
    public bool IsControlEnabled { get; private set; }
    public bool IsTerminalDive { get; private set; }
    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public float HealthNormalized => maxHealth > 0.01f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f;
    public bool IsRegenerating { get; private set; }
    public bool HasActiveShield => shieldRemaining > 0f;
    public float ShieldRemaining => Mathf.Max(0f, shieldRemaining);
    public float ShieldDuration => shieldDuration;
    public bool HasActiveBoost => boostRemaining > 0f;
    public float BoostRemaining => Mathf.Max(0f, boostRemaining);
    public float BoostDuration => boostDuration;
    public bool IsInvulnerable => Time.time < invulnerableUntil || IsTerminalDive;

    private Vector3 targetPosition;
    private Vector2 smoothedCvInput;
    private float lockedZ;
    private float baseCruiseAltitude = 17.0f;

    // Health, regen & damage feedback state
    private float timeSinceLastDamage;
    private float damageWobbleTimer;
    private float damageWobbleSign = 1f;
    private ParticleSystem damageSmokePs;
    private Material damageSmokeMat;

    // Power-up state inside Stage 2
    private float shieldRemaining;
    private float shieldDuration = 7.0f;
    private float boostRemaining;
    private float boostDuration = 5.5f;
    private float invulnerableUntil = -1f;
    private GameObject shieldBubbleObj;
    private Material shieldBubbleMat;

    // Terminal dive state
    private Transform diveTarget;
    private Vector3 diveLocalOffset;
    private System.Action onDiveImpact;

    // Audio & trails
    private AudioSource engineAudio;
    private TrailRenderer leftWingTrail;
    private TrailRenderer rightWingTrail;

    public void Initialize(Transform prop, AudioClip engineClip, float startAltitudeY, float startZ, Material smokeMat = null)
    {
        if (prop != null) propellerTransform = prop;
        if (engineClip != null) engineLoopClip = engineClip;
        if (smokeMat != null) damageSmokeMat = smokeMat;
        baseCruiseAltitude = startAltitudeY;
        lockedZ = startZ;

        EnsureEngineAudio();
        EnsureWingtipTrails();
        EnsureAerialShieldVisual();
        EnsureDamageSmokeVisual();
        ResetForStageStart(startAltitudeY, startZ);
    }

    public void ResetForStageStart(float startAltitudeY, float startZ)
    {
        baseCruiseAltitude = startAltitudeY;
        lockedZ = startZ;
        targetPosition = new Vector3(0f, startAltitudeY, startZ);
        transform.position = targetPosition;
        transform.rotation = Quaternion.identity;

        FlightInput = Vector2.zero;
        smoothedCvInput = Vector2.zero;
        IsControlEnabled = false;
        IsTerminalDive = false;
        diveTarget = null;
        onDiveImpact = null;

        CurrentHealth = maxHealth;
        IsRegenerating = false;
        timeSinceLastDamage = regenDelaySeconds;
        damageWobbleTimer = 0f;
        UpdateDamageSmokeEmission();

        shieldRemaining = 0f;
        boostRemaining = 0f;
        invulnerableUntil = -1f;
        if (shieldBubbleObj != null) shieldBubbleObj.SetActive(false);

        ClearTrails();
        SetEngineSoundPlaying(true);
    }

    /// <summary>
    /// Applies hull damage to the Shahed-136 and resets the auto-regen delay timer.
    /// Returns true if the drone's health reached 0 (destroyed), false if it survived.
    /// </summary>
    public bool ApplyDamage(float amount)
    {
        if (amount <= 0f || CurrentHealth <= 0f)
            return CurrentHealth <= 0f;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        timeSinceLastDamage = 0f;
        IsRegenerating = false;
        invulnerableUntil = Time.time + hitInvulnerabilitySeconds;
        damageWobbleTimer = 0.38f;
        damageWobbleSign = Random.value < 0.5f ? -1f : 1f;
        UpdateDamageSmokeEmission();

        return CurrentHealth <= 0f;
    }

    public void SetControlEnabled(bool enabled)
    {
        IsControlEnabled = enabled;
        if (!enabled)
        {
            FlightInput = Vector2.zero;
            smoothedCvInput = Vector2.zero;
        }
        else
        {
            targetPosition = transform.position;
        }
    }

    public void ActivateAerialShield(float duration = 7.0f)
    {
        shieldDuration = Mathf.Max(2f, duration);
        bool wasActive = shieldRemaining > 0f;
        shieldRemaining = Mathf.Min(shieldRemaining + shieldDuration, 14f);
        if (shieldBubbleObj != null) shieldBubbleObj.SetActive(true);
        GameEvents.RaiseShieldActivated();
        SeaCombatHUDFeedback.ShowFloatingToast(
            wasActive ? $"+{Mathf.RoundToInt(shieldDuration)}s تمدید سپر پهپاد شاهد!" : $"سپر دفاعی پهپاد فعال ({Mathf.RoundToInt(shieldDuration)}s)",
            new Color(0.28f, 0.94f, 1.0f, 1f));
    }

    public void ActivateAerialBoost(float duration = 5.5f)
    {
        boostDuration = Mathf.Max(2f, duration);
        bool wasActive = boostRemaining > 0f;
        boostRemaining = Mathf.Min(boostRemaining + boostDuration, 12f);
        GameEvents.RaiseSpeedBoostActivated();
        SeaCombatHUDFeedback.ShowFloatingToast(
            wasActive ? $"+{Mathf.RoundToInt(boostDuration)}s تمدید سرعت شاهد!" : "توربو سرعت پهپاد شاهد فعال!",
            new Color(1.0f, 0.78f, 0.20f, 1f));
    }

    public bool TryConsumeShieldOnHit()
    {
        if (shieldRemaining <= 0f)
            return false;

        shieldRemaining = 0f;
        invulnerableUntil = Time.time + 0.95f;
        if (shieldBubbleObj != null) shieldBubbleObj.SetActive(false);
        GameEvents.RaiseShieldDeactivated();
        SeaCombatHUDFeedback.TriggerShieldBreakFlash();
        SeaDynamicAudioController.PlayShieldShatter();
        SeaCombatHUDFeedback.ShowFloatingToast("سپر پهپاد ضربه را دفع کرد!", new Color(0.32f, 0.96f, 1f, 1f), 1.3f);
        return true;
    }

    public void ClearPowerUpsSilent()
    {
        bool hadShield = shieldRemaining > 0f;
        bool hadBoost = boostRemaining > 0f;
        shieldRemaining = 0f;
        boostRemaining = 0f;
        if (shieldBubbleObj != null) shieldBubbleObj.SetActive(false);
        if (hadShield) GameEvents.RaiseShieldDeactivated();
        if (hadBoost) GameEvents.RaiseSpeedBoostDeactivated();
    }

    public void StartTerminalDive(Transform target, Vector3 localOffset, System.Action onImpact)
    {
        if (target == null) return;
        IsControlEnabled = false;
        IsTerminalDive = true;
        diveTarget = target;
        diveLocalOffset = localOffset;
        onDiveImpact = onImpact;
        FlightInput = Vector2.zero;
    }

    public void SetEngineSoundPlaying(bool playing)
    {
        if (engineAudio == null) return;
        if (playing)
        {
            if (!engineAudio.isPlaying && engineAudio.clip != null)
                engineAudio.Play();
        }
        else
        {
            if (engineAudio.isPlaying)
                engineAudio.Stop();
        }
    }

    private void OnDestroy()
    {
        if (shieldBubbleMat != null) Destroy(shieldBubbleMat);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        // Spin Shahed-136 rear pusher propeller continuously around local Z (flight forward axis)
        if (propellerTransform != null)
        {
            float rpmBoost = HasActiveBoost ? 1.45f : (IsTerminalDive ? 1.65f : 1.0f);
            propellerTransform.Rotate(0f, 0f, propellerRpmDegPerSec * rpmBoost * dt, Space.Self);
        }

        UpdatePowerUpTimers(dt);
        UpdateHealthRegeneration(dt);
        UpdateEngineAudio(dt);

        if (IsTerminalDive)
        {
            UpdateTerminalDive(dt);
            return;
        }

        if (!IsControlEnabled)
        {
            // Smooth hover attitude during takeoff intro
            float idleBob = Mathf.Sin(Time.time * 2.2f) * 0.14f;
            Quaternion levelRot = Quaternion.Euler(Mathf.Sin(Time.time * 1.4f) * 1.5f, 0f, Mathf.Cos(Time.time * 1.1f) * 2.0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, levelRot, 1f - Mathf.Exp(-5f * dt));
            Vector3 p = transform.position;
            p.y = Mathf.Lerp(p.y, targetPosition.y + idleBob, 1f - Mathf.Exp(-4f * dt));
            transform.position = p;
            return;
        }

        ReadFlightInput(dt);
        MoveDrone(dt);
        RotateDrone(dt);
    }

    private void ReadFlightInput(float dt)
    {
        bool leftPressed = false;
        bool rightPressed = false;
        bool downPressed = false;
        bool upPressed = false;

        if (Keyboard.current != null)
        {
            leftPressed |= Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed || Keyboard.current.numpad4Key.isPressed;
            rightPressed |= Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed || Keyboard.current.numpad6Key.isPressed;
            downPressed |= Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed || Keyboard.current.numpad2Key.isPressed;
            upPressed |= Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed || Keyboard.current.numpad8Key.isPressed;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        leftPressed |= UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.Keypad4);
        rightPressed |= UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow) || UnityEngine.Input.GetKey(KeyCode.Keypad6);
        downPressed |= UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow) || UnityEngine.Input.GetKey(KeyCode.Keypad2);
        upPressed |= UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow) || UnityEngine.Input.GetKey(KeyCode.Keypad8);
        float legacyH = UnityEngine.Input.GetAxisRaw("Horizontal");
        float legacyV = UnityEngine.Input.GetAxisRaw("Vertical");
        if (legacyH < -0.1f) leftPressed = true;
        if (legacyH > 0.1f) rightPressed = true;
        if (legacyV < -0.1f) downPressed = true;
        if (legacyV > 0.1f) upPressed = true;
#endif

        float h = (rightPressed ? 1f : 0f) - (leftPressed ? 1f : 0f);
        float v = (upPressed ? 1f : 0f) - (downPressed ? 1f : 0f);

        // Exact unified DroneVision wings flight reading (matching 3D Shahed project PlaneController!)
        Vector2 rawCv = Vector2.zero;
        DroneVisionInput vision = DroneVisionInput.Instance;
        if (vision != null && vision.IsLocked && vision.WingsOpen)
        {
            int cvH = vision.Horizontal;
            int cvV = vision.Vertical;
            float rollScale = Mathf.Lerp(0.75f, 1.0f, Mathf.Clamp01(Mathf.Abs(vision.Roll)));
            float pitchScale = Mathf.Lerp(0.75f, 1.0f, Mathf.Clamp01(Mathf.Abs(vision.Pitch)));
            rawCv.x = cvH != 0 ? Mathf.Sign(cvH) * rollScale : 0f;
            rawCv.y = cvV != 0 ? Mathf.Sign(cvV) * pitchScale : 0f;
        }

        smoothedCvInput = Vector2.Lerp(smoothedCvInput, rawCv, 1f - Mathf.Exp(-14f * dt));
        if (rawCv == Vector2.zero && smoothedCvInput.sqrMagnitude < 0.0004f)
            smoothedCvInput = Vector2.zero;

        h += smoothedCvInput.x;
        v += smoothedCvInput.y;

        FlightInput = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
    }

    private void MoveDrone(float dt)
    {
        float agilityBoost = HasActiveBoost ? 1.22f : 1.0f;
        targetPosition.x += FlightInput.x * lateralSpeed * agilityBoost * dt;
        targetPosition.y += FlightInput.y * verticalSpeed * agilityBoost * dt;
        targetPosition.z = lockedZ;

        targetPosition.x = Mathf.Clamp(targetPosition.x, -xLimit, xLimit);
        targetPosition.y = Mathf.Clamp(targetPosition.y, minAltitudeY, maxAltitudeY);

        float t = 1f - Mathf.Exp(-movementSmoothness * dt);
        Vector3 pos = Vector3.Lerp(transform.position, targetPosition, t);
        pos.x = Mathf.Clamp(pos.x, -xLimit, xLimit);
        pos.y = Mathf.Clamp(pos.y, minAltitudeY, maxAltitudeY);
        pos.z = lockedZ;
        transform.position = pos;
    }

    private void RotateDrone(float dt)
    {
        float wobbleRoll = 0f;
        if (damageWobbleTimer > 0f)
        {
            damageWobbleTimer = Mathf.Max(0f, damageWobbleTimer - dt);
            float t = damageWobbleTimer / 0.38f;
            wobbleRoll = Mathf.Sin(t * Mathf.PI * 3.5f) * 16f * t * damageWobbleSign;
        }

        float targetRoll = -FlightInput.x * maxRollDeg + wobbleRoll;
        float targetPitch = -FlightInput.y * maxPitchDeg;
        float targetYaw = FlightInput.x * maxYawDeg;

        Quaternion targetRot = Quaternion.Euler(targetPitch, targetYaw, targetRoll);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            1f - Mathf.Exp(-rotationSmoothness * dt)
        );
    }

    private void UpdateHealthRegeneration(float dt)
    {
        if (!IsControlEnabled || IsTerminalDive || CurrentHealth <= 0f)
        {
            IsRegenerating = false;
            return;
        }

        if (CurrentHealth < maxHealth)
        {
            timeSinceLastDamage += dt;
            if (timeSinceLastDamage >= regenDelaySeconds)
            {
                IsRegenerating = true;
                CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + regenRatePerSecond * dt);
                if (CurrentHealth >= maxHealth)
                {
                    CurrentHealth = maxHealth;
                    IsRegenerating = false;
                }
                UpdateDamageSmokeEmission();
            }
            else
            {
                IsRegenerating = false;
            }
        }
        else
        {
            IsRegenerating = false;
        }
    }

    private void EnsureDamageSmokeVisual()
    {
        if (damageSmokePs != null || damageSmokeMat == null) return;
        GameObject go = new GameObject("ShahedDamageSmoke");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.05f, -1.15f);

        damageSmokePs = go.AddComponent<ParticleSystem>();
        var main = damageSmokePs.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.24f, 0.22f, 0.22f, 0.52f),
            new Color(0.14f, 0.14f, 0.16f, 0.44f));
        main.maxParticles = 32;

        var em = damageSmokePs.emission;
        em.rateOverTime = 0f;

        var sol = damageSmokePs.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(1f, 1.85f)));

        var col = damageSmokePs.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(0.28f, 0.22f, 0.18f), 0f), new GradientColorKey(new Color(0.22f, 0.22f, 0.24f), 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var pr = damageSmokePs.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = damageSmokeMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void UpdateDamageSmokeEmission()
    {
        if (damageSmokePs == null) return;
        float hpNorm = HealthNormalized;
        var em = damageSmokePs.emission;
        if (hpNorm >= 0.55f || CurrentHealth <= 0f)
        {
            em.rateOverTime = 0f;
        }
        else
        {
            // Smoothly intensifies as drone HP drops below 55%, clears up as health regenerates!
            float severity = Mathf.InverseLerp(0.55f, 0.15f, hpNorm);
            em.rateOverTime = Mathf.Lerp(8f, 26f, severity);
        }
    }

    private void UpdateTerminalDive(float dt)
    {
        if (diveTarget == null)
        {
            IsTerminalDive = false;
            onDiveImpact?.Invoke();
            onDiveImpact = null;
            return;
        }

        Vector3 aimWorld = diveTarget.TransformPoint(diveLocalOffset);
        Vector3 toTarget = aimWorld - transform.position;
        float dist = toTarget.magnitude;

        if (dist <= 3.2f)
        {
            transform.position = aimWorld;
            IsTerminalDive = false;
            System.Action cb = onDiveImpact;
            onDiveImpact = null;
            cb?.Invoke();
            return;
        }

        Vector3 dir = toTarget / dist;
        transform.position += dir * (diveSpeed * dt);
        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 1f - Mathf.Exp(-diveTurnSpeed * dt));
    }

    private void UpdatePowerUpTimers(float dt)
    {
        if (shieldRemaining > 0f)
        {
            shieldRemaining -= dt;
            if (shieldBubbleObj != null && shieldBubbleObj.activeSelf)
            {
                float pulse = 1.0f + 0.04f * Mathf.Sin(Time.time * 5.2f);
                shieldBubbleObj.transform.localScale = new Vector3(3.4f, 1.55f, 3.7f) * pulse;
                if (shieldBubbleMat != null)
                {
                    bool warn = shieldRemaining < 2.2f;
                    Color c = warn
                        ? Color.Lerp(new Color(0.18f, 0.90f, 1.0f, 0.24f), new Color(1.0f, 0.62f, 0.14f, 0.34f), 0.5f + 0.5f * Mathf.Sin(Time.time * 14f))
                        : new Color(0.22f, 0.92f, 1.0f, 0.22f);
                    if (shieldBubbleMat.HasProperty("_BaseColor")) shieldBubbleMat.SetColor("_BaseColor", c);
                }
            }
            if (shieldRemaining <= 0f)
            {
                shieldRemaining = 0f;
                if (shieldBubbleObj != null) shieldBubbleObj.SetActive(false);
                GameEvents.RaiseShieldDeactivated();
            }
        }

        if (boostRemaining > 0f)
        {
            boostRemaining -= dt;
            if (boostRemaining <= 0f)
            {
                boostRemaining = 0f;
                GameEvents.RaiseSpeedBoostDeactivated();
            }
        }
    }

    private void EnsureEngineAudio()
    {
        if (engineAudio == null)
            engineAudio = gameObject.AddComponent<AudioSource>();

        if (engineLoopClip != null && engineLoopClip.loadState != AudioDataLoadState.Loaded)
            engineLoopClip.LoadAudioData();

        engineAudio.clip = engineLoopClip;
        engineAudio.loop = true;
        engineAudio.playOnAwake = false;
        engineAudio.spatialBlend = 0f;
        engineAudio.priority = 64;
        engineAudio.volume = 0.58f;
        engineAudio.pitch = 1.02f;
    }

    private void UpdateEngineAudio(float dt)
    {
        if (engineAudio == null || engineAudio.clip == null) return;

        // Auto-recover playback if audio context unlocked after spawn (WebGL / Editor focus)
        if (!engineAudio.isPlaying && Time.timeScale > 0.01f && gameObject.activeInHierarchy)
        {
            if (engineAudio.clip.loadState != AudioDataLoadState.Loaded)
                engineAudio.clip.LoadAudioData();
            engineAudio.Play();
        }

        if (!engineAudio.isPlaying) return;
        float targetPitch = IsTerminalDive ? 1.42f : (HasActiveBoost ? 1.26f : 1.00f + FlightInput.magnitude * 0.14f);
        float targetVol = Time.timeScale <= 0.01f ? 0f : (IsTerminalDive ? 0.86f : (HasActiveBoost ? 0.74f : 0.58f));
        engineAudio.pitch = Mathf.Lerp(engineAudio.pitch, targetPitch, 1f - Mathf.Exp(-6f * dt));
        engineAudio.volume = Mathf.Lerp(engineAudio.volume, targetVol, 1f - Mathf.Exp(-8f * dt));
    }

    private void EnsureWingtipTrails()
    {
        if (leftWingTrail != null) return;
        leftWingTrail = CreateWingTrail("LeftWingTrail", new Vector3(-1.22f, 0.02f, -1.20f));
        rightWingTrail = CreateWingTrail("RightWingTrail", new Vector3(1.22f, 0.02f, -1.20f));
    }

    private TrailRenderer CreateWingTrail(string objName, Vector3 localPos)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        tr.time = 0.38f;
        tr.minVertexDistance = 0.12f;
        tr.startWidth = 0.09f;
        tr.endWidth = 0.01f;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1.0f, 0.40f));
        tr.material = mat;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.92f, 1f), 1f) },
            new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        tr.colorGradient = g;
        return tr;
    }

    public void ClearTrails()
    {
        if (leftWingTrail != null) leftWingTrail.Clear();
        if (rightWingTrail != null) rightWingTrail.Clear();
    }

    private void EnsureAerialShieldVisual()
    {
        if (shieldBubbleObj != null) return;
        shieldBubbleObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldBubbleObj.name = "ShahedEnergyShield";
        Collider c = shieldBubbleObj.GetComponent<Collider>();
        if (c != null) Destroy(c);
        shieldBubbleObj.transform.SetParent(transform, false);
        shieldBubbleObj.transform.localPosition = Vector3.zero;
        shieldBubbleObj.transform.localScale = new Vector3(3.4f, 1.55f, 3.7f);

        MeshRenderer mr = shieldBubbleObj.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Shader sh = Shader.Find("EndlessInSea/URP Tactical Energy Shield")
                 ?? Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Sprites/Default");
        shieldBubbleMat = new Material(sh);
        if (shieldBubbleMat.HasProperty("_Surface")) shieldBubbleMat.SetFloat("_Surface", 1f);
        if (shieldBubbleMat.HasProperty("_BaseColor")) shieldBubbleMat.SetColor("_BaseColor", new Color(0.22f, 0.92f, 1.0f, 0.22f));
        if (shieldBubbleMat.HasProperty("_DeployProgress")) shieldBubbleMat.SetFloat("_DeployProgress", 1f);
        if (shieldBubbleMat.HasProperty("_OverallAlpha")) shieldBubbleMat.SetFloat("_OverallAlpha", 0.85f);
        mr.sharedMaterial = shieldBubbleMat;
        shieldBubbleObj.SetActive(false);
    }
}
