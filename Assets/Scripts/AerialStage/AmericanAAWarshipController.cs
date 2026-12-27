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
        GameObject bolt = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bolt.name = "US_CIWS_Tracer";
        Destroy(bolt.GetComponent<Collider>());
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
        bolt.transform.localScale = new Vector3(0.24f, 0.24f, 3.6f);

        MeshRenderer mr = bolt.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sharedTracerMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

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

        // Detonate dark anti-air flak airburst cloud at target altitude!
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
        GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "AA_MuzzleFlash";
        Destroy(fx.GetComponent<Collider>());
        fx.transform.position = pos;
        fx.transform.localScale = Vector3.one * size;
        MeshRenderer mr = fx.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sharedFlameMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(fx, 0.10f);
    }

    private void SpawnFlakAirburst(Vector3 pos)
    {
        GameObject puff = new GameObject("AA_FlakAirburst");
        puff.transform.position = pos;

        // Bright orange core flash
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(flash.GetComponent<Collider>());
        flash.transform.SetParent(puff.transform, false);
        flash.transform.localScale = Vector3.one * 2.1f;
        MeshRenderer fmr = flash.GetComponent<MeshRenderer>();
        fmr.sharedMaterial = sharedFlameMat;
        fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(flash, 0.14f);

        // Dark expanding flak smoke burst
        ParticleSystem ps = puff.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.20f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.18f, 0.17f, 0.16f, 0.85f),
            new Color(0.09f, 0.09f, 0.10f, 0.78f));
        main.maxParticles = 14;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.65f;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = sharedSmokeMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Destroy(puff, 1.5f);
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
