using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cinematic Non-Collision Standoff Rocket-Salvo Victory System:
/// When the player vessel closes into safe firing range (~54m) of the broadside Oil Tanker,
/// the boat smoothly brakes to a safe standoff (~24–30m away, NEVER colliding with the tanker!)
/// and fires a rapid staggered 4-rocket salvo of realistic 3D missiles with multi-layered fiery
/// thruster exhaust (dual glowing plasma flame cones + nozzle glow halo + glowing sparks +
/// contrail ribbon + rocket exhaust smoke) arcing across the sky into 4 distinct strike points
/// along the Oil Tanker hull, culminating in staggered fireballs, smoke plumes, and clean Victory!
/// </summary>
public class SeaRocketStrikeController : MonoBehaviour
{
    private const string RocketResourcePath = "PlayerRocket_Strike";
    private const int SalvoCount = 5;
    private const float SalvoInterval = 0.22f;
    private const float DesiredFinalStandoffDist = 52f;
    private const float MinCoastDuration = 1.95f;
    private const float MaxCoastDuration = 2.85f;

    private static SeaRocketStrikeController instance;

    private bool strikeActive;
    private Material flameCoreMat;
    private Material flameOuterMat;
    private Material fireParticleMat;
    private Material smokeParticleMat;
    private Material trailMat;
    private Texture2D softGlowTex;
    private Texture2D smokePuffTex;
    private Mesh flameConeMesh;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    public static bool IsStrikeActive => instance != null && instance.strikeActive;

    public static SeaRocketStrikeController EnsureInstance()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("SeaRocketStrikeController");
        instance = go.AddComponent<SeaRocketStrikeController>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        EnsureSharedVfxAssets();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (Time.timeScale > 0.01f && Time.timeScale < 0.99f)
            Time.timeScale = 1f;

        if (flameCoreMat != null) Destroy(flameCoreMat);
        if (flameOuterMat != null) Destroy(flameOuterMat);
        if (fireParticleMat != null) Destroy(fireParticleMat);
        if (smokeParticleMat != null) Destroy(smokeParticleMat);
        if (trailMat != null) Destroy(trailMat);
        if (softGlowTex != null) Destroy(softGlowTex);
        if (smokePuffTex != null) Destroy(smokePuffTex);
        if (flameConeMesh != null) Destroy(flameConeMesh);
    }

    /// <summary>
    /// Initiates the clean non-collision standoff rocket salvo against the Oil Tanker target.
    /// Safe to call multiple times; subsequent calls are ignored while a strike is underway.
    /// </summary>
    public bool TriggerVictorySalvo(Transform playerTransform, Transform tankerTarget)
    {
        if (strikeActive || playerTransform == null || tankerTarget == null)
            return false;

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null && (gm.State != GameState.Playing || gm.IsEndingSequence))
            return false;

        strikeActive = true;
        EnsureSharedVfxAssets();

        if (gm != null)
            gm.BeginEndingSequence();

        // Cancel any legacy autopilot component so the boat & tanker NEVER drift into each other!
        FinalSequenceController legacySeq = FindFirstObjectByType<FinalSequenceController>();
        if (legacySeq != null)
            legacySeq.StopAutoPilot();

        // Boat KEEPS MOVING FORWARD dynamically while firing the 120m salvo, then smoothly brakes to a safe standoff!
        WorldMovementManager worldMove = FindFirstObjectByType<WorldMovementManager>();
        PlaneController pc = playerTransform.GetComponentInParent<PlaneController>();
        if (pc == null) pc = FindFirstObjectByType<PlaneController>();

        PlaneInteraction pi = playerTransform.GetComponentInParent<PlaneInteraction>();
        if (pi == null) pi = FindFirstObjectByType<PlaneInteraction>();
        if (pi != null)
            pi.MarkEndingSequenceActive();

        SeaCombatHUDFeedback.ShowFloatingToast("قفل کامل ۱۲۰ متری — شلیک رگبار راکت در حرکت!", new Color(1.0f, 0.80f, 0.18f, 1f));

        StartCoroutine(RunRocketSalvoRoutine(playerTransform, tankerTarget, gm, worldMove, pc));
        return true;
    }

    private IEnumerator RunRocketSalvoRoutine(
        Transform playerTransform,
        Transform tankerTarget,
        GameManager gm,
        WorldMovementManager worldMove,
        PlaneController pc)
    {
        PlaneCameraController camCtrl = FindFirstObjectByType<PlaneCameraController>();
        GameAudioController gameAudio = FindFirstObjectByType<GameAudioController>();
        SeaVesselProfile profile = VesselSelectionManager.GetActiveProfile();

        GameObject rocketPrefab = Resources.Load<GameObject>(RocketResourcePath);

        // Start gentle hydrodynamic cosine coast-down immediately from 120m:
        // Zero jerk at launch (boat stays swiftly moving through the entire 5-rocket salvo!),
        // then smoothly decelerates to 0.0 m/s right around ~52m in front of the burning Oil Tanker!
        if (worldMove != null && playerTransform != null && tankerTarget != null)
        {
            float distNow = Mathf.Max(36f, tankerTarget.position.z - playerTransform.position.z);
            float runway = Mathf.Max(24f, distNow - DesiredFinalStandoffDist);
            float curSpeed = Mathf.Max(10f, worldMove.WorldSpeed);
            // Cosine coast-down integral = 0.5 * v0 * T -> T = 2 * runway / v0
            float smoothCoastDur = Mathf.Clamp((2f * runway) / curSpeed, MinCoastDuration, MaxCoastDuration);
            worldMove.SmoothBrakeForVictoryStrike(smoothCoastDur);
        }
        if (pc != null)
            pc.BeginStandoffStrike();

        // 5 distinct broadside hit offsets spanning the entire 68m Oil Tanker hull (bow -> midship -> bridge!)
        Vector3[] tankerLocalHits =
        {
            new Vector3(-3.8f, 3.6f, -20.0f),
            new Vector3(-4.2f, 4.2f,  -9.5f),
            new Vector3(-4.0f, 4.6f,   1.0f),
            new Vector3(-3.6f, 5.2f,  11.0f),
            new Vector3(-2.6f, 6.8f,  20.5f), // Decisive final strike on aft bridge superstructure!
        };

        int impactsCompleted = 0;

        for (int i = 0; i < SalvoCount; i++)
        {
            if (playerTransform == null || tankerTarget == null)
                break;

            float sideSign = (i % 2 == 0) ? -1f : 1f;
            float halfBeam = Mathf.Max(0.45f, profile.hullHalfBeam * 0.72f);
            float deckY = profile.isHeavyHull ? 1.18f : 0.78f;
            float launchZ = (i % 2 == 0) ? 0.65f : 0.15f;

            Vector3 spawnPos = playerTransform.TransformPoint(new Vector3(sideSign * halfBeam, deckY, launchZ));
            Vector3 localHit = tankerLocalHits[i % tankerLocalHits.Length];

            // Muzzle ignition blast on moving boat deck + launch audio + subtle launch recoil kick
            SpawnLaunchFlash(spawnPos, playerTransform.forward);
            SeaDynamicAudioController.PlayRocketLaunch(i);
            if (camCtrl != null)
                camCtrl.AddImpulseShake(0.10f, 0.14f);

            // Dramatic high-arc long-range 120m ballistic flight with vivid fire trails fanning across the sky!
            float distNow = Mathf.Max(30f, tankerTarget.position.z - playerTransform.position.z);
            float arcHeight = Mathf.Lerp(5.2f, 10.2f, Mathf.Clamp01(distNow / 125f)) + (i % 2) * 1.4f;
            float sideCurve = sideSign * (3.2f + (i % 3) * 1.15f);
            float flightDuration = Mathf.Clamp(distNow / 108f, 0.72f, 1.18f) + i * 0.04f;
            int rocketIdx = i;

            StartCoroutine(FlySingleRocket(
                rocketPrefab,
                spawnPos,
                tankerTarget,
                localHit,
                arcHeight,
                sideCurve,
                flightDuration,
                rocketIdx,
                camCtrl,
                gameAudio,
                onImpact: () => impactsCompleted++
            ));

            if (i < SalvoCount - 1)
                yield return new WaitForSeconds(SalvoInterval);
        }

        // Wait until all 5 rockets have slammed into the Oil Tanker
        float waitTimer = 0f;
        while (impactsCompleted < SalvoCount && waitTimer < 4.0f)
        {
            waitTimer += Time.deltaTime;
            yield return null;
        }

        float finalExplosionTime = Time.realtimeSinceStartup;

        // Play heroic victory fanfare & toast right on final explosion while boat finishes its gentle glide to rest
        SeaDynamicAudioController.PlayVictorySting();
        SeaCombatHUDFeedback.ShowFloatingToast("نفت‌کش هدف منهدم شد — پیروزی!", new Color(0.28f, 0.96f, 0.56f, 1f), 3.75f);

        // Let the smooth cosine glide finish naturally to 0 speed (no abrupt hard snap!)
        float settleTimer = 0f;
        while (worldMove != null && worldMove.WorldSpeed > 0.25f && settleTimer < 2.2f)
        {
            settleTimer += Time.deltaTime;
            yield return null;
        }

        if (worldMove != null)
            worldMove.HardStopForVictory();

        // Hold for an exact 4.0 seconds from the final Oil Tanker explosion before restarting the next round
        float elapsedSinceExplosion = Time.realtimeSinceStartup - finalExplosionTime;
        float remainingWatch = 4.0f - elapsedSinceExplosion;
        if (remainingWatch > 0f)
            yield return new WaitForSecondsRealtime(remainingWatch);

        if (gm != null)
            gm.Victory();
    }

    private IEnumerator FlySingleRocket(
        GameObject rocketPrefab,
        Vector3 startPos,
        Transform tankerTarget,
        Vector3 tankerLocalHit,
        float arcHeight,
        float sideCurve,
        float duration,
        int rocketIndex,
        PlaneCameraController camCtrl,
        GameAudioController gameAudio,
        System.Action onImpact)
    {
        GameObject rocketObj = SpawnRocketWithFieryExhaust(rocketPrefab, startPos);
        if (rocketObj == null)
        {
            onImpact?.Invoke();
            yield break;
        }
        spawnedObjects.Add(rocketObj);

        Transform flameCoreTf = rocketObj.transform.Find("ExhaustRig/FlameCore");
        Transform flameOuterTf = rocketObj.transform.Find("ExhaustRig/FlameOuter");
        Transform nozzleHaloTf = rocketObj.transform.Find("ExhaustRig/NozzleHalo");

        float elapsed = 0f;
        Vector3 prevPos = startPos;

        while (elapsed < duration && tankerTarget != null)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
            // Smooth rocket motor acceleration curve (fast punch off the rail -> screaming terminal dive!)
            float t = u * u * (1.35f - 0.35f * u);
            t = Mathf.Clamp01(t);

            Vector3 endPos = tankerTarget.TransformPoint(tankerLocalHit);
            Vector3 midCtrl = Vector3.Lerp(startPos, endPos, 0.46f)
                            + Vector3.up * arcHeight
                            + Vector3.right * sideCurve;

            Vector3 pos = EvaluateQuadraticBezier(startPos, midCtrl, endPos, t);
            Vector3 nextPos = EvaluateQuadraticBezier(startPos, midCtrl, endPos, Mathf.Min(1f, t + 0.03f));
            Vector3 tangent = (nextPos - pos);
            if (tangent.sqrMagnitude < 0.0001f)
                tangent = pos - prevPos;
            if (tangent.sqrMagnitude < 0.0001f)
                tangent = Vector3.forward;

            rocketObj.transform.position = pos;
            rocketObj.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            prevPos = pos;

            // High-frequency fiery rocket plume flicker (38–52 Hz!)
            float flicker = 0.86f + 0.28f * Mathf.Sin((Time.time * 44f) + rocketIndex * 2.1f)
                          + 0.12f * Mathf.Sin((Time.time * 79f) + rocketIndex * 4.7f);
            if (flameCoreTf != null)
                flameCoreTf.localScale = new Vector3(1.0f, 1.0f, flicker);
            if (flameOuterTf != null)
                flameOuterTf.localScale = new Vector3(0.95f + 0.14f * flicker, 0.95f + 0.14f * flicker, 0.92f + 0.32f * flicker);
            if (nozzleHaloTf != null)
            {
                float hS = 0.56f + 0.18f * flicker;
                nozzleHaloTf.localScale = new Vector3(hS, hS, hS);
            }

            yield return null;
        }

        Vector3 impactPos = tankerTarget != null
            ? tankerTarget.TransformPoint(tankerLocalHit)
            : rocketObj.transform.position;

        // Hide missile body & flame cones immediately, let exhaust contrail/smoke linger & fade cleanly
        foreach (MeshRenderer mr in rocketObj.GetComponentsInChildren<MeshRenderer>(true))
            mr.enabled = false;
        foreach (ParticleSystem ps in rocketObj.GetComponentsInChildren<ParticleSystem>(true))
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        foreach (TrailRenderer tr in rocketObj.GetComponentsInChildren<TrailRenderer>(true))
            tr.emitting = false;

        // Multi-layered fiery maritime hull explosion + lingering oil-tanker blaze!
        bool isFinalHit = (rocketIndex == SalvoCount - 1);
        SpawnTankerImpactExplosion(impactPos, tankerTarget, isFinalHit);

        if (gameAudio != null)
            gameAudio.PlayExplosionSound(impactPos);
        SeaDynamicAudioController.PlayHullHeavyImpact(isUsv: true);

        if (camCtrl != null)
        {
            float shake = isFinalHit ? 0.58f : (0.22f + rocketIndex * 0.08f);
            float shakeDur = isFinalHit ? 0.55f : 0.24f;
            camCtrl.AddImpulseShake(shake, shakeDur);
        }

        onImpact?.Invoke();

        // Clean up rocket shell after its smoke trail finishes fading
        Destroy(rocketObj, 2.2f);
    }

    private static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float inv = 1f - t;
        return inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
    }

    private GameObject SpawnRocketWithFieryExhaust(GameObject rocketPrefab, Vector3 spawnPos)
    {
        GameObject root;
        if (rocketPrefab != null)
        {
            root = Instantiate(rocketPrefab, spawnPos, Quaternion.identity);
            root.name = "PlayerStrikeRocket";
        }
        else
        {
            // Safe fallback capsule if prefab isn't built yet
            root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            root.name = "PlayerStrikeRocket_Fallback";
            root.transform.position = spawnPos;
            root.transform.localScale = new Vector3(0.24f, 1.3f, 0.24f);
            Collider c = root.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        // Remove any stray colliders on the projectile so it never triggers obstacle hits
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        // Attach fiery exhaust rig right at the verified rear thruster nozzle (Z = -1.33m)
        GameObject rig = new GameObject("ExhaustRig");
        rig.transform.SetParent(root.transform, false);
        rig.transform.localPosition = new Vector3(0f, 0f, -1.30f);

        // 1. Inner White-Gold Plasma Flame Cone
        GameObject core = new GameObject("FlameCore");
        core.transform.SetParent(rig.transform, false);
        core.AddComponent<MeshFilter>().sharedMesh = flameConeMesh;
        MeshRenderer coreMr = core.AddComponent<MeshRenderer>();
        coreMr.sharedMaterial = flameCoreMat;
        coreMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        coreMr.receiveShadows = false;

        // 2. Outer Blazing Orange-Red Afterburner Cone
        GameObject outer = new GameObject("FlameOuter");
        outer.transform.SetParent(rig.transform, false);
        outer.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        outer.transform.localScale = new Vector3(1.55f, 1.55f, 1.75f);
        outer.AddComponent<MeshFilter>().sharedMesh = flameConeMesh;
        MeshRenderer outerMr = outer.AddComponent<MeshRenderer>();
        outerMr.sharedMaterial = flameOuterMat;
        outerMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outerMr.receiveShadows = false;

        // 3. Incandescent Nozzle Glow Halo (always bright from behind!)
        GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        halo.name = "NozzleHalo";
        Collider hc = halo.GetComponent<Collider>();
        if (hc != null) Destroy(hc);
        halo.transform.SetParent(rig.transform, false);
        halo.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        halo.transform.localScale = Vector3.one * 0.62f;
        MeshRenderer haloMr = halo.GetComponent<MeshRenderer>();
        haloMr.sharedMaterial = flameCoreMat;
        haloMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        haloMr.receiveShadows = false;

        // 4. Glowing Fiery Contrail Ribbon (TrailRenderer — bold & bright across 120m range!)
        TrailRenderer tr = rig.AddComponent<TrailRenderer>();
        tr.time = 0.85f;
        tr.minVertexDistance = 0.18f;
        tr.startWidth = 0.72f;
        tr.endWidth = 0.05f;
        tr.material = trailMat;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        Gradient tg = new Gradient();
        tg.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.94f, 0.65f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.48f, 0.08f), 0.25f),
                new GradientColorKey(new Color(0.92f, 0.28f, 0.06f), 0.60f),
                new GradientColorKey(new Color(0.55f, 0.52f, 0.50f), 1.0f),
            },
            new[]
            {
                new GradientAlphaKey(0.96f, 0.0f),
                new GradientAlphaKey(0.75f, 0.35f),
                new GradientAlphaKey(0.28f, 0.78f),
                new GradientAlphaKey(0.0f, 1.0f),
            }
        );
        tr.colorGradient = tg;

        // 5. Fiery Afterburner Sparks & Flame Particles
        CreateRocketFireParticles(rig.transform);

        // 6. Billowing Rocket Exhaust Smoke Plume
        CreateRocketSmokeParticles(rig.transform);

        return root;
    }

    private void CreateRocketFireParticles(Transform parent)
    {
        GameObject go = new GameObject("RocketFireParticles");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.88f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.95f, 0.58f, 0.95f),
            new Color(1.0f, 0.42f, 0.06f, 0.92f));
        main.maxParticles = 80;

        var em = ps.emission;
        em.rateOverTime = 95f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 11f;
        shape.radius = 0.12f;
        shape.rotation = new Vector3(0f, 180f, 0f); // Shoot backward along -Z

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.85f), new Keyframe(0.3f, 1.15f), new Keyframe(1f, 0.10f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.36f, 0.04f), 0.55f), new GradientColorKey(new Color(0.65f, 0.10f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.5f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = fireParticleMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private void CreateRocketSmokeParticles(Transform parent)
    {
        GameObject go = new GameObject("RocketSmokeTrail");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.35f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.60f, 1.05f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.92f, 0.88f, 0.82f, 0.56f),
            new Color(0.76f, 0.74f, 0.72f, 0.44f));
        main.gravityModifier = -0.06f; // Slight buoyant thermal rise
        main.maxParticles = 110;

        var em = ps.emission;
        em.rateOverTime = 62f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.18f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1.35f), new Keyframe(1f, 2.65f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(0.98f, 0.86f, 0.72f), 0f), new GradientColorKey(new Color(0.80f, 0.82f, 0.84f), 0.35f), new GradientColorKey(new Color(0.68f, 0.72f, 0.76f), 1f) },
            new[] { new GradientAlphaKey(0.62f, 0f), new GradientAlphaKey(0.42f, 0.50f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = smokeParticleMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private void SpawnLaunchFlash(Vector3 pos, Vector3 forward)
    {
        GameObject fx = new GameObject("RocketLaunchFlash");
        fx.transform.position = pos;
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.88f, 0.42f, 0.92f),
            new Color(1.0f, 0.45f, 0.08f, 0.85f));
        main.maxParticles = 24;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = fireParticleMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(fx, 1.2f);
    }

    private void SpawnTankerImpactExplosion(Vector3 pos, Transform tankerParent, bool isFinalHit)
    {
        GameObject root = new GameObject(isFinalHit ? "TankerFinalExplosion" : "TankerRocketExplosion");
        root.transform.position = pos;
        if (tankerParent != null)
            root.transform.SetParent(tankerParent, true);

        float scale = isFinalHit ? 1.55f : 1.05f;

        // 1. Expanding Bright Fireball Core Burst
        GameObject fireGo = new GameObject("Fireball");
        fireGo.transform.SetParent(root.transform, false);
        ParticleSystem firePs = fireGo.AddComponent<ParticleSystem>();
        var fm = firePs.main;
        fm.loop = false;
        fm.simulationSpace = ParticleSystemSimulationSpace.World;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f * scale, 11.5f * scale);
        fm.startSize = new ParticleSystem.MinMaxCurve(2.6f * scale, 5.4f * scale);
        fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.95f, 0.62f, 0.98f),
            new Color(1.0f, 0.38f, 0.05f, 0.95f));
        fm.gravityModifier = -0.18f;
        fm.maxParticles = 64;

        var fem = firePs.emission;
        fem.rateOverTime = 0f;
        fem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isFinalHit ? 42 : 26)) });

        var fsh = firePs.shape;
        fsh.shapeType = ParticleSystemShapeType.Sphere;
        fsh.radius = 1.2f * scale;

        var fsol = firePs.sizeOverLifetime;
        fsol.enabled = true;
        fsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.28f, 1.35f), new Keyframe(1f, 0.25f)));

        var fcol = firePs.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.78f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.52f, 0.06f), 0.35f),
                new GradientColorKey(new Color(0.75f, 0.12f, 0.02f), 0.78f),
                new GradientColorKey(new Color(0.22f, 0.08f, 0.04f), 1.0f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.88f, 0.45f), new GradientAlphaKey(0f, 1f) }
        );
        fcol.color = fg;

        var fpr = firePs.GetComponent<ParticleSystemRenderer>();
        fpr.sharedMaterial = fireParticleMat;
        fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 2. Lingering Oil-Tanker Blaze + Towering Dark Smoke Plume!
        GameObject smokeGo = new GameObject("OilFireSmoke");
        smokeGo.transform.SetParent(root.transform, false);
        ParticleSystem smokePs = smokeGo.AddComponent<ParticleSystem>();
        var sm = smokePs.main;
        sm.loop = true;
        sm.simulationSpace = ParticleSystemSimulationSpace.World;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * scale, 5.2f * scale);
        sm.startSize = new ParticleSystem.MinMaxCurve(2.4f * scale, 4.6f * scale);
        sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        sm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.24f, 0.20f, 0.18f, 0.82f),
            new Color(0.12f, 0.11f, 0.12f, 0.76f));
        sm.gravityModifier = -0.35f; // Rising thermal smoke column
        sm.maxParticles = 96;

        var sem = smokePs.emission;
        sem.rateOverTime = isFinalHit ? 26f : 16f;
        sem.SetBursts(new[] { new ParticleSystem.Burst(0.05f, (short)(isFinalHit ? 28 : 16)) });

        var ssh = smokePs.shape;
        ssh.shapeType = ParticleSystemShapeType.Hemisphere;
        ssh.radius = 1.6f * scale;

        var ssol = smokePs.sizeOverLifetime;
        ssol.enabled = true;
        ssol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.45f, 1.45f), new Keyframe(1f, 2.40f)));

        var scol = smokePs.colorOverLifetime;
        scol.enabled = true;
        Gradient sg = new Gradient();
        sg.SetKeys(
            new[] { new GradientColorKey(new Color(0.55f, 0.26f, 0.12f), 0f), new GradientColorKey(new Color(0.18f, 0.16f, 0.16f), 0.30f), new GradientColorKey(new Color(0.26f, 0.26f, 0.28f), 1f) },
            new[] { new GradientAlphaKey(0.84f, 0f), new GradientAlphaKey(0.68f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        scol.color = sg;

        var spr = smokePs.GetComponent<ParticleSystemRenderer>();
        spr.sharedMaterial = smokeParticleMat;
        spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 3. Flying Burning Shrapnel / Sparks
        GameObject sparksGo = new GameObject("ExplosionSparks");
        sparksGo.transform.SetParent(root.transform, false);
        ParticleSystem spPs = sparksGo.AddComponent<ParticleSystem>();
        var spm = spPs.main;
        spm.loop = false;
        spm.simulationSpace = ParticleSystemSimulationSpace.World;
        spm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.20f);
        spm.startSpeed = new ParticleSystem.MinMaxCurve(10f * scale, 22f * scale);
        spm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
        spm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.45f, 1f), new Color(1f, 0.45f, 0.08f, 1f));
        spm.gravityModifier = 1.45f;
        spm.maxParticles = 48;

        var spem = spPs.emission;
        spem.rateOverTime = 0f;
        spem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isFinalHit ? 36 : 22)) });

        var spsh = spPs.shape;
        spsh.shapeType = ParticleSystemShapeType.Hemisphere;
        spsh.radius = 0.8f;

        var sppr = spPs.GetComponent<ParticleSystemRenderer>();
        sppr.sharedMaterial = fireParticleMat;
        sppr.renderMode = ParticleSystemRenderMode.Stretch;
        sppr.lengthScale = 2.8f;
        sppr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(root, 12f);
    }

    private void EnsureSharedVfxAssets()
    {
        if (flameCoreMat != null) return;

        Shader partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (partShader == null) partShader = Shader.Find("Particles/Standard Unlit");
        if (partShader == null) partShader = Shader.Find("Sprites/Default");

        softGlowTex = CreateRadialGlowTexture(64, sharpness: 2.1f);
        smokePuffTex = CreateSmokePuffTexture(64);
        flameConeMesh = CreateFlameConeMesh(radius: 0.14f, length: 1.55f, radialSegs: 12);

        flameCoreMat = CreateUnlitMat(partShader, "PG_RocketFlameCore", null, new Color(1.0f, 0.96f, 0.72f, 0.96f), additive: true);
        flameOuterMat = CreateUnlitMat(partShader, "PG_RocketFlameOuter", null, new Color(1.0f, 0.38f, 0.05f, 0.72f), additive: true);
        fireParticleMat = CreateUnlitMat(partShader, "PG_RocketFirePart", softGlowTex, Color.white, additive: true);
        smokeParticleMat = CreateUnlitMat(partShader, "PG_RocketSmokePart", smokePuffTex, Color.white, additive: false);
        trailMat = CreateUnlitMat(partShader, "PG_RocketTrail", softGlowTex, Color.white, additive: true);
    }

    private static Material CreateUnlitMat(Shader shader, string name, Texture2D tex, Color col, bool additive)
    {
        Material mat = new Material(shader) { name = name };
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided flame cones
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = additive ? 3120 : 3020;
        return mat;
    }

    /// <summary>Creates a sleek teardrop-tapered exhaust jet cone pointing backward along -Z.</summary>
    private static Mesh CreateFlameConeMesh(float radius, float length, int radialSegs)
    {
        Mesh m = new Mesh { name = "RocketFlameCone" };
        int rings = 5;
        float[] tRings = { 0.00f, 0.16f, 0.42f, 0.72f, 1.00f };
        float[] rRings = { 0.72f, 1.05f, 0.82f, 0.42f, 0.02f };

        Vector3[] verts = new Vector3[rings * radialSegs];
        Color[] cols = new Color[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int r = 0; r < rings; r++)
        {
            float z = -tRings[r] * length;
            float rad = radius * rRings[r];
            float alpha = 1f - tRings[r] * tRings[r];
            for (int s = 0; s < radialSegs; s++)
            {
                float ang = (s / (float)radialSegs) * Mathf.PI * 2f;
                int idx = r * radialSegs + s;
                verts[idx] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, z);
                cols[idx] = new Color(1f, 1f, 1f, alpha);
                uvs[idx] = new Vector2(s / (float)radialSegs, tRings[r]);
            }
        }

        int[] tris = new int[(rings - 1) * radialSegs * 6];
        int ti = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < radialSegs; s++)
            {
                int sn = (s + 1) % radialSegs;
                int i0 = r * radialSegs + s;
                int i1 = r * radialSegs + sn;
                int i2 = (r + 1) * radialSegs + sn;
                int i3 = (r + 1) * radialSegs + s;
                tris[ti++] = i0; tris[ti++] = i1; tris[ti++] = i2;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i3;
            }
        }

        m.vertices = verts;
        m.colors = cols;
        m.uv = uvs;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Texture2D CreateRadialGlowTexture(int size, float sharpness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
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
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float n = Mathf.PerlinNoise(x * 0.14f + 4.2f, y * 0.14f + 8.7f);
                float edge = Mathf.Clamp01(1f - d + (n - 0.45f) * 0.35f);
                float a = edge * edge * (3f - 2f * edge);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
