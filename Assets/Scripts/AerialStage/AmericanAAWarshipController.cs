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
    private float missileInterval = 3.8f;
    private float flakInterval = 1.9f;
    private float missileSpeed = 40f;
    private float missileTurnRate = 95f;
    private float missileLead = 0.32f;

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

        sharedFlameMat = flameMat;
        sharedTrailMat = trailMat;
        sharedTracerMat = tracerMat;
        sharedSmokeMat = smokeMat;

        worldPos.y = SeaWaveField.SeaLevel - 0.15f;
        transform.position = worldPos;
        transform.rotation = Quaternion.Euler(0f, baseYawDeg, 0f);

        // Scale anti-air lethality cleanly by selected DifficultyManager difficulty
        switch (difficulty)
        {
            case GameDifficulty.Easy:
                missileInterval = isFlagship ? 3.2f : 4.6f;
                flakInterval = isFlagship ? 1.8f : 2.5f;
                missileSpeed = 35f;
                missileTurnRate = 74f;
                missileLead = 0.18f;
                break;

            case GameDifficulty.Hard:
                missileInterval = isFlagship ? 1.95f : 2.85f;
                flakInterval = isFlagship ? 1.05f : 1.45f;
                missileSpeed = 47f;
                missileTurnRate = 128f;
                missileLead = 0.45f;
                break;

            case GameDifficulty.Normal:
            default:
                missileInterval = isFlagship ? 2.45f : 3.55f;
                flakInterval = isFlagship ? 1.35f : 1.90f;
                missileSpeed = 41f;
                missileTurnRate = 98f;
                missileLead = 0.30f;
                break;
        }

        nextMissileTime = Time.time + Random.Range(0.75f, 1.55f);
        nextFlakTime = Time.time + Random.Range(0.35f, 0.95f);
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

        if (IsDestroyed || shahedTarget == null || stageManager == null || !stageManager.CanWarshipsFire)
            return;

        float dz = p.z - shahedTarget.position.z;
        // Engage Shahed-136 while warship is ahead in radar fire-control envelope
        if (dz < 24f || dz > 235f)
            return;

        // 1. Fire Mk 41 VLS Guided Surface-to-Air Missile
        if (Time.time >= nextMissileTime && dz > 42f && dz < 220f)
        {
            nextMissileTime = Time.time + missileInterval * Random.Range(0.90f, 1.15f);
            FireVlsMissile();
        }

        // 2. Fire Phalanx CIWS / Anti-Air Tracer + Flak Burst
        if (Time.time >= nextFlakTime && dz > 28f && dz < 195f)
        {
            nextFlakTime = Time.time + flakInterval * Random.Range(0.85f, 1.18f);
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
            sharedTrailMat
        );

        stageManager.NotifyWarshipMissileLaunched(missile, launchPos);
    }

    private IEnumerator FireCiwsFlakBurstRoutine()
    {
        int rounds = IsFlagship ? 4 : 3;
        for (int i = 0; i < rounds; i++)
        {
            if (IsDestroyed || shahedTarget == null || stageManager == null || !stageManager.CanWarshipsFire)
                yield break;

            Vector3 muzzle = transform.TransformPoint(ciwsMountLocalPos);
            SpawnMuzzleFlash(muzzle, 1.0f);

            // Aim near Shahed-136's flight corridor with slight tactical scatter (dramatic & fair to dodge!)
            Vector3 targetNow = shahedTarget.position;
            Vector3 scatter = new Vector3(
                Random.Range(-4.2f, 4.2f),
                Random.Range(-2.6f, 2.6f),
                Random.Range(4.0f, 14.0f)
            );
            // Every 3rd flagship shot aims tighter to keep pressure exciting
            if (IsFlagship && i == rounds - 1)
                scatter *= 0.48f;

            Vector3 aimPoint = targetNow + scatter;
            StartCoroutine(FlyTracerAndFlakRoutine(muzzle, aimPoint));

            yield return new WaitForSeconds(0.14f);
        }
    }

    private IEnumerator FlyTracerAndFlakRoutine(Vector3 start, Vector3 airburstPos)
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
        core.transform.localScale = new Vector3(0.18f, 1.35f, 0.18f);
        MeshRenderer mr = core.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sharedTracerMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        TrailRenderer tr = bolt.AddComponent<TrailRenderer>();
        tr.time = 0.14f;
        tr.minVertexDistance = 0.25f;
        tr.startWidth = 0.34f;
        tr.endWidth = 0.02f;
        tr.sharedMaterial = sharedTrailMat;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        Gradient tg = new Gradient();
        tg.SetKeys(
            new[] { new GradientColorKey(new Color(1.0f, 0.94f, 0.62f), 0f), new GradientColorKey(new Color(1.0f, 0.48f, 0.10f), 1f) },
            new[] { new GradientAlphaKey(0.90f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = tg;

        activeEffects.Add(bolt);

        const float tracerSpeed = 135f;
        float duration = Mathf.Clamp(dist / tracerSpeed, 0.18f, 1.35f);
        float elapsed = 0f;

        while (elapsed < duration && bolt != null)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            bolt.transform.position = Vector3.Lerp(start, airburstPos, u);

            // Direct mid-flight tracer graze check
            if (shahedTarget != null && stageManager != null && stageManager.CanWarshipsFire)
            {
                if ((bolt.transform.position - shahedTarget.position).sqrMagnitude <= 1.25f * 1.25f)
                {
                    stageManager.HandleShahedHitByAA(bolt.transform.position, isMissile: false);
                    Destroy(bolt);
                    yield break;
                }
            }
            yield return null;
        }

        if (bolt != null)
            Destroy(bolt);

        // Detonate smooth feathered anti-air flak airburst cloud at target altitude!
        SpawnFlakAirburst(airburstPos);

        if (shahedTarget != null && stageManager != null && stageManager.CanWarshipsFire)
        {
            float blastRadius = 2.15f;
            if ((airburstPos - shahedTarget.position).sqrMagnitude <= blastRadius * blastRadius)
            {
                stageManager.HandleShahedHitByAA(airburstPos, isMissile: false);
            }
        }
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
