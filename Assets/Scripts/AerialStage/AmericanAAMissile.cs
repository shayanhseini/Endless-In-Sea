using UnityEngine;

/// <summary>
/// Guided Surface-to-Air Missile (SM-2 style VLS anti-air interceptor) fired upward by the
/// Hunyuan 3D American Anti-Air Warship at the flying Shahed-136 drone.
/// Launches vertically out of the warship's VLS deck with blazing orange exhaust & smoke contrail,
/// pitches over toward the Shahed's predicted altitude/lane, and switches to straight ballistic
/// terminal flight in the final approach so skilled players can dodge it with wings or keyboard!
/// </summary>
public class AmericanAAMissile : MonoBehaviour
{
    private Transform target;
    private ShahedStageManager stageManager;
    private float speed = 32f;
    private float maxTurnDegPerSec = 56f;
    private float verticalBoostTime = 0.24f;
    private float lifetime = 11.5f;
    private float hitRadius = 1.35f;
    private float leadStrength = 0.14f;
    private float ballisticLockDistance = 36f;

    private float age;
    private bool lockedStraight;
    private Vector3 lastTargetPos;
    private Vector3 targetVel;
    private bool active;

    private Transform flameConeTf;

    public bool IsActive => active;

    public void Launch(
        Vector3 spawnPos,
        Transform shahedTarget,
        ShahedStageManager manager,
        float missileSpeed,
        float turnDegPerSec,
        float predictionFactor,
        Material flameMat,
        Material smokeTrailMat,
        float commitLockDistance = 36f)
    {
        target = shahedTarget;
        stageManager = manager;
        speed = missileSpeed;
        maxTurnDegPerSec = turnDegPerSec;
        leadStrength = predictionFactor;
        ballisticLockDistance = Mathf.Clamp(commitLockDistance, 22f, 52f);

        transform.position = spawnPos;

        // Launch steeply upward out of the VLS deck while canted subtly toward the target so pitch-over is crisp & accurate
        Vector3 launchDir = Vector3.up + Vector3.back * 0.25f;
        if (target != null)
        {
            Vector3 toTargetHoriz = target.position - spawnPos;
            toTargetHoriz.y = 0f;
            if (toTargetHoriz.sqrMagnitude > 0.01f)
                launchDir = Vector3.up * 1.35f + toTargetHoriz.normalized * 0.52f;
        }
        transform.rotation = Quaternion.LookRotation(launchDir.normalized, Vector3.up);

        age = 0f;
        lockedStraight = false;
        active = true;
        lastTargetPos = target != null ? target.position : spawnPos + Vector3.up * 20f;
        targetVel = Vector3.zero;

        BuildVisualIfNeeded(flameMat, smokeTrailMat);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!active) return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        age += dt;
        if (age >= lifetime)
        {
            Deactivate();
            return;
        }

        // Flicker blazing rocket booster cone
        if (flameConeTf != null)
        {
            float f = 0.85f + 0.30f * Mathf.Sin(Time.time * 52f + GetInstanceID());
            flameConeTf.localScale = new Vector3(0.28f, 0.28f, 1.35f * f);
        }

        Vector3 prevPos = transform.position;

        if (target != null)
        {
            Vector3 curTargetPos = target.position;
            Vector3 rawVel = (curTargetPos - lastTargetPos) / Mathf.Max(0.005f, dt);
            targetVel = Vector3.Lerp(targetVel, rawVel, 1f - Mathf.Exp(-8f * dt));
            lastTargetPos = curTargetPos;

            Vector3 toTarget = curTargetPos - prevPos;
            float dist = toTarget.magnitude;

            // Lock ballistic heading generously ahead (30..42m = ~0.85..1.5s full reaction & wing-bank dodge window!)
            // ONLY after vertical VLS pitch-over finishes and the missile is aimed cleanly onto the Shahed:
            //  - Stationary / distracted player -> accurate direct hit!
            //  - Active player banking/pitching away -> clean, thrilling, reliable dodge!
            if (!lockedStraight && age >= verticalBoostTime + 0.55f)
            {
                bool passedPlane = prevPos.z <= curTargetPos.z + 2.0f;
                bool alignedInDodgeWindow = dist <= ballisticLockDistance && Vector3.Angle(transform.forward, toTarget) < 12.0f;
                bool forcedCommit = dist <= ballisticLockDistance * 0.72f;
                if (passedPlane || alignedInDodgeWindow || forcedCommit)
                {
                    lockedStraight = true;
                }
            }

            if (!lockedStraight && age >= verticalBoostTime)
            {
                float tPred = Mathf.Clamp((dist / Mathf.Max(15f, speed)) * leadStrength, 0f, 0.22f);
                Vector3 aimPoint = curTargetPos + targetVel * tPred;
                // Keep aim inside realistic flight corridor so velocity spikes never pull missile off-target
                aimPoint.x = Mathf.Clamp(aimPoint.x, -10.5f, 10.5f);
                aimPoint.y = Mathf.Clamp(aimPoint.y, 9.5f, 25.5f);
                Vector3 desiredDir = aimPoint - prevPos;
                if (desiredDir.sqrMagnitude > 0.001f)
                {
                    Quaternion desiredRot = Quaternion.LookRotation(desiredDir.normalized, Vector3.up);
                    // High turn authority ONLY during initial 0.55s VLS pitch-over (prevents shooting into sky),
                    // then gentle fair midcourse tracking so players can smoothly outmaneuver incoming missiles!
                    float activeTurnDeg = age < (verticalBoostTime + 0.55f)
                        ? Mathf.Max(220f, maxTurnDegPerSec * 3.5f)
                        : maxTurnDegPerSec;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, activeTurnDeg * dt);
                }
            }
        }

        Vector3 nextPos = prevPos + transform.forward * (speed * dt);
        transform.position = nextPos;

        // Swept segment-to-point impact check so fast SAM missiles never tunnel past the Shahed-136 between frames!
        if (target != null)
        {
            float sqrDist = SqrDistancePointToSegment(prevPos, nextPos, target.position);
            if (sqrDist <= hitRadius * hitRadius)
            {
                active = false;
                if (stageManager != null)
                    stageManager.HandleShahedHitByAA(target.position, isMissile: true);
                Deactivate();
                return;
            }

            if (nextPos.z < target.position.z - 22f)
            {
                Deactivate();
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

    public void Deactivate()
    {
        active = false;
        Destroy(gameObject);
    }

    private void BuildVisualIfNeeded(Material flameMat, Material smokeTrailMat)
    {
        if (transform.childCount > 0) return;

        // Try loading existing realistic SeaMissile / PlayerRocket mesh if available, else sleek naval SM-2 hull
        GameObject rocketAsset = Resources.Load<GameObject>("PlayerRocket_Strike");
        if (rocketAsset != null)
        {
            GameObject vis = Instantiate(rocketAsset, transform);
            vis.name = "SM2_Body";
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            vis.transform.localScale = Vector3.one * 1.15f;
            foreach (Collider c in vis.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
        else
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "SM2_Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.30f, 1.35f, 0.30f);
        }

        // Soft glowing rocket booster exhaust emitter at tail (-Z) — zero hard sphere or blocky quads!
        GameObject flameGo = new GameObject("BoosterFlame");
        flameGo.transform.SetParent(transform, false);
        flameGo.transform.localPosition = new Vector3(0f, 0f, -1.55f);
        ParticleSystem fps = flameGo.AddComponent<ParticleSystem>();
        var fm = fps.main;
        fm.loop = true;
        fm.simulationSpace = ParticleSystemSimulationSpace.World;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.0f);
        fm.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.96f, 0.68f, 0.95f), new Color(1.0f, 0.45f, 0.08f, 0.88f));
        fm.maxParticles = 24;
        var fem = fps.emission;
        fem.rateOverTime = 45f;
        var fsol = fps.sizeOverLifetime;
        fsol.enabled = true;
        fsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1.0f), new Keyframe(1f, 0.15f)));
        var fcol = fps.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.44f, 0.06f), 0.55f), new GradientColorKey(new Color(0.6f, 0.18f, 0.04f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fcol.color = fg;
        var fpr = fps.GetComponent<ParticleSystemRenderer>();
        fpr.sharedMaterial = flameMat;
        fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        flameConeTf = null;

        // Silky feathered orange-white SAM contrail ribbon so player tracks incoming AA missiles cleanly!
        TrailRenderer tr = gameObject.AddComponent<TrailRenderer>();
        tr.time = 1.05f;
        tr.minVertexDistance = 0.25f;
        tr.startWidth = 0.72f;
        tr.endWidth = 0.06f;
        tr.numCornerVertices = 2;
        tr.numCapVertices = 2;
        tr.sharedMaterial = smokeTrailMat;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.92f, 0.58f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.46f, 0.10f), 0.20f),
                new GradientColorKey(new Color(0.86f, 0.88f, 0.92f), 0.52f),
                new GradientColorKey(new Color(0.75f, 0.78f, 0.84f), 1.0f),
            },
            new[]
            {
                new GradientAlphaKey(0.92f, 0.0f),
                new GradientAlphaKey(0.65f, 0.35f),
                new GradientAlphaKey(0.28f, 0.75f),
                new GradientAlphaKey(0.0f, 1.0f),
            }
        );
        tr.colorGradient = g;
    }
}
