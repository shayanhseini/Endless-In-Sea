using System.Collections;
using System.Collections.Generic;
using DroneVision;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Stage 2 Seamless Aerial Combat Orchestrator (Shahed-136 Drone Mission):
/// Triggered automatically after the player wins Stage 1 (boat mission + 4s Oil Tanker explosion watch).
/// - Seamlessly switches unified DroneVision Computer Vision from Steering Wheel (L/R) to
///   Shahed-136 Wings mode (L/R bank + Up/Down pitch) without reopening the webcam or dropping player lock!
/// - Keeps the live Persian Gulf ocean, horizon, and chosen Stormy/Sunny weather atmosphere active.
/// - Spawns optimized Blue/Red barrage balloons from the 3D Shahed project in the sky corridor.
/// - Spawns Hunyuan 3D American Anti-Air Warships (US Navy Aegis Destroyers) on the sea below
///   that actively fire guided VLS SAM missiles and Phalanx CIWS anti-air flak bursts upward at the drone.
/// - Culminates in a climactic Shahed-136 terminal dive into the American AA Flagship Destroyer,
///   followed by a 4-second victory explosion showcase before cleanly resetting CV & cycling to Stage 1!
/// </summary>
public class ShahedStageManager : MonoBehaviour
{
    public static ShahedStageManager Instance { get; private set; }

    [Header("Stage 2 Assets (Wired by AerialStageInstaller)")]
    [SerializeField] private GameObject shahedPrefab;
    [SerializeField] private GameObject balloonBluePrefab;
    [SerializeField] private GameObject balloonRedPrefab;
    [SerializeField] private GameObject americanWarshipPrefab;
    [SerializeField] private GameObject finalOilTankerPrefab;
    [SerializeField] private GameObject shieldPickupPrefab;
    [SerializeField] private GameObject speedPickupPrefab;
    [SerializeField] private AudioClip shahedEngineClip;
    [SerializeField] private AudioClip aaMissileLaunchClip;

    [Header("Stage 2 Pacing & Flight Corridor")]
    [SerializeField] private float stageDurationSeconds = 75f;
    [SerializeField] private float courseLengthMeters = 900f;
    [SerializeField] private float cruiseAltitudeY = 17.0f;
    [SerializeField] private float droneZ = 0f;
    [SerializeField] private float baseAirSpeed = 19.5f;
    [SerializeField] private float boostAirSpeedMultiplier = 1.55f;
    [SerializeField] private Vector3 chaseCameraOffset = new Vector3(0f, 2.35f, -7.2f);
    [SerializeField] private float chaseNormalFov = 64f;
    [SerializeField] private float chaseBoostFov = 73f;

    [Header("Stage 2 Drone Hull Damage Tuning")]
    [SerializeField] private float ciwsFlakDamage = 14f;
    [SerializeField] private float aaMissileDamage = 26f;
    [SerializeField] private float balloonCollisionDamage = 26f;

    public bool IsAerialStageActive { get; private set; }
    public bool CanWarshipsFire => IsAerialStageActive && stageRunning && !stageEnding && !isPaused;

    public void SyncPauseState(bool paused)
    {
        isPaused = paused;
    }

    private bool stageRunning;
    private bool stageEnding;
    private bool isPaused;
    private bool finalTargetSpawned;
    private bool finalTargetDestroyed;
    private bool terminalDiveStarted;

    private float remainingTime;
    private float distanceTravelled;
    private float nextBalloonWaveZ;
    private float nextWarshipSpawnZ;
    private float nextPickupSpawnZ;
    private float nextMissileAlertSoundTime;
    private float wingsDroppedTimer;
    private float nextWingsReminderTime;
    private int lastEncounterPattern = -1;

    // Scene references
    private GameManager gameManager;
    private SeaUIController seaUI;
    private DifficultyManager difficultyManager;
    private GameAudioController gameAudio;
    private GameMusicController gameMusic;
    private Camera mainCamera;
    private PlaneController boatController;
    private PlaneCameraController boatCameraController;
    private ChunkManager chunkManager;

    // Stage 2 runtime objects
    private Transform stageRoot;
    private ShahedDroneController shahedDrone;
    private Transform finalOilTanker;
    private float finalOilTankerYaw = 62f;
    private float finalOilTankerSwellPhase;
    private readonly List<AerialBalloonObstacle> activeBalloons = new List<AerialBalloonObstacle>();
    private readonly List<AmericanAAWarshipController> activeWarships = new List<AmericanAAWarshipController>();
    private readonly List<AerialStagePickup> activePickups = new List<AerialStagePickup>();
    private readonly List<AmericanAAMissile> activeMissiles = new List<AmericanAAMissile>();

    // Shared Stage 2 VFX materials, procedural soft textures & audio
    private Texture2D softGlowTex;
    private Texture2D smokePuffTex;
    private Texture2D trailRibbonTex;
    private Material aaFlameMat;
    private Material aaTrailMat;
    private Material aaTracerMat;
    private Material aaSmokeMat;
    private AudioSource aaSfxSource;

    // Camera dynamics
    private float shakeIntensity;
    private float shakeDuration = 0.25f;
    private float shakeRemaining;
    private Vector3 camCurrentPos;
    private Quaternion camCurrentRot;

    public static ShahedStageManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        ShahedStageManager existing = FindFirstObjectByType<ShahedStageManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("ShahedStageManager");
        Instance = go.AddComponent<ShahedStageManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureSharedResources();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (aaFlameMat != null) Destroy(aaFlameMat);
        if (aaTrailMat != null) Destroy(aaTrailMat);
        if (aaTracerMat != null) Destroy(aaTracerMat);
        if (aaSmokeMat != null) Destroy(aaSmokeMat);
        if (softGlowTex != null) Destroy(softGlowTex);
        if (smokePuffTex != null) Destroy(smokePuffTex);
        if (trailRibbonTex != null) Destroy(trailRibbonTex);
    }

    private void Update()
    {
        // Developer / QA shortcut: press F8 during active Stage 1 play to jump directly into Stage 2 Shahed-136!
        bool f8Down = (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame);
#if ENABLE_LEGACY_INPUT_MANAGER
        f8Down |= Input.GetKeyDown(KeyCode.F8);
#endif
        if (!IsAerialStageActive && f8Down)
        {
            var gm = FindFirstObjectByType<GameManager>();
            if (gm != null && (gm.State == GameState.Playing || gm.State == GameState.Waiting))
            {
                BeginAerialStageAfterBoatVictory();
                return;
            }
        }

        if (!IsAerialStageActive)
            return;

        // Support clean pause toggle during Stage 2
        bool pauseDown = (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame));
#if ENABLE_LEGACY_INPUT_MANAGER
        pauseDown |= Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
        if (pauseDown && stageRunning && !stageEnding)
        {
            isPaused = !isPaused;
            if (seaUI != null) seaUI.SetPaused(isPaused);
            else Time.timeScale = isPaused ? 0f : 1f;
        }

        if (isPaused || Time.timeScale <= 0.001f)
            return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        if (stageRunning && !stageEnding)
        {
            UpdateAerialGameplay(dt);
        }

        UpdateChaseCamera(dt);
    }

    /// <summary>
    /// Entry point invoked automatically after Stage 1 Boat Victory (+ 4s Oil Tanker explosion hold).
    /// </summary>
    public void BeginAerialStageAfterBoatVictory()
    {
        if (IsAerialStageActive) return;

        CacheSceneReferences();
        EnsureSharedResources();

        IsAerialStageActive = true;
        stageRunning = false;
        stageEnding = false;
        isPaused = false;
        Time.timeScale = 1f;

        // 1. Switch unified Computer Vision seamlessly from Steering Wheel (L/R) -> Shahed Wings (L/R + Up/Down)!
        if (DroneVisionInput.Instance != null)
        {
            DroneVisionInput.Instance.SetPaused(false);
            DroneVisionInput.Instance.SetSteeringWheelMode(false);
        }

        // 2. Capture exact Stage 1 ocean Z anchor so Shahed-136 flies directly over the live Persian Gulf horizon skirt!
        droneZ = boatController != null ? boatController.transform.position.z : -174.4f;

        // Cleanly park Stage 1 speedboat, strait obstacle chunks & marine spray (keep open Persian Gulf ocean & weather!)
        ParkStage1SeaObjects();

        // 3. Spawn & initialize Stage 2 container + Shahed-136 3D drone
        if (stageRoot != null) Destroy(stageRoot.gameObject);
        stageRoot = new GameObject("ShahedAerialStageRoot").transform;

        SpawnShahedPlayer();

        // 4. Keep HUD visible cleanly & ensure epic Gameplay Music plays (NEVER menu music!)
        if (gameMusic != null)
            gameMusic.SwitchToGameMusic();

        if (seaUI != null)
        {
            seaUI.SetHudVisibleExternal(true);
            seaUI.PrepareForAerialStageHud();
        }

        // 5. Run smooth cinematic climb from ocean surface right up behind the flying Shahed-136!
        StartCoroutine(CinematicAerialTakeoffRoutine());
    }

    private IEnumerator CinematicAerialTakeoffRoutine()
    {
        // Big animated visual guide teaching the player to spread both arms wide like Shahed-136 wings!
        SeaCombatHUDFeedback.ShowDroneWingsGuide(5.4f);

        Vector3 startCamPos = mainCamera != null ? mainCamera.transform.position : new Vector3(0f, 4f, -10f);
        Quaternion startCamRot = mainCamera != null ? mainCamera.transform.rotation : Quaternion.identity;

        Vector3 endCamPos = shahedDrone.transform.position + chaseCameraOffset;
        Quaternion endCamRot = Quaternion.LookRotation((shahedDrone.transform.position + Vector3.forward * 22f) - endCamPos, Vector3.up);

        // Pre-populate opening sky balloons & first escort American Anti-Air Warship on the horizon!
        ResetStage2RunCounters();
        PrepopulateInitialAerialWorld();

        float elapsed = 0f;
        const float climbDur = 1.85f;
        while (elapsed < climbDur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / climbDur));
            if (mainCamera != null)
            {
                mainCamera.transform.position = Vector3.Lerp(startCamPos, endCamPos, t);
                mainCamera.transform.rotation = Quaternion.Slerp(startCamRot, endCamRot, t);
                mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, chaseNormalFov, t);
            }
            yield return null;
        }

        if (mainCamera != null)
        {
            camCurrentPos = endCamPos;
            camCurrentRot = endCamRot;
            mainCamera.transform.position = camCurrentPos;
            mainCamera.transform.rotation = camCurrentRot;
        }

        stageRunning = true;
        shahedDrone.SetControlEnabled(true);
        SeaCombatHUDFeedback.UpdateDroneHealthHud(true, shahedDrone.CurrentHealth, shahedDrone.MaxHealth, false);
    }

    private void ResetStage2RunCounters()
    {
        ClearSpawnedEntities();
        remainingTime = stageDurationSeconds;
        distanceTravelled = 0f;
        finalTargetSpawned = false;
        finalTargetDestroyed = false;
        terminalDiveStarted = false;
        finalOilTanker = null;
        lastEncounterPattern = -1;
        wingsDroppedTimer = 0f;
        nextWingsReminderTime = 0f;
        nextBalloonWaveZ = 78f;
        nextWarshipSpawnZ = 175f;
        nextPickupSpawnZ = 110f;
    }

    private void PrepopulateInitialAerialWorld()
    {
        // Opening sparse, spacious aerial scatter with generous grace distance while player spreads arms into wings pose
        SpawnOrganicAerialEncounter(droneZ + 128f, allowPickupBonus: false);
        SpawnOrganicAerialEncounter(droneZ + 222f, allowPickupBonus: false);
        nextBalloonWaveZ = 318f;

        // Opening Blue Shield Balloon ahead in an accessible lane
        SpawnPickup(AerialStagePickup.Kind.Shield, new Vector3(Random.Range(-2.8f, 2.8f), cruiseAltitudeY + Random.Range(-0.8f, 1.2f), droneZ + 162f));
        nextPickupSpawnZ = 305f;

        // First patrolling Hunyuan 3D American Anti-Air Destroyer cruising off to one side below
        float side = Random.value < 0.5f ? -1f : 1f;
        SpawnAmericanWarship(zPos: droneZ + 215f, xOffset: side * Random.Range(14f, 22f), yawDeg: side < 0f ? 158f : 202f, isFlagship: false);
        nextWarshipSpawnZ = 365f;
    }

    private void UpdateAerialGameplay(float dt)
    {
        GameDifficulty diff = difficultyManager != null ? difficultyManager.CurrentDifficulty : DifficultyManager.SelectedDifficulty;
        float diffSpeedMult = diff == GameDifficulty.Easy ? 0.90f : (diff == GameDifficulty.Hard ? 1.14f : 1.0f);
        float progress = Mathf.Clamp01(distanceTravelled / Mathf.Max(1f, courseLengthMeters));
        float curAirSpeed = Mathf.Lerp(baseAirSpeed, baseAirSpeed * 1.18f, progress) * diffSpeedMult;
        if (shahedDrone != null && shahedDrone.HasActiveBoost)
            curAirSpeed *= boostAirSpeedMultiplier;

        // Advance forward aerial distance & countdown timer
        float stepDist = curAirSpeed * dt;
        distanceTravelled += stepDist;

        if (!terminalDiveStarted)
        {
            remainingTime -= dt;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                HandleStage2Defeat("زمان ماموریت هوایی به پایان رسید · شروع مجدد...");
                return;
            }
        }

        // Gentle CV wings-pose reminder if webcam player is locked on Stage 2 but dropped their arms for > 2s
        if (!terminalDiveStarted && !SeaCombatHUDFeedback.IsDroneWingsGuideVisible)
        {
            DroneVisionInput vision = DroneVisionInput.Instance;
            if (vision != null && vision.IsLocked && !vision.WingsOpen)
            {
                wingsDroppedTimer += dt;
                if (wingsDroppedTimer >= 2.0f && Time.time >= nextWingsReminderTime)
                {
                    nextWingsReminderTime = Time.time + 6.5f;
                    SeaCombatHUDFeedback.ShowFloatingToast(
                        "دست‌ها را مانند بال‌های پهپاد از دو طرف باز کنید!",
                        new Color(0.28f, 0.92f, 1.0f, 1f),
                        2.3f
                    );
                }
            }
            else
            {
                wingsDroppedTimer = 0f;
            }
        }

        // Scroll Persian Gulf ocean waves & distant Hormuz islands smoothly beneath the flying Shahed-136
        if (SeaWorldCurvatureController.Instance != null)
        {
            SeaWorldCurvatureController.Instance.AddAerialTravelDistance(stepDist * 0.55f);
        }

        // Spawn sparse, organic Bomb Balloon encounters until final Oil Tanker approach
        if (!finalTargetSpawned && distanceTravelled + 240f >= nextBalloonWaveZ && progress < 0.78f)
        {
            SpawnOrganicAerialEncounter(droneZ + Random.Range(235f, 260f), allowPickupBonus: true);
            float minGap = diff == GameDifficulty.Easy ? 92f : (diff == GameDifficulty.Hard ? 62f : 76f);
            float maxGap = diff == GameDifficulty.Easy ? 126f : (diff == GameDifficulty.Hard ? 92f : 110f);
            nextBalloonWaveZ += Random.Range(minGap, maxGap);
        }

        // Spawn patrolling Hunyuan 3D American Anti-Air Warships on the Persian Gulf waves below
        // Stop spawning warships well before the final Oil Tanker so the finale target sits cleanly alone!
        if (!finalTargetSpawned && distanceTravelled + 240f >= nextWarshipSpawnZ && progress < 0.56f)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            float xShip = side * Random.Range(14f, 24f);
            float yaw = side < 0f ? Random.Range(150f, 174f) : Random.Range(186f, 210f);
            SpawnAmericanWarship(zPos: droneZ + Random.Range(235f, 260f), xOffset: xShip, yawDeg: yaw, isFlagship: false);
            float shipGap = diff == GameDifficulty.Easy ? 265f : (diff == GameDifficulty.Hard ? 200f : 235f);
            nextWarshipSpawnZ += shipGap + Random.Range(-22f, 30f);
        }

        // Spawn Blue Shield Balloons cleanly in reachable airspace (Boost removed completely from Stage 2!)
        if (!finalTargetSpawned && distanceTravelled + 220f >= nextPickupSpawnZ && progress < 0.76f)
        {
            Vector3 pPos = new Vector3(Random.Range(-5.6f, 5.6f), Random.Range(13.2f, 20.8f), droneZ + Random.Range(215f, 238f));
            SpawnPickup(AerialStagePickup.Kind.Shield, pPos);
            nextPickupSpawnZ += Random.Range(165f, 220f);
        }

        // Spawn Climactic Final OIL TANKER Target ALONE on the horizon (no escort warship beside it!)
        if (!finalTargetSpawned && progress >= 0.80f)
        {
            finalTargetSpawned = true;
            SpawnFinalOilTanker(droneZ + 230f);

            SeaCombatHUDFeedback.ShowFloatingToast(
                "نفت‌کش هدف در دیدرس — آماده شیرجه نهایی شاهد ۱۳۶!",
                new Color(1.0f, 0.78f, 0.18f, 1f),
                2.8f
            );
            if (finalOilTanker != null)
                GameEvents.RaiseFinalGroundActivated(finalOilTanker);
        }

        // Step & collide Red Bomb Balloons (3D ellipsoid hitbox covering balloon + hanging bomb box!)
        Vector3 dronePos = shahedDrone.transform.position;
        for (int i = activeBalloons.Count - 1; i >= 0; i--)
        {
            AerialBalloonObstacle b = activeBalloons[i];
            if (b == null) { activeBalloons.RemoveAt(i); continue; }
            b.StepScroll(curAirSpeed, dt);

            if (!b.IsConsumed && !terminalDiveStarted && b.CheckHit(dronePos))
            {
                b.MarkConsumed();
                HandleShahedHitByBalloon(b.transform.position);
                if (stageEnding) return;
            }

            if (b.transform.position.z < droneZ - 26f)
            {
                Destroy(b.gameObject);
                activeBalloons.RemoveAt(i);
            }
        }

        // Step & collect Blue Shield Balloons (generous 3D ellipsoid covering balloon + box!)
        for (int i = activePickups.Count - 1; i >= 0; i--)
        {
            AerialStagePickup pk = activePickups[i];
            if (pk == null) { activePickups.RemoveAt(i); continue; }
            pk.StepScroll(curAirSpeed, dt);

            if (!pk.IsConsumed && !terminalDiveStarted && pk.CheckCollected(dronePos))
            {
                Vector3 hitPos = pk.transform.position;
                pk.MarkConsumed();
                shahedDrone.ActivateAerialShield(8.5f);
                SpawnMidAirExplosion(hitPos, shieldAbsorbed: true);
                SeaCombatHUDFeedback.TriggerAbilityExtendFlash(isBoost: false);
            }

            if (pk.transform.position.z < droneZ - 24f)
            {
                Destroy(pk.gameObject);
                activePickups.RemoveAt(i);
            }
        }

        // Step patrolling American Anti-Air Warships
        for (int i = activeWarships.Count - 1; i >= 0; i--)
        {
            AmericanAAWarshipController w = activeWarships[i];
            if (w == null) { activeWarships.RemoveAt(i); continue; }

            float shipScroll = terminalDiveStarted ? curAirSpeed * 0.22f : curAirSpeed * 0.80f;
            w.StepScroll(shipScroll, dt);

            if (w.transform.position.z < droneZ - 75f)
            {
                Destroy(w.gameObject);
                activeWarships.RemoveAt(i);
            }
        }

        // Step Final Oil Tanker on Persian Gulf waves
        if (finalOilTanker != null)
        {
            Vector3 tp = finalOilTanker.position;
            float tankerScroll = terminalDiveStarted ? curAirSpeed * 0.16f : curAirSpeed * 0.78f;
            tp.z -= tankerScroll * dt;
            float waveY = SeaWaveField.SampleHeight(tp.x, tp.z);
            tp.y = Mathf.Lerp(SeaWaveField.SeaLevel - 0.20f, waveY - 0.20f, 0.35f);
            finalOilTanker.position = tp;

            float pitch = Mathf.Sin(Time.time * 0.55f + finalOilTankerSwellPhase) * 0.85f;
            float roll = Mathf.Cos(Time.time * 0.42f + finalOilTankerSwellPhase) * 1.15f;
            if (finalTargetDestroyed) roll += 8.5f;
            finalOilTanker.rotation = Quaternion.Euler(pitch, finalOilTankerYaw, roll);
        }

        // Trigger Shahed-136 Terminal Dive once within strike distance of the Final Oil Tanker!
        if (finalTargetSpawned && !terminalDiveStarted && finalOilTanker != null)
        {
            float distToTanker = finalOilTanker.position.z - droneZ;
            if (distToTanker <= 78f)
            {
                BeginFinalShahedDive();
            }
        }

        // Clean dead missile refs
        for (int i = activeMissiles.Count - 1; i >= 0; i--)
        {
            if (activeMissiles[i] == null || !activeMissiles[i].IsActive)
                activeMissiles.RemoveAt(i);
        }

        // Push live telemetry & Shahed-136 Health Bar into existing Persian HUD
        if (shahedDrone != null)
        {
            SeaCombatHUDFeedback.UpdateDroneHealthHud(
                visible: true,
                currentHp: shahedDrone.CurrentHealth,
                maxHp: shahedDrone.MaxHealth,
                isRegenerating: shahedDrone.IsRegenerating
            );

            if (seaUI != null)
            {
                float metersLeft = Mathf.Max(0f, courseLengthMeters - distanceTravelled);
                float lateralNorm = Mathf.Clamp(shahedDrone.transform.position.x / 9.5f, -1f, 1f);
                seaUI.UpdateAerialStageHud(
                    remainingTime,
                    progress,
                    metersLeft,
                    lateralNorm,
                    shahedDrone.FlightInput.x,
                    shahedDrone.HasActiveShield,
                    shahedDrone.ShieldRemaining,
                    shahedDrone.ShieldDuration,
                    shahedDrone.HasActiveBoost,
                    shahedDrone.BoostRemaining,
                    shahedDrone.BoostDuration
                );
            }
        }
    }

    private void BeginFinalShahedDive()
    {
        terminalDiveStarted = true;
        ClearActiveMissiles();

        SeaCombatHUDFeedback.ShowFloatingToast(
            "قفل کامل روی نفت‌کش — شیرجه نهایی پهپاد شاهد ۱۳۶!",
            new Color(1.0f, 0.82f, 0.18f, 1f),
            2.4f
        );

        shahedDrone.StartTerminalDive(
            finalOilTanker,
            new Vector3(0f, 5.2f, 0f),
            onImpact: HandleStage2VictoryImpact
        );
    }

    private void HandleStage2VictoryImpact()
    {
        if (stageEnding) return;
        stageEnding = true;
        stageRunning = false;
        finalTargetDestroyed = true;
        SeaCombatHUDFeedback.HideDroneWingsGuide();
        SeaCombatHUDFeedback.UpdateDroneHealthHud(false, 0f, 100f, false);

        Vector3 impactPos = finalOilTanker != null
            ? finalOilTanker.TransformPoint(new Vector3(0f, 5.2f, 0f))
            : shahedDrone.transform.position;

        // Hide Shahed-136 on impact (kamikaze detonation!)
        if (shahedDrone != null)
        {
            shahedDrone.SetEngineSoundPlaying(false);
            shahedDrone.ClearPowerUpsSilent();
            shahedDrone.gameObject.SetActive(false);
        }

        // Multi-stage colossal Oil Tanker explosion (midship + secondary hull fireballs + towering oil smoke!)
        SpawnWarshipVictoryExplosion(impactPos, finalOilTanker);
        if (finalOilTanker != null)
        {
            SpawnWarshipVictoryExplosion(finalOilTanker.TransformPoint(new Vector3(0f, 4.5f, 12f)), finalOilTanker);
            SpawnWarshipVictoryExplosion(finalOilTanker.TransformPoint(new Vector3(0f, 4.5f, -12f)), finalOilTanker);
        }
        if (gameAudio != null) gameAudio.PlayExplosionSound(impactPos);
        SeaDynamicAudioController.PlayHullHeavyImpact(isUsv: true);
        SeaDynamicAudioController.PlayVictorySting();
        AddCameraShake(0.75f, 0.70f);

        SeaCombatHUDFeedback.ShowFloatingToast(
            "نفت‌کش هدف منهدم شد — پیروزی کامل!",
            new Color(0.28f, 0.96f, 0.56f, 1f),
            3.8f
        );

        StartCoroutine(Stage2VictoryHoldAndReturnRoutine());
    }

    private IEnumerator Stage2VictoryHoldAndReturnRoutine()
    {
        // Hold 4.0 full seconds watching the Oil Tanker burn & explode before looping seamlessly to Stage 1!
        yield return new WaitForSecondsRealtime(4.0f);

        // Switch unified CV cleanly BACK to Boat Steering Wheel mode & immediately start Stage 1 from the beginning!
        if (DroneVisionInput.Instance != null)
        {
            DroneVisionInput.Instance.SetSteeringWheelMode(true);
            DroneVisionInput.Instance.SetPaused(false);
        }

        IsAerialStageActive = false;
        Time.timeScale = 1f;
        GameManager.AutoRestartNextRound = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NotifyWarshipMissileLaunched(AmericanAAMissile missile, Vector3 launchPos)
    {
        if (missile != null)
            activeMissiles.Add(missile);

        if (Time.time >= nextMissileAlertSoundTime)
        {
            nextMissileAlertSoundTime = Time.time + 1.8f;
            GameEvents.RaiseLaunchMissile();
            if (aaSfxSource != null && aaMissileLaunchClip != null)
                aaSfxSource.PlayOneShot(aaMissileLaunchClip, 0.72f);
            SeaCombatHUDFeedback.ShowFloatingToast("هشدار: شلیک موشک پدافندی از ناو آمریکایی!", new Color(0.98f, 0.24f, 0.24f, 1f), 1.4f);
        }
    }

    private void HandleShahedHitByBalloon(Vector3 pos)
    {
        if (shahedDrone == null || shahedDrone.IsInvulnerable || stageEnding)
            return;

        if (shahedDrone.TryConsumeShieldOnHit())
        {
            SpawnMidAirExplosion(pos, shieldAbsorbed: true);
            AddCameraShake(0.32f, 0.28f);
            return;
        }

        bool destroyed = shahedDrone.ApplyDamage(balloonCollisionDamage);
        SeaCombatHUDFeedback.UpdateDroneHealthHud(!destroyed, shahedDrone.CurrentHealth, shahedDrone.MaxHealth, false);

        if (!destroyed)
        {
            SpawnMidAirExplosion(pos, shieldAbsorbed: false);
            SeaDynamicAudioController.PlayHullBump(0.85f, isRockScrape: false, isUsv: false);
            SeaCombatHUDFeedback.TriggerDamageFlash(0.42f);
            AddCameraShake(0.38f, 0.30f);
            int hpPct = Mathf.Max(1, Mathf.RoundToInt(shahedDrone.HealthNormalized * 100f));
            SeaCombatHUDFeedback.ShowFloatingToast($"برخورد با بالون! سلامت پهپاد: {hpPct}٪", new Color(1.0f, 0.56f, 0.20f, 1f), 1.35f);
            return;
        }

        SpawnMidAirExplosion(pos, shieldAbsorbed: false);
        HandleStage2Defeat("پهپاد در برخورد با بالون منهدم شد · شروع مجدد...");
    }

    public void HandleShahedHitByAA(Vector3 pos, bool isMissile)
    {
        if (shahedDrone == null || shahedDrone.IsInvulnerable || stageEnding)
            return;

        if (shahedDrone.TryConsumeShieldOnHit())
        {
            SpawnMidAirExplosion(pos, shieldAbsorbed: true);
            AddCameraShake(0.36f, 0.30f);
            return;
        }

        float dmg = isMissile ? aaMissileDamage : ciwsFlakDamage;
        bool destroyed = shahedDrone.ApplyDamage(dmg);
        SeaCombatHUDFeedback.UpdateDroneHealthHud(!destroyed, shahedDrone.CurrentHealth, shahedDrone.MaxHealth, false);

        if (!destroyed)
        {
            SpawnMidAirExplosion(pos, shieldAbsorbed: false);
            SeaDynamicAudioController.PlayHullBump(isMissile ? 0.98f : 0.72f, isRockScrape: false, isUsv: isMissile);
            SeaCombatHUDFeedback.TriggerDamageFlash(isMissile ? 0.52f : 0.34f);
            AddCameraShake(isMissile ? 0.44f : 0.28f, isMissile ? 0.34f : 0.22f);
            int hpPct = Mathf.Max(1, Mathf.RoundToInt(shahedDrone.HealthNormalized * 100f));
            string hitLabel = isMissile ? "اصابت موشک پدافندی!" : "اصابت آتش ضدهوایی!";
            SeaCombatHUDFeedback.ShowFloatingToast($"{hitLabel} سلامت پهپاد: {hpPct}٪", new Color(1.0f, 0.42f, 0.22f, 1f), 1.30f);
            return;
        }

        SpawnMidAirExplosion(pos, shieldAbsorbed: false);
        string msg = isMissile
            ? "پهپاد با موشک پدافندی ناو منهدم شد · شروع مجدد..."
            : "پهپاد زیر آتش ضدهوایی ناو منهدم شد · شروع مجدد...";
        HandleStage2Defeat(msg);
    }

    private void HandleStage2Defeat(string toastMsg)
    {
        if (stageEnding) return;
        stageEnding = true;
        stageRunning = false;
        SeaCombatHUDFeedback.HideDroneWingsGuide();
        SeaCombatHUDFeedback.UpdateDroneHealthHud(false, 0f, 100f, false);

        ClearActiveMissiles();
        if (shahedDrone != null)
        {
            shahedDrone.SetControlEnabled(false);
            shahedDrone.SetEngineSoundPlaying(false);
            shahedDrone.ClearPowerUpsSilent();
            shahedDrone.gameObject.SetActive(false);
        }

        if (gameAudio != null) gameAudio.PlayExplosionSound(shahedDrone != null ? shahedDrone.transform.position : Vector3.zero);
        SeaDynamicAudioController.PlayDefeatSting();
        AddCameraShake(0.60f, 0.45f);
        SeaCombatHUDFeedback.ShowFloatingToast(toastMsg, new Color(0.96f, 0.26f, 0.24f, 1f), 1.55f);

        StartCoroutine(RestartStage2InPlaceRoutine());
    }

    private IEnumerator RestartStage2InPlaceRoutine()
    {
        yield return new WaitForSecondsRealtime(1.65f);

        // Clean instant in-place Stage 2 reset (keeps Shahed Wings CV locked & gameplay music active!)
        ResetStage2RunCounters();
        if (gameMusic != null)
            gameMusic.SwitchToGameMusic();
        if (shahedDrone != null)
        {
            shahedDrone.gameObject.SetActive(true);
            shahedDrone.ResetForStageStart(cruiseAltitudeY, droneZ);
            shahedDrone.SetControlEnabled(true);
        }

        PrepopulateInitialAerialWorld();
        stageEnding = false;
        stageRunning = true;
    }

    // =========================================================================
    // Spawners (Shahed-136, Sky Balloons, American Anti-Air Warships, Pickups)
    // =========================================================================

    private void SpawnShahedPlayer()
    {
        GameObject droneObj;
        if (shahedPrefab != null)
        {
            droneObj = Instantiate(shahedPrefab, new Vector3(0f, cruiseAltitudeY, droneZ), Quaternion.identity, stageRoot);
            droneObj.name = "Shahed136_PlayerInstance";
        }
        else
        {
            droneObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            droneObj.name = "Shahed136_Fallback";
            droneObj.transform.SetParent(stageRoot, false);
            droneObj.transform.position = new Vector3(0f, cruiseAltitudeY, droneZ);
        }

        shahedDrone = droneObj.GetComponent<ShahedDroneController>();
        if (shahedDrone == null) shahedDrone = droneObj.AddComponent<ShahedDroneController>();

        Transform prop = FindChildRecursive(droneObj.transform, "Shahed136_Propeller");
        if (prop == null) prop = FindChildRecursive(droneObj.transform, "prop");
        shahedDrone.Initialize(prop, shahedEngineClip, cruiseAltitudeY, droneZ, aaSmokeMat);
    }

    /// <summary>
    /// Spawns an organic, non-uniform cluster of Red Bomb Balloons (varied depth, altitude, scale & gentle drift)
    /// while guaranteeing a wide, comfortable flight corridor and optionally pairing a Blue Shield or Boost pickup.
    /// </summary>
    private void SpawnOrganicAerialEncounter(float zCenter, bool allowPickupBonus)
    {
        GameDifficulty diff = difficultyManager != null ? difficultyManager.CurrentDifficulty : DifficultyManager.SelectedDifficulty;

        // Rotate across 4 distinct organic formations (never repeating the same shape back-to-back!)
        int pattern = Random.Range(0, 4);
        if (pattern == lastEncounterPattern) pattern = (pattern + 1) % 4;
        lastEncounterPattern = pattern;

        // Guaranteed generous safe corridor for the Shahed-136
        float safeX = Random.Range(-5.2f, 5.2f);
        float safeY = Random.Range(13.2f, 20.6f);

        // Keep total balloon count clean & uncrowded across the sky corridor
        int bombCount;
        if (diff == GameDifficulty.Easy)
            bombCount = Random.value < 0.70f ? 1 : 2;
        else if (diff == GameDifficulty.Hard)
            bombCount = Random.value < 0.70f ? 2 : 3;
        else
            bombCount = Random.value < 0.45f ? 1 : 2;

        List<Vector3> placed = new List<Vector3>();

        if (pattern == 1)
        {
            // Diagonal natural slant staggered widely in depth (-14m..+18m)
            float dirX = Random.value < 0.5f ? -1f : 1f;
            float startX = -dirX * Random.Range(5.5f, 8.2f);
            float startY = Random.Range(12.2f, 16.0f);
            for (int i = 0; i < bombCount; i++)
            {
                float t = bombCount > 1 ? i / (float)(bombCount - 1) : 0.5f;
                float x = Mathf.Clamp(startX + dirX * t * Random.Range(8.5f, 12.5f) + Random.Range(-1.4f, 1.4f), -8.6f, 8.6f);
                float y = Mathf.Clamp(startY + t * Random.Range(3.5f, 6.5f) + Random.Range(-1.2f, 1.2f), 11.6f, 22.6f);
                float z = zCenter + Mathf.Lerp(-12f, 16f, t) + Random.Range(-4.5f, 4.5f);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(safeX, safeY)) < 5.4f) continue;
                placed.Add(new Vector3(x, y, z));
            }
        }
        else if (pattern == 3)
        {
            // High / Low staggered split leaving a sweeping middle altitude lane
            float xHigh = Random.Range(-7.2f, 7.2f);
            placed.Add(new Vector3(xHigh, Random.Range(19.6f, 22.8f), zCenter + Random.Range(-11f, 6f)));
            if (bombCount >= 2)
            {
                float xLow = Mathf.Clamp(-xHigh * 0.7f + Random.Range(-3.0f, 3.0f), -8.2f, 8.2f);
                placed.Add(new Vector3(xLow, Random.Range(11.6f, 14.2f), zCenter + Random.Range(4f, 18f)));
            }
            if (bombCount >= 3)
            {
                float xSide = (Random.value < 0.5f ? -1f : 1f) * Random.Range(6.2f, 8.6f);
                placed.Add(new Vector3(xSide, Random.Range(15.2f, 18.6f), zCenter + Random.Range(-16f, -4f)));
            }
        }
        else
        {
            // Organic 3D scattered drifters (wide depth jitter so balloons never form a flat grid!)
            int attempts = 0;
            while (placed.Count < bombCount && attempts < bombCount * 10)
            {
                attempts++;
                float x = Random.Range(-8.4f, 8.4f);
                float y = Random.Range(11.8f, 22.4f);
                float z = zCenter + Random.Range(-15f, 18f);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(safeX, safeY)) < 5.6f) continue;

                bool tooClose = false;
                for (int k = 0; k < placed.Count; k++)
                {
                    if (Vector3.Distance(new Vector3(x, y, z), placed[k]) < 6.8f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                placed.Add(new Vector3(x, y, z));
            }
        }

        // Spawn ONLY Red Bomb Balloons as obstacles (Blue Balloons are strictly Shield pickups!)
        for (int i = 0; i < placed.Count; i++)
        {
            SpawnRedBombBalloon(placed[i], allowDrift: (pattern == 0 || Random.value < 0.35f));
        }

        // Pattern 2 risk-reward bonus: occasional Blue Shield Balloon cleanly in the safe corridor (no Boost!)
        if (allowPickupBonus && pattern == 2 && Random.value < 0.28f)
        {
            SpawnPickup(AerialStagePickup.Kind.Shield, new Vector3(safeX, safeY, zCenter + Random.Range(-6f, 8f)));
        }
    }

    private void SpawnRedBombBalloon(Vector3 pos, bool allowDrift)
    {
        GameObject prefab = balloonRedPrefab;
        GameObject bObj = prefab != null
            ? Instantiate(prefab, stageRoot)
            : GameObject.CreatePrimitive(PrimitiveType.Sphere);

        bObj.name = "AerialBalloon_Bomb";
        if (prefab == null) bObj.transform.SetParent(stageRoot, false);
        foreach (Collider c in bObj.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        AerialBalloonObstacle obs = bObj.GetComponent<AerialBalloonObstacle>();
        if (obs == null) obs = bObj.AddComponent<AerialBalloonObstacle>();

        float scale = Random.Range(0.95f, 1.25f);
        float driftAmp = allowDrift ? Random.Range(0.9f, 2.1f) : 0f;
        float driftSpd = Random.Range(0.55f, 0.95f);
        obs.Configure(pos, scale, driftAmp, driftSpd);
        activeBalloons.Add(obs);
    }

    private void SpawnFinalOilTanker(float zPos)
    {
        GameObject tankerObj;
        if (finalOilTankerPrefab != null)
        {
            tankerObj = Instantiate(finalOilTankerPrefab, stageRoot);
            tankerObj.name = "Stage2_FinalOilTanker";
        }
        else
        {
            tankerObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tankerObj.name = "Stage2_FinalOilTanker_Fallback";
            tankerObj.transform.SetParent(stageRoot, false);
            tankerObj.transform.localScale = new Vector3(14f, 10f, 64f);
        }

        foreach (Collider c in tankerObj.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        finalOilTankerYaw = Random.value < 0.5f ? 62f : 118f;
        finalOilTankerSwellPhase = Random.Range(0f, Mathf.PI * 2f);
        tankerObj.transform.position = new Vector3(0f, SeaWaveField.SeaLevel - 0.20f, zPos);
        tankerObj.transform.rotation = Quaternion.Euler(0f, finalOilTankerYaw, 0f);
        if (finalOilTankerPrefab != null)
            tankerObj.transform.localScale = new Vector3(1.06f, 1.04f, 1.06f);

        finalOilTanker = tankerObj.transform;
    }

    private AmericanAAWarshipController SpawnAmericanWarship(float zPos, float xOffset, float yawDeg, bool isFlagship)
    {
        GameObject shipObj;
        if (americanWarshipPrefab != null)
        {
            shipObj = Instantiate(americanWarshipPrefab, stageRoot);
            shipObj.name = isFlagship ? "US_AA_Warship_Flagship" : "US_AA_Warship_Escort";
        }
        else
        {
            shipObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shipObj.name = "US_AA_Warship_Fallback";
            shipObj.transform.SetParent(stageRoot, false);
            shipObj.transform.localScale = new Vector3(8f, 6f, 44f);
        }

        // Imposing US Navy Destroyer scale on the Persian Gulf waves below
        if (americanWarshipPrefab != null)
        {
            shipObj.transform.localScale = Vector3.one * (isFlagship ? 1.35f : 1.05f);
        }

        AmericanAAWarshipController ctrl = shipObj.GetComponent<AmericanAAWarshipController>();
        if (ctrl == null) ctrl = shipObj.AddComponent<AmericanAAWarshipController>();

        GameDifficulty diff = difficultyManager != null ? difficultyManager.CurrentDifficulty : DifficultyManager.SelectedDifficulty;
        ctrl.Configure(
            new Vector3(xOffset, SeaWaveField.SeaLevel - 0.15f, zPos),
            yawDeg,
            isFlagship,
            shahedDrone != null ? shahedDrone.transform : null,
            this,
            diff,
            aaFlameMat,
            aaTrailMat,
            aaTracerMat,
            aaSmokeMat
        );

        activeWarships.Add(ctrl);
        return ctrl;
    }

    private void SpawnPickup(AerialStagePickup.Kind kind, Vector3 pos)
    {
        // Speed Boost removed from Stage 2 — only Blue Shield Balloons spawn as aerial power-ups!
        if (kind != AerialStagePickup.Kind.Shield)
            return;

        GameObject prefab = shieldPickupPrefab != null ? shieldPickupPrefab : balloonBluePrefab;
        GameObject pObj = prefab != null
            ? Instantiate(prefab, stageRoot)
            : GameObject.CreatePrimitive(PrimitiveType.Sphere);

        pObj.name = "AerialBalloon_Shield";
        if (prefab == null) pObj.transform.SetParent(stageRoot, false);

        // Disable any non-Stage2 helper scripts/colliders so only AerialStagePickup drives movement & collection
        foreach (MonoBehaviour mb in pObj.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!(mb is AerialStagePickup))
                mb.enabled = false;
        }
        foreach (Collider c in pObj.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        pObj.transform.localScale = Vector3.one * 1.10f;
        AerialStagePickup pk = pObj.GetComponent<AerialStagePickup>();
        if (pk == null) pk = pObj.AddComponent<AerialStagePickup>();
        pk.Configure(AerialStagePickup.Kind.Shield, pos, radiusXZ: 3.65f, halfHeightY: 4.35f);
        activePickups.Add(pk);
    }

    // =========================================================================
    // Camera, Explosions & Stage 1 Handoff Helpers
    // =========================================================================

    private void UpdateChaseCamera(float dt)
    {
        if (mainCamera == null || shahedDrone == null) return;

        Vector3 targetPos;
        Vector3 lookTarget;

        if (stageEnding && finalOilTanker != null && finalTargetDestroyed)
        {
            // Cinematic hero orbit overlooking the burning Oil Tanker!
            Vector3 shipCenter = finalOilTanker.position + Vector3.up * 6.0f;
            float orbitAng = Time.time * 0.24f;
            targetPos = shipCenter + new Vector3(Mathf.Sin(orbitAng) * 38f, 18f, -44f);
            lookTarget = shipCenter;
        }
        else if (shahedDrone.IsTerminalDive && finalOilTanker != null)
        {
            targetPos = shahedDrone.transform.position + new Vector3(0f, 3.2f, -9.5f);
            lookTarget = Vector3.Lerp(shahedDrone.transform.position, finalOilTanker.position + Vector3.up * 4.5f, 0.55f);
        }
        else
        {
            Vector3 dp = shahedDrone.transform.position;
            targetPos = new Vector3(
                dp.x * 0.72f + chaseCameraOffset.x,
                dp.y * 0.85f + cruiseAltitudeY * 0.15f + chaseCameraOffset.y,
                dp.z + chaseCameraOffset.z
            );
            lookTarget = dp + new Vector3(shahedDrone.FlightInput.x * 2.2f, shahedDrone.FlightInput.y * 1.4f, 24f);
        }

        camCurrentPos = Vector3.Lerp(camCurrentPos, targetPos, 1f - Mathf.Exp(-7.5f * dt));

        Vector3 finalPos = camCurrentPos;
        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.unscaledDeltaTime);
            float decay = shakeDuration > 0.001f ? (shakeRemaining / shakeDuration) : 0f;
            float amp = shakeIntensity * decay * decay;
            finalPos.x += (Mathf.PerlinNoise(Time.unscaledTime * 38f, 1.7f) - 0.5f) * 2f * amp;
            finalPos.y += (Mathf.PerlinNoise(6.3f, Time.unscaledTime * 38f) - 0.5f) * 2f * amp;
        }

        mainCamera.transform.position = finalPos;

        Vector3 dir = lookTarget - finalPos;
        if (dir.sqrMagnitude > 0.01f)
        {
            float bankRoll = (!stageEnding && !shahedDrone.IsTerminalDive) ? -shahedDrone.FlightInput.x * 4.2f : 0f;
            Quaternion desiredRot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, bankRoll);
            camCurrentRot = Quaternion.Slerp(camCurrentRot, desiredRot, 1f - Mathf.Exp(-7.0f * dt));
            mainCamera.transform.rotation = camCurrentRot;
        }

        float desiredFov = (shahedDrone.HasActiveBoost || shahedDrone.IsTerminalDive) ? chaseBoostFov : chaseNormalFov;
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, desiredFov, 1f - Mathf.Exp(-6f * dt));
    }

    private void AddCameraShake(float intensity, float duration)
    {
        shakeIntensity = Mathf.Max(shakeIntensity, Mathf.Clamp(intensity, 0f, 1.0f));
        shakeDuration = Mathf.Max(0.08f, duration);
        shakeRemaining = shakeDuration;
    }

    private void ParkStage1SeaObjects()
    {
        if (boatController != null)
        {
            boatController.BeginStandoffStrike();
            boatController.enabled = false;
            boatController.gameObject.SetActive(false);
        }

        if (boatCameraController != null)
            boatCameraController.enabled = false;

        // Hide narrow Stage 1 strait chunks (keeps InfiniteHorizonOceanSkirt + PersianGulfHorizonManager ocean alive!)
        if (chunkManager != null)
        {
            chunkManager.enabled = false;
            foreach (WorldChunk wc in FindObjectsByType<WorldChunk>(FindObjectsSortMode.None))
            {
                if (wc != null) wc.gameObject.SetActive(false);
            }
        }

        // Silence boat engine loop while Shahed engine hum plays
        if (SeaDynamicAudioController.Instance != null)
            SeaDynamicAudioController.Instance.enabled = false;
    }

    private void ClearSpawnedEntities()
    {
        for (int i = 0; i < activeBalloons.Count; i++)
            if (activeBalloons[i] != null) Destroy(activeBalloons[i].gameObject);
        activeBalloons.Clear();

        for (int i = 0; i < activeWarships.Count; i++)
            if (activeWarships[i] != null) Destroy(activeWarships[i].gameObject);
        activeWarships.Clear();

        for (int i = 0; i < activePickups.Count; i++)
            if (activePickups[i] != null) Destroy(activePickups[i].gameObject);
        activePickups.Clear();

        if (finalOilTanker != null)
        {
            Destroy(finalOilTanker.gameObject);
            finalOilTanker = null;
        }

        ClearActiveMissiles();
    }

    private void ClearActiveMissiles()
    {
        for (int i = 0; i < activeMissiles.Count; i++)
            if (activeMissiles[i] != null) activeMissiles[i].Deactivate();
        activeMissiles.Clear();
    }

    private void SpawnMidAirExplosion(Vector3 pos, bool shieldAbsorbed)
    {
        GameObject root = new GameObject("ShahedMidAirBlast");
        root.transform.position = pos;

        // 1. Soft radial glowing fireball / shield burst (never blocky!)
        ParticleSystem ps = root.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 9.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = shieldAbsorbed
            ? new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.96f, 1f, 0.92f), new Color(0.88f, 0.98f, 1f, 0.85f))
            : new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.94f, 0.62f, 0.95f), new Color(1.0f, 0.40f, 0.06f, 0.90f));
        main.maxParticles = 32;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.28f, 1.25f), new Keyframe(1f, 0.20f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            shieldAbsorbed
                ? new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.24f, 0.88f, 1f), 0.5f), new GradientColorKey(new Color(0.08f, 0.35f, 0.65f), 1f) }
                : new[] { new GradientColorKey(new Color(1f, 0.96f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.46f, 0.08f), 0.45f), new GradientColorKey(new Color(0.45f, 0.10f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.70f, 0.5f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = aaFlameMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 2. Soft feathered smoke wisp ring (non-shield hits)
        if (!shieldAbsorbed)
        {
            GameObject smokeGo = new GameObject("MidAirSmoke");
            smokeGo.transform.SetParent(root.transform, false);
            ParticleSystem sps = smokeGo.AddComponent<ParticleSystem>();
            var sm = sps.main;
            sm.loop = false;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 3.8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(2.0f, 3.8f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.26f, 0.24f, 0.24f, 0.65f), new Color(0.16f, 0.16f, 0.18f, 0.55f));
            sm.maxParticles = 16;
            var sem = sps.emission;
            sem.rateOverTime = 0f;
            sem.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 10) });
            var ssol = sps.sizeOverLifetime;
            ssol.enabled = true;
            ssol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.85f)));
            var scol = sps.colorOverLifetime;
            scol.enabled = true;
            Gradient sg = new Gradient();
            sg.SetKeys(
                new[] { new GradientColorKey(new Color(0.35f, 0.26f, 0.20f), 0f), new GradientColorKey(new Color(0.22f, 0.22f, 0.24f), 1f) },
                new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0.38f, 0.55f), new GradientAlphaKey(0f, 1f) });
            scol.color = sg;
            var spr = sps.GetComponent<ParticleSystemRenderer>();
            spr.sharedMaterial = aaSmokeMat;
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Destroy(root, 1.6f);
    }

    private void SpawnWarshipVictoryExplosion(Vector3 pos, Transform shipParent)
    {
        GameObject root = new GameObject("USWarshipVictoryDetonation");
        root.transform.position = pos;
        if (shipParent != null) root.transform.SetParent(shipParent, true);

        // 1. Massive smooth fiery shockwave burst
        GameObject fireGo = new GameObject("Fireball");
        fireGo.transform.SetParent(root.transform, false);
        ParticleSystem fps = fireGo.AddComponent<ParticleSystem>();
        var fm = fps.main;
        fm.loop = false;
        fm.simulationSpace = ParticleSystemSimulationSpace.World;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 19f);
        fm.startSize = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
        fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.96f, 0.68f, 1f), new Color(1f, 0.36f, 0.04f, 0.94f));
        fm.gravityModifier = -0.25f;
        fm.maxParticles = 80;
        var fem = fps.emission;
        fem.rateOverTime = 0f;
        fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 52), new ParticleSystem.Burst(0.35f, 32) });
        var fsh = fps.shape;
        fsh.shapeType = ParticleSystemShapeType.Sphere;
        fsh.radius = 2.0f;
        var fsol = fps.sizeOverLifetime;
        fsol.enabled = true;
        fsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.28f, 1.35f), new Keyframe(1f, 0.25f)));
        var fcol = fps.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.78f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.50f, 0.06f), 0.35f),
                new GradientColorKey(new Color(0.70f, 0.14f, 0.02f), 0.78f),
                new GradientColorKey(new Color(0.20f, 0.08f, 0.04f), 1.0f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.82f, 0.45f), new GradientAlphaKey(0f, 1f) });
        fcol.color = fg;
        var fpr = fps.GetComponent<ParticleSystemRenderer>();
        fpr.sharedMaterial = aaFlameMat;
        fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 2. Towering billowing soft dark smoke column
        GameObject smokeGo = new GameObject("BurningShipSmoke");
        smokeGo.transform.SetParent(root.transform, false);
        ParticleSystem sps = smokeGo.AddComponent<ParticleSystem>();
        var sm = sps.main;
        sm.loop = true;
        sm.simulationSpace = ParticleSystemSimulationSpace.World;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.4f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 7.5f);
        sm.startSize = new ParticleSystem.MinMaxCurve(4.2f, 8.8f);
        sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.24f, 0.20f, 0.18f, 0.78f), new Color(0.12f, 0.12f, 0.14f, 0.70f));
        sm.gravityModifier = -0.42f;
        sm.maxParticles = 96;
        var sem = sps.emission;
        sem.rateOverTime = 26f;
        sem.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 28) });
        var ssh = sps.shape;
        ssh.shapeType = ParticleSystemShapeType.Hemisphere;
        ssh.radius = 2.6f;
        var ssol = sps.sizeOverLifetime;
        ssol.enabled = true;
        ssol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.45f, 1.45f), new Keyframe(1f, 2.35f)));
        var scol = sps.colorOverLifetime;
        scol.enabled = true;
        Gradient sg = new Gradient();
        sg.SetKeys(
            new[] { new GradientColorKey(new Color(0.50f, 0.24f, 0.10f), 0f), new GradientColorKey(new Color(0.18f, 0.17f, 0.18f), 0.30f), new GradientColorKey(new Color(0.26f, 0.26f, 0.28f), 1f) },
            new[] { new GradientAlphaKey(0.80f, 0f), new GradientAlphaKey(0.62f, 0.55f), new GradientAlphaKey(0f, 1f) });
        scol.color = sg;
        var spr = sps.GetComponent<ParticleSystemRenderer>();
        spr.sharedMaterial = aaSmokeMat;
        spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(root, 12f);
    }

    private void CacheSceneReferences()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (seaUI == null) seaUI = FindFirstObjectByType<SeaUIController>();
        if (difficultyManager == null) difficultyManager = FindFirstObjectByType<DifficultyManager>();
        if (gameAudio == null) gameAudio = FindFirstObjectByType<GameAudioController>();
        if (gameMusic == null) gameMusic = FindFirstObjectByType<GameMusicController>();
        if (mainCamera == null) mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (boatController == null) boatController = FindFirstObjectByType<PlaneController>();
        if (boatCameraController == null) boatCameraController = FindFirstObjectByType<PlaneCameraController>();
        if (chunkManager == null) chunkManager = FindFirstObjectByType<ChunkManager>();
    }

    private void EnsureSharedResources()
    {
        if (aaSfxSource == null)
        {
            aaSfxSource = gameObject.AddComponent<AudioSource>();
            aaSfxSource.playOnAwake = false;
            aaSfxSource.spatialBlend = 0f;
            aaSfxSource.volume = 0.80f;
        }

        if (aaFlameMat != null) return;

        Shader partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Particles/Standard Unlit")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default");

        // High-res smooth radial & feathered textures eliminate ALL blocky/pixelated squares on flak, fireballs & trails!
        softGlowTex = CreateRadialGlowTexture(128, sharpness: 2.25f);
        smokePuffTex = CreateSmokePuffTexture(128);
        trailRibbonTex = CreateSoftRibbonTexture(64, 64);

        aaFlameMat = CreateVfxMat(partShader, "Stage2_AAFlame", softGlowTex, Color.white, additive: true);
        aaTrailMat = CreateVfxMat(partShader, "Stage2_AATrail", trailRibbonTex, Color.white, additive: true);
        aaTracerMat = CreateVfxMat(partShader, "Stage2_AATracer", null, new Color(1.0f, 0.82f, 0.30f, 0.96f), additive: true);
        aaSmokeMat = CreateVfxMat(partShader, "Stage2_AASmoke", smokePuffTex, Color.white, additive: false);
    }

    private static Material CreateVfxMat(Shader shader, string name, Texture2D tex, Color col, bool additive)
    {
        Material m = new Material(shader) { name = name };
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2f : 0f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = additive ? 3120 : 3020;
        return m;
    }

    private static Texture2D CreateRadialGlowTexture(int size, float sharpness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - d, sharpness);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSmokePuffTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float n1 = Mathf.PerlinNoise(x * 0.08f + 3.1f, y * 0.08f + 7.4f);
                float n2 = Mathf.PerlinNoise(x * 0.16f + 11.2f, y * 0.16f + 2.8f) * 0.5f;
                float n = (n1 + n2) / 1.5f;
                float radialMask = Mathf.Clamp01(1f - d);
                float edge = Mathf.Clamp01(radialMask * (0.72f + n * 0.55f) * 1.18f);
                float a = edge * edge * (3f - 2f * edge) * Mathf.Clamp01((1f - d) * 3.2f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSoftRibbonTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color[] px = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            float distFromCenter = Mathf.Abs(v - 0.5f) * 2f;
            float crossFade = Mathf.Pow(Mathf.Clamp01(1f - distFromCenter), 1.75f);
            for (int x = 0; x < width; x++)
            {
                px[y * width + x] = new Color(1f, 1f, 1f, crossFade);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Transform FindChildRecursive(Transform root, string nameContains)
    {
        if (root == null) return null;
        if (root.name.IndexOf(nameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), nameContains);
            if (found != null) return found;
        }
        return null;
    }
}
