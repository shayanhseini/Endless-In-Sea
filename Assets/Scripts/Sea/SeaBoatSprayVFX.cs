using UnityEngine;

/// <summary>
/// 3D Physical Bow-Chine & Stern Sea-Spray Particle VFX + High-Speed Aerial Boost Wind Streaks
/// attached directly to the player vessel.
/// - Normal cruise: soft translucent foamy sea-mist plumes reacting to speed & sharp carving turns.
/// - Speed Boost active: launches crisp 3D aerodynamic wind streaks flying through the air tunnel
///   around the boat & camera + side slipstream vapor wisps!
/// </summary>
public class SeaBoatSprayVFX : MonoBehaviour
{
    private ParticleSystem bowSprayLeft;
    private ParticleSystem bowSprayRight;
    private ParticleSystem sternRoosterMist;

    // Aerial Speed-Boost Acceleration VFX (active strictly during Speed Boost!)
    private ParticleSystem boostAirStreaks;
    private ParticleSystem boostSlipstreamLeft;
    private ParticleSystem boostSlipstreamRight;

    private Material sprayMaterial;
    private Texture2D sprayTexture;
    private Material airStreakMaterial;
    private Texture2D airStreakTexture;

    private PlaneController planeController;
    private WorldMovementManager worldMovement;
    private SpeedPowerUpController speedPowerUp;
    private float boostAirBlend;
    private bool initialized;

    public static SeaBoatSprayVFX AttachTo(PlaneController pc)
    {
        if (pc == null) return null;
        SeaBoatSprayVFX existing = pc.GetComponent<SeaBoatSprayVFX>();
        if (existing != null)
        {
            existing.InitializeIfNeeded();
            return existing;
        }
        SeaBoatSprayVFX comp = pc.gameObject.AddComponent<SeaBoatSprayVFX>();
        comp.InitializeIfNeeded();
        return comp;
    }

    private void Awake()
    {
        InitializeIfNeeded();
    }

    private void OnEnable()
    {
        GameEvents.SpeedBoostActivated += HandleBoostActivated;
    }

    private void OnDisable()
    {
        GameEvents.SpeedBoostActivated -= HandleBoostActivated;
    }

    private void OnDestroy()
    {
        if (sprayMaterial != null) Destroy(sprayMaterial);
        if (sprayTexture != null) Destroy(sprayTexture);
        if (airStreakMaterial != null) Destroy(airStreakMaterial);
        if (airStreakTexture != null) Destroy(airStreakTexture);
    }

    private void HandleBoostActivated()
    {
        EmitBoostSurgeBurst();
    }

    public void EmitBoostSurgeBurst()
    {
        if (!initialized) return;
        if (boostAirStreaks != null)
            boostAirStreaks.Emit(32);
        if (boostSlipstreamLeft != null)
            boostSlipstreamLeft.Emit(10);
        if (boostSlipstreamRight != null)
            boostSlipstreamRight.Emit(10);
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        planeController = GetComponent<PlaneController>();
        worldMovement = FindFirstObjectByType<WorldMovementManager>();
        speedPowerUp = GetComponent<SpeedPowerUpController>();
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        // 1. Soft sea-mist material for bow & stern spray
        sprayTexture = CreateSoftSeaMistTexture(64);
        sprayMaterial = CreateTransparentParticleMat(shader, "PG_SeaSprayMist_Runtime", sprayTexture, new Color(0.95f, 0.99f, 1.0f, 0.65f), additive: false);

        // 2. Aerodynamic tapered streak material for high-speed boost air-rush
        airStreakTexture = CreateAirStreakTexture(128, 32);
        airStreakMaterial = CreateTransparentParticleMat(shader, "PG_BoostAirStreak_Runtime", airStreakTexture, new Color(0.92f, 0.98f, 1.0f, 0.85f), additive: true);

        bowSprayLeft = CreateSprayEmitter("BowSpray_L", new Vector3(-0.88f, -0.22f, 0.75f), new Vector3(-2.1f, 1.15f, -9.5f), startSize: 0.36f);
        bowSprayRight = CreateSprayEmitter("BowSpray_R", new Vector3(0.88f, -0.22f, 0.75f), new Vector3(2.1f, 1.15f, -9.5f), startSize: 0.36f);
        sternRoosterMist = CreateSprayEmitter("SternRoosterMist", new Vector3(0f, -0.20f, -2.15f), new Vector3(0f, 0.65f, -13.5f), startSize: 0.44f);

        // 3. 3D Aerial Boost Wind-Tunnel Streaks & Hull Slipstream Wisps
        boostAirStreaks = CreateBoostAirTunnelEmitter();
        boostSlipstreamLeft = CreateSlipstreamWispEmitter("BoostSlipstream_L", new Vector3(-1.25f, 0.85f, 0.6f));
        boostSlipstreamRight = CreateSlipstreamWispEmitter("BoostSlipstream_R", new Vector3(1.25f, 0.85f, 0.6f));
    }

    private static Material CreateTransparentParticleMat(Shader shader, string matName, Texture2D tex, Color col, bool additive)
    {
        Material mat = new Material(shader);
        mat.name = matName;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = additive ? 3050 : 3000;
        return mat;
    }

    private ParticleSystem CreateSprayEmitter(string emitterName, Vector3 localPos, Vector3 baseVelocity, float startSize)
    {
        GameObject obj = new GameObject(emitterName);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.76f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.65f, startSize * 1.25f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.90f, 0.98f, 1.0f, 0.42f),
            new Color(0.98f, 1.0f, 1.0f, 0.62f));
        main.gravityModifier = 0.82f;
        main.maxParticles = 96;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.24f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(baseVelocity.x * 0.75f, baseVelocity.x * 1.35f);
        vel.y = new ParticleSystem.MinMaxCurve(baseVelocity.y * 0.65f, baseVelocity.y * 1.35f);
        vel.z = new ParticleSystem.MinMaxCurve(baseVelocity.z * 0.8f, baseVelocity.z * 1.25f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1f, 2.05f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.86f, 0.96f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.68f, 0.14f), new GradientAlphaKey(0.30f, 0.58f), new GradientAlphaKey(0f, 1f) });
        colOverLife.color = grad;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sprayMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        return ps;
    }

    /// <summary>
    /// High-speed aerial wind-tunnel streaks shooting past the boat and camera through the sky
    /// whenever Speed Boost is engaged. Uses a ring-shaped spawn canopy so center visibility stays crystal clear.
    /// </summary>
    private ParticleSystem CreateBoostAirTunnelEmitter()
    {
        GameObject obj = new GameObject("BoostAirStreaks");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 3.8f, 27f);
        obj.transform.localRotation = Quaternion.identity;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.34f, 0.54f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.76f, 0.95f, 1.0f, 0.62f),
            new Color(1.0f, 0.99f, 0.94f, 0.85f));
        main.gravityModifier = 0f;
        main.maxParticles = 140;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        // Wide elliptical ring in the sky ahead of the boat (left, right & overhead — center stays clear!)
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 8.2f;
        shape.radiusThickness = 0.62f;
        shape.arc = 220f;
        shape.rotation = new Vector3(0f, 0f, -20f); // Spans from low-right over top sky to low-left!
        shape.scale = new Vector3(1.55f, 0.82f, 1.0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.6f, 0.4f);
        vel.z = new ParticleSystem.MinMaxCurve(-84f, -56f);

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.84f, 0.96f, 1.0f), 0f),
                new GradientColorKey(Color.white, 0.35f),
                new GradientColorKey(new Color(1.0f, 0.92f, 0.72f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.88f, 0.18f),
                new GradientAlphaKey(0.72f, 0.68f),
                new GradientAlphaKey(0f, 1f)
            });
        colOverLife.color = grad;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = airStreakMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0.085f;
        renderer.lengthScale = 5.2f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        return ps;
    }

    /// <summary>
    /// Aerodynamic air-vapor ribbons peeling off the port & starboard hull flanks during Speed Boost.
    /// </summary>
    private ParticleSystem CreateSlipstreamWispEmitter(string emitterName, Vector3 localPos)
    {
        GameObject obj = new GameObject(emitterName);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.85f, 0.97f, 1.0f, 0.50f),
            new Color(1.0f, 0.96f, 0.82f, 0.72f));
        main.gravityModifier = 0f;
        main.maxParticles = 48;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.22f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(localPos.x < 0f ? -1.4f : 0.4f, localPos.x < 0f ? -0.4f : 1.4f);
        vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.95f);
        vel.z = new ParticleSystem.MinMaxCurve(-46f, -32f);

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.78f, 0.95f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.16f), new GradientAlphaKey(0f, 1f) });
        colOverLife.color = grad;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = airStreakMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.065f;
        renderer.lengthScale = 3.8f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        return ps;
    }

    private void Update()
    {
        if (!initialized || bowSprayLeft == null || bowSprayRight == null || sternRoosterMist == null)
            return;

        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (speedPowerUp == null) speedPowerUp = GetComponent<SpeedPowerUpController>();
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();

        bool moving = worldMovement != null && worldMovement.IsMovementEnabled;

        if (!moving)
        {
            boostAirBlend = 0f;
            SetRate(bowSprayLeft, 0f);
            SetRate(bowSprayRight, 0f);
            SetRate(sternRoosterMist, 0f);
            if (boostAirStreaks != null) SetRate(boostAirStreaks, 0f);
            if (boostSlipstreamLeft != null) SetRate(boostSlipstreamLeft, 0f);
            if (boostSlipstreamRight != null) SetRate(boostSlipstreamRight, 0f);
            return;
        }

        SeaVesselProfile profile = planeController != null ? planeController.ActiveProfile : VesselSelectionManager.GetActiveProfile();
        bool isHeavy = profile.isHeavyHull;
        bool boosting = speedPowerUp != null && speedPowerUp.IsActive;
        float speedNorm = Mathf.Clamp(worldMovement.WorldSpeed / 13f, 0.5f, 1.85f);
        float steer = planeController != null ? planeController.Input.x : 0f;

        // Position bow chine, stern mist & boost air slipstreams accurately for each of the 4 hulls
        float bowX = Mathf.Max(0.62f, profile.hullHalfBeam + 0.12f);
        float bowZ = Mathf.Max(0.60f, profile.hullHalfLength * 0.42f);
        bowSprayLeft.transform.localPosition = new Vector3(-bowX, -0.18f, bowZ);
        bowSprayRight.transform.localPosition = new Vector3(bowX, -0.18f, bowZ);
        sternRoosterMist.transform.localPosition = new Vector3(0f, -0.14f, profile.spraySternZ < -0.5f ? profile.spraySternZ : (isHeavy ? -2.35f : -2.05f));

        if (boostSlipstreamLeft != null)
            boostSlipstreamLeft.transform.localPosition = new Vector3(-(bowX + 0.25f), 0.72f, bowZ * 0.65f);
        if (boostSlipstreamRight != null)
            boostSlipstreamRight.transform.localPosition = new Vector3(bowX + 0.25f, 0.72f, bowZ * 0.65f);

        // Per-hull hydrodynamic spray signatures:
        // - Taregh: dramatic flaring outward carve sheets
        // - Heydar 110: taut high-speed air-tunnel stern roostertail mist
        // - Azarakhsh: solid patrol-boat bow shoulders
        // - Almohandes: steady wave-piercing heavy hull wash
        float bowFactor = profile.bowSprayFactor > 0.05f ? profile.bowSprayFactor : (isHeavy ? 0.65f : 1.15f);
        float carveFactor = profile.carveSprayFactor > 0.05f ? profile.carveSprayFactor : (isHeavy ? 0.85f : 1.85f);
        float sternFactor = profile.sternMistFactor > 0.05f ? profile.sternMistFactor : 1.0f;

        float bowBase = 9.5f * bowFactor * speedNorm * (boosting ? 1.65f : 1f);
        float leftCarveBoost = steer > 0.08f ? (steer * 14f * carveFactor) : 0f;
        float rightCarveBoost = steer < -0.08f ? (-steer * 14f * carveFactor) : 0f;

        SetRate(bowSprayLeft, bowBase + leftCarveBoost);
        SetRate(bowSprayRight, bowBase + rightCarveBoost);
        SetRate(sternRoosterMist, 16.5f * sternFactor * speedNorm * (boosting ? 1.75f : 1f));

        // Smooth ramp for 3D aerial wind-streaks strictly during Speed Boost!
        float targetBoost = boosting ? 1f : 0f;
        float rateLerp = boosting ? 12f : 5.5f;
        boostAirBlend = Mathf.Lerp(boostAirBlend, targetBoost, 1f - Mathf.Exp(-rateLerp * Time.deltaTime));

        if (boostAirStreaks != null)
        {
            // Keep wind tunnel upright relative to world horizon even when boat rolls in a turn
            boostAirStreaks.transform.rotation = Quaternion.identity;
            SetRate(boostAirStreaks, boostAirBlend > 0.03f ? (92f * boostAirBlend) : 0f);
        }
        if (boostSlipstreamLeft != null)
            SetRate(boostSlipstreamLeft, boostAirBlend > 0.03f ? (28f * boostAirBlend) : 0f);
        if (boostSlipstreamRight != null)
            SetRate(boostSlipstreamRight, boostAirBlend > 0.03f ? (28f * boostAirBlend) : 0f);
    }

    /// <summary>Blasts a crisp physical 3D white-water splash plume when hull skims a wave or carves hard.</summary>
    public void EmitWaveSlamBurst(float intensity, bool isUsv, float steerBias)
    {
        if (!initialized || bowSprayLeft == null || bowSprayRight == null)
            return;

        int sideCount = Mathf.RoundToInt(Mathf.Lerp(isUsv ? 4 : 7, isUsv ? 9 : 16, Mathf.Clamp01(intensity)));
        int leftN = steerBias > 0.15f ? Mathf.RoundToInt(sideCount * 1.35f) : sideCount;
        int rightN = steerBias < -0.15f ? Mathf.RoundToInt(sideCount * 1.35f) : sideCount;

        bowSprayLeft.Emit(leftN);
        bowSprayRight.Emit(rightN);
        if (sternRoosterMist != null)
            sternRoosterMist.Emit(Mathf.RoundToInt(sideCount * 0.7f));
    }

    private static void SetRate(ParticleSystem ps, float rate)
    {
        var em = ps.emission;
        em.rateOverTime = rate;
    }

    private static Texture2D CreateSoftSeaMistTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] cols = new Color[size * size];
        float c = (size - 1) * 0.5f;
        float invR = 1f / (size * 0.48f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - c) * invR;
                float ny = (y - c) * invR;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 1f)
                {
                    cols[y * size + x] = Color.clear;
                    continue;
                }

                float n1 = Mathf.PerlinNoise(x * 0.12f + 3.1f, y * 0.12f + 7.4f);
                float n2 = Mathf.PerlinNoise(x * 0.25f + 19.3f, y * 0.25f + 5.2f);
                float puff = Mathf.Lerp(0.55f, 1.15f, n1 * 0.65f + n2 * 0.35f);

                float falloff = 1f - r * r;
                float alpha = Mathf.Clamp01(falloff * falloff * puff);
                cols[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }

    /// <summary>Creates a sleek, razor-tapered aerodynamic wind-streak texture (bright center, feathery tips).</summary>
    private static Texture2D CreateAirStreakTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] cols = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = ((y + 0.5f) / height) * 2f - 1f; // -1..1 across thickness
            float radial = Mathf.Clamp01(1f - Mathf.Abs(v));
            float coreY = Mathf.Pow(radial, 2.4f);

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width; // 0..1 along streak length
                // Soft comet-like longitudinal taper (faster lead edge, long trailing wisp)
                float along = Mathf.Sin(u * Mathf.PI);
                along = Mathf.Pow(Mathf.Clamp01(along), 0.72f);
                float alpha = coreY * along;
                cols[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }
}
