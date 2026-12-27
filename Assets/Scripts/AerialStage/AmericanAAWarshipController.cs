using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// American Anti-Air Warship (Hunyuan 3D US Navy Arleigh Burke-class Aegis Destroyer) controller
/// for Stage 2 (Shahed-136 Aerial Combat).
/// Cruises on the Persian Gulf sea surface (y = SeaWaveField.SeaLevel) with realistic heavy-hull
/// wave pitching/rolling and actively fires TWO anti-air threats upward at the flying Shahed-136:
///   1. Guided Mk 41 VLS Surface-to-Air Missiles (SM-2 style pop-up interceptors)
///   2. Phalanx CIWS / Naval Anti-Air Flak Tracer Bursts exploding in the Shahed's airspace
/// </summary>
public class AmericanAAWarshipController : MonoBehaviour
{
    [Header("Weapon Mounts (Local Space Relative to Scaled Ship)")]
    [SerializeField] private Vector3 forwardVlsLocalPos = new Vector3(0f, 3.6f, 11.5f);
    [SerializeField] private Vector3 aftVlsLocalPos = new Vector3(0f, 3.8f, -9.5f);
    [SerializeField] private Vector3 ciwsMountLocalPos = new Vector3(0f, 6.4f, 4.8f);
    [SerializeField] private Vector3 bridgeImpactLocalPos = new Vector3(0f, 5.5f, 2.5f);

    public bool IsFlagship { get; private set; }
    public bool IsDestroyed { get; private set; }
    public Vector3 BridgeImpactLocalOffset => bridgeImpactLocalPos;

    private Transform shahedTarget;
    private ShahedStageManager stageManager;
    private float missileInterval = 5.2f;
    private float flakInterval = 3.1f;
    private float missileSpeed = 32f;
    private float missileTurnRate = 56f;
    private float missileLead = 0.14f;
    private float missileLockDistance = 36f;
    private float flakLeadFactor = 0.25f;
    private float flakSpreadX = 1.95f;
    private float flakSpreadY = 1.35f;
    private int flakBurstRounds = 2;

    private Vector3 lastTargetPos;
    private Vector3 trackedTargetVel;
    private bool hasTrackedTargetPos;

    private float nextMissileTime;
    private float nextFlakTime;
    private int vlsLaunchToggle;
    private float swellPhase;
    private float baseYawDeg;

    private Material sharedFlameMat;
    private Material sharedTrailMat;
    private Material sharedTracerMat;
    private Material sharedSmokeMat;

    private readonly List<GameObject> activeEffects = new List<GameObject>();

    public void Configure(
        Vector3 worldPos,
        float yawDeg,
        bool isFlagship,
        Transform target,
        ShahedStageManager manager,
        GameDifficulty difficulty,
        Material flameMat,
        Material trailMat,
        Material tracerMat,
        Material smokeMat)
    {
        IsFlagship = isFlagship;
        IsDestroyed = false;
        shahedTarget = target;
        stageManager = manager;
        baseYawDeg = yawDeg;
        swellPhase = Random.Range(0f, Mathf.PI * 2f);
        hasTrackedTargetPos = target != null;
        lastTargetPos = target != null ? target.position : Vector3.zero;
        trackedTargetVel = Vector3.zero;

        sharedFlameMat = flameMat;
        sharedTrailMat = trailMat;
        sharedTracerMat = tracerMat;
        sharedSmokeMat = smokeMat;

        worldPos.y = SeaWaveField.SeaLevel - 0.15f;
        transform.position = worldPos;
        transform.rotation = Quaternion.Euler(0f, baseYawDeg, 0f);

        // Accurate yet genuinely FAIR & DODGEABLE anti-air fire control scaled cleanly by DifficultyManager!
        // Missiles aim accurately out of VLS, then commit straight 30..42m ahead (~0.85..1.5s full wing-bank dodge window!).
        switch (difficulty)
        {
            case GameDifficulty.Easy:
                missileInterval = isFlagship ? 5.6f : 6.4f;
                flakInterval = isFlagship ? 3.2f : 3.9f;
                missileSpeed = 28f;
                missileTurnRate = 42f;
                missileLead = 0.08f;
                missileLockDistance = 42f;
                flakLeadFactor = 0.14f;
                flakSpreadX = 2.65f;
                flakSpreadY = 1.85f;
                flakBurstRounds = 2;
                break;

            case GameDifficulty.Hard:
                missileInterval = isFlagship ? 3.4f : 4.0f;
                flakInterval = isFlagship ? 2.0f : 2.4f;
                missileSpeed = 37f;
                missileTurnRate = 76f;
                missileLead = 0.22f;
                missileLockDistance = 30f;
                flakLeadFactor = 0.42f;
                flakSpreadX = 1.25f;
                flakSpreadY = 0.85f;
                flakBurstRounds = 3;
                break;

            case GameDifficulty.Normal:
            default:
                missileInterval = isFlagship ? 4.5f : 5.2f;
                flakInterval = isFlagship ? 2.6f : 3.1f;
                missileSpeed = 32f;
                missileTurnRate = 56f;
                missileLead = 0.14f;
                missileLockDistance = 36f;
                flakLeadFactor = 0.25f;
                flakSpreadX = 1.95f;
                flakSpreadY = 1.35f;
                flakBurstRounds = 2;
                break;
        }

        nextMissileTime = Time.time + Random.Range(1.4f, 2.2f);
        nextFlakTime = Time.time + Random.Range(1.0f, 1.8f);
        gameObject.SetActive(true);
    }

    public void StepScroll(float worldSpeed, float dt)
    {
        Vector3 p = transform.position;
        p.z -= worldSpeed * dt;

        // Heavy naval warship buoyancy on Persian Gulf ocean swell
        float waveY = SeaWaveField.SampleHeight(p.x, p.z);
        p.y = Mathf.Lerp(SeaWaveField.SeaLevel - 0.18f, waveY - 0.18f, 0.45f);
        transform.position = p;

        float pitch = Mathf.Sin(Time.time * 0.85f + swellPhase) * 1.15f;
        float roll = Mathf.Cos(Time.time * 0.62f + swellPhase * 1.3f) * 1.65f;
        if (IsDestroyed)
        {
            roll += 11.5f; // Sinking list after Shahed impact
            p.y -= 1.2f * dt;
            transform.position = p;
        }
        transform.rotation = Quaternion.Euler(pitch, baseYawDeg, roll);

        if (shahedTarget != null && dt > 0.0001f)
        {
            Vector3 curT = shahedTarget.position;
            if (hasTrackedTargetPos)
            {
                Vector3 rawVel = (curT - lastTargetPos) / dt;
                trackedTargetVel = Vector3.Lerp(trackedTargetVel, rawVel, 1f - Mathf.Exp(-9f * dt));
            }
            lastTargetPos = curT;
            hasTrackedTargetPos = true;
        }

        if (IsDestroyed || shahedTarget == null || stageManager == null || !stageManager.CanWarshipsFire)
            return;

        float dz = p.z - shahedTarget.position.z;
        // Engage Shahed-136 while warship is ahead in radar fire-control envelope
        if (dz < 22f || dz > 235f)
            return;

        // 1. Fire Mk 41 VLS Guided Surface-to-Air Missile (only from >58m ahead so player always gets a clear dodge window!)
        if (Time.time >= nextMissileTime && dz > 58f && dz < 225f)
        {
            nextMissileTime = Time.time + missileInterval * Random.Range(0.92f, 1.18f);
            FireVlsMissile();
        }

        // 2. Fire Phalanx CIWS / Anti-Air Tracer + Flak Burst aimed cleanly onto the Shahed's flight plane!
        if (Time.time >= nextFlakTime && dz > 36f && dz < 195f)
        {
            nextFlakTime = Time.time + flakInterval * Random.Range(0.88f, 1.18f);
            StartCoroutine(FireCiwsFlakBurstRoutine());
        }
    }

    public void MarkDestroyed()
    {
        IsDestroyed = true;
        StopAllCoroutines();
    }

    private void FireVlsMissile()
    {
        Vector3 localCell = (vlsLaunchToggle++ % 2 == 0) ? forwardVlsLocalPos : aftVlsLocalPos;
        Vector3 launchPos = transform.TransformPoint(localCell);

        // Deck VLS ignition blast & white smoke puff
        SpawnMuzzleFlash(launchPos, 2.2f);

        GameObject mObj = new GameObject("US_SM2_AAMissile");
        AmericanAAMissile missile = mObj.AddComponent<AmericanAAMissile>();
        missile.Launch(
            launchPos,
            shahedTarget,
            stageManager,
            missileSpeed,
            missileTurnRate,
            missileLead,
            sharedFlameMat,
            sharedTrailMat,
            missileLockDistance
        );

        stageManager.NotifyWarshipMissileLaunched(missile, launchPos);
    }

    private IEnumerator FireCiwsFlakBurstRoutine()
    {
        int rounds = flakBurstRounds;
        const float tracerSpeed = 88f;

        for (int i = 0; i < rounds; i++)
        {
            if (IsDestroyed || shahedTarget == null || stageManager == null || !stageManager.CanWarshipsFire)
                yield break;

            Vector3 muzzle = transform.TransformPoint(ciwsMountLocalPos);
            SpawnMuzzleFlash(muzzle, 1.15f);

            // Compute gentle radar lead directly onto the Shahed-136's REAL flight plane (z = shahedTarget.position.z)
            // Readable 88 m/s tracers give ~1.0-1.5s flight time so steady pilots take hits while maneuvering pilots cleanly dodge!
            Vector3 targetNow = shahedTarget.position;
            float estDist = Vector3.Distance(muzzle, targetNow);
            float tFlight = Mathf.Clamp(estDist / tracerSpeed, 0.25f, 1.65f);
            Vector3 predictedPos = targetNow + trackedTargetVel * (tFlight * flakLeadFactor);
            predictedPos.x = Mathf.Clamp(predictedPos.x, -9.8f, 9.8f);
            predictedPos.y = Mathf.Clamp(predictedPos.y, 10.2f, 24.8f);
            predictedPos.z = targetNow.z;

            // Round 0 brackets clearly near the drone; final round aims closer so stationary drones get punished
            float spreadMult = (i == 0 && rounds > 1) ? 1.55f : 0.78f;
            Vector3 scatter = new Vector3(
                Random.Range(-flakSpreadX, flakSpreadX) * spreadMult,
                Random.Range(-flakSpreadY, flakSpreadY) * spreadMult,
                Random.Range(-0.45f, 0.45f)
            );

            Vector3 aimPoint = predictedPos + scatter;
            StartCoroutine(FlyTracerAndFlakRoutine(muzzle, aimPoint, tracerSpeed));

            yield return new WaitForSeconds(0.18f);
        }
    }

    private IEnumerator FlyTracerAndFlakRoutine(Vector3 start, Vector3 airburstPos, float tracerSpeed)
    {
        // Sleek tapered glowing tracer round + soft fading streak (no hard cubes!)
        GameObject bolt = new GameObject("US_CIWS_Tracer");
        bolt.transform.position = start;

        Vector3 dir = (airburstPos - start);
        float dist = dir.magnitude;
        if (dist < 1f)
        {
            Destroy(bolt);
            yield break;
        }
        dir /= dist;
        bolt.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(core.GetComponent<Collider>());
        core.transform.SetParent(bolt.transform, false);
        core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        core.transform.localScale = new Vector3(0.22f, 1.55f, 0.22f);
        MeshRenderer mr = core.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sharedTracerMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        TrailRenderer tr = bolt.AddComponent<TrailRenderer>();
        tr.time = 0.16f;
        tr.minVertexDistance = 0.25f;
        tr.startWidth = 0.38f;
        tr.endWidth = 0.03f;
        tr.sharedMaterial = sharedTrailMat;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        Gradient tg = new Gradient();
        tg.SetKeys(
            new[] { new GradientColorKey(new Color(1.0f, 0.94f, 0.62f), 0f), new GradientColorKey(new Color(1.0f, 0.48f, 0.10f), 1f) },
            new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = tg;

        activeEffects.Add(bolt);

        float duration = Mathf.Clamp(dist / Mathf.Max(20f, tracerSpeed), 0.25f, 2.25f);
        float elapsed = 0f;
        Vector3 prevPos = start;

        while (elapsed < duration && bolt != null)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            Vector3 nextPos = Vector3.Lerp(start, airburstPos, u);
            bolt.transform.position = nextPos;

            // Swept segment graze check so CIWS tracers crossing z = droneZ reliably register direct hits without feeling unfair!
            if (shahedTarget != null && stageManager != null && stageManager.CanWarshipsFire)
            {
                if (SqrDistancePointToSegment(prevPos, nextPos, shahedTarget.position) <= 1.20f * 1.20f)
                {
                    stageManager.HandleShahedHitByAA(shahedTarget.position, isMissile: false);
                    Destroy(bolt);
                    yield break;
                }
            }
            prevPos = nextPos;
            yield return null;
        }

        if (bolt != null)
            Destroy(bolt);

        // Detonate smooth feathered anti-air flak airburst cloud directly on the Shahed's flight plane!
        SpawnFlakAirburst(airburstPos);

        if (shahedTarget != null && stageManager != null && stageManager.CanWarshipsFire)
        {
            float blastRadius = 1.55f;
            if ((airburstPos - shahedTarget.position).sqrMagnitude <= blastRadius * blastRadius)
            {
                stageManager.HandleShahedHitByAA(airburstPos, isMissile: false);
            }
        }
    }

    private static float SqrDistancePointToSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 1e-6f) return (p - a).sqrMagnitude;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        Vector3 closest = a + ab * t;
        return (p - closest).sqrMagnitude;
    }

    private void SpawnMuzzleFlash(Vector3 pos, float size)
    {
        GameObject fx = new GameObject("AA_MuzzleFlash");
        fx.transform.position = pos;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.loop = false;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(size * 1.1f, size * 1.8f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.96f, 0.68f, 0.95f), new Color(1.0f, 0.52f, 0.10f, 0.85f));
        m.maxParticles = 6;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.42f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = sharedFlameMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(fx, 0.35f);
    }

    private void SpawnFlakAirburst(Vector3 pos)
    {
        GameObject puff = new GameObject("AA_FlakAirburst");
        puff.transform.position = pos;

        // 1. Soft radial orange-gold flak detonation flash (no hard geometric sphere or blocky quad!)
        GameObject flashGo = new GameObject("FlakFlash");
        flashGo.transform.SetParent(puff.transform, false);
        ParticleSystem fps = flashGo.AddComponent<ParticleSystem>();
        var fm = fps.main;
        fm.loop = false;
        fm.simulationSpace = ParticleSystemSimulationSpace.World;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
        fm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
        fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.95f, 0.65f, 0.95f), new Color(1.0f, 0.48f, 0.08f, 0.88f));
        fm.maxParticles = 8;
        var fem = fps.emission;
        fem.rateOverTime = 0f;
        fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
        var fsol = fps.sizeOverLifetime;
        fsol.enabled = true;
        fsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.25f), new Keyframe(1f, 0.30f)));
        var fcol = fps.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.44f, 0.06f), 0.5f), new GradientColorKey(new Color(0.5f, 0.14f, 0.04f), 1f) },
            new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
        fcol.color = fg;
        var fpr = fps.GetComponent<ParticleSystemRenderer>();
        fpr.sharedMaterial = sharedFlameMat;
        fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 2. Soft feathered dark flak smoke cloud (organic Perlin puff texture + smooth fade-out!)
        ParticleSystem ps = puff.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.30f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.0f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.24f, 0.22f, 0.22f, 0.72f),
            new Color(0.13f, 0.13f, 0.15f, 0.64f));
        main.maxParticles = 14;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 9) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.55f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.48f), new Keyframe(0.42f, 1.25f), new Keyframe(1f, 1.75f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient sg = new Gradient();
        sg.SetKeys(
            new[] { new GradientColorKey(new Color(0.38f, 0.24f, 0.14f), 0f), new GradientColorKey(new Color(0.18f, 0.18f, 0.20f), 0.28f), new GradientColorKey(new Color(0.28f, 0.28f, 0.30f), 1f) },
            new[] { new GradientAlphaKey(0.74f, 0f), new GradientAlphaKey(0.50f, 0.55f), new GradientAlphaKey(0f, 1f) });
        col.color = sg;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = sharedSmokeMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(puff, 1.6f);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i] != null) Destroy(activeEffects[i]);
        }
        activeEffects.Clear();
    }
}
