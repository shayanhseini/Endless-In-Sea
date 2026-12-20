using UnityEngine;

/// <summary>
/// 3D Physical Bow-Chine & Stern Sea-Spray Particle VFX attached directly to the player vessel.
/// Creates soft translucent foamy sea-mist plumes that react naturally to vessel speed, sharp carving
/// turns, Speed Boost surges, and wave-trough hull slams — tuned distinctively for Speedboat vs USV.
/// </summary>
public class SeaBoatSprayVFX : MonoBehaviour
{
    private ParticleSystem bowSprayLeft;
    private ParticleSystem bowSprayRight;
    private ParticleSystem sternRoosterMist;

    private Material sprayMaterial;
    private Texture2D sprayTexture;
    private PlaneController planeController;
    private WorldMovementManager worldMovement;
    private SpeedPowerUpController speedPowerUp;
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

    private void OnDestroy()
    {
        if (sprayMaterial != null) Destroy(sprayMaterial);
        if (sprayTexture != null) Destroy(sprayTexture);
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        planeController = GetComponent<PlaneController>();
        worldMovement = FindFirstObjectByType<WorldMovementManager>();
        speedPowerUp = GetComponent<SpeedPowerUpController>();
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();

        sprayTexture = CreateSoftSeaMistTexture(64);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        sprayMaterial = new Material(shader);
        sprayMaterial.name = "PG_SeaSprayMist_Runtime";
        if (sprayMaterial.HasProperty("_BaseMap")) sprayMaterial.SetTexture("_BaseMap", sprayTexture);
        if (sprayMaterial.HasProperty("_MainTex")) sprayMaterial.SetTexture("_MainTex", sprayTexture);
        if (sprayMaterial.HasProperty("_BaseColor")) sprayMaterial.SetColor("_BaseColor", new Color(0.95f, 0.99f, 1.0f, 0.65f));
        if (sprayMaterial.HasProperty("_Color")) sprayMaterial.SetColor("_Color", new Color(0.95f, 0.99f, 1.0f, 0.65f));
        if (sprayMaterial.HasProperty("_Surface")) sprayMaterial.SetFloat("_Surface", 1f);
        if (sprayMaterial.HasProperty("_Blend")) sprayMaterial.SetFloat("_Blend", 0f);
        if (sprayMaterial.HasProperty("_SrcBlend")) sprayMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (sprayMaterial.HasProperty("_DstBlend")) sprayMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (sprayMaterial.HasProperty("_ZWrite")) sprayMaterial.SetInt("_ZWrite", 0);
        sprayMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sprayMaterial.renderQueue = 3000;

        bowSprayLeft = CreateSprayEmitter("BowSpray_L", new Vector3(-0.88f, -0.22f, 0.75f), new Vector3(-2.1f, 1.15f, -9.5f), startSize: 0.36f);
        bowSprayRight = CreateSprayEmitter("BowSpray_R", new Vector3(0.88f, -0.22f, 0.75f), new Vector3(2.1f, 1.15f, -9.5f), startSize: 0.36f);
        sternRoosterMist = CreateSprayEmitter("SternRoosterMist", new Vector3(0f, -0.20f, -2.15f), new Vector3(0f, 0.65f, -13.5f), startSize: 0.44f);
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

    private void Update()
    {
        if (!initialized || bowSprayLeft == null || bowSprayRight == null || sternRoosterMist == null)
            return;

        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        bool moving = worldMovement != null && worldMovement.IsMovementEnabled;

        if (!moving)
        {
            SetRate(bowSprayLeft, 0f);
            SetRate(bowSprayRight, 0f);
            SetRate(sternRoosterMist, 0f);
            return;
        }

        bool isUsv = planeController != null && planeController.ActiveVesselType == VesselType.USV;
        bool boosting = speedPowerUp != null && speedPowerUp.IsActive;
        float speedNorm = Mathf.Clamp(worldMovement.WorldSpeed / 13f, 0.5f, 1.85f);
        float steer = planeController != null ? planeController.Input.x : 0f;

        // Position stern mist accurately behind outboards vs USV waterjet
        sternRoosterMist.transform.localPosition = new Vector3(0f, -0.14f, isUsv ? -2.35f : -1.95f);

        // Speedboat carves lively outward bow plumes (heavier on outside edge of turn!); USV slices stealthy & low
        float bowBase = (isUsv ? 4.5f : 11f) * speedNorm * (boosting ? 1.55f : 1f);
        float leftCarveBoost = steer > 0.08f ? (steer * (isUsv ? 9f : 26f)) : 0f;
        float rightCarveBoost = steer < -0.08f ? (-steer * (isUsv ? 9f : 26f)) : 0f;

        SetRate(bowSprayLeft, bowBase + leftCarveBoost);
        SetRate(bowSprayRight, bowBase + rightCarveBoost);
        SetRate(sternRoosterMist, (isUsv ? 14f : 18f) * speedNorm * (boosting ? 1.6f : 1f));
    }

    /// <summary>Blasts a crisp physical 3D white-water splash plume when hull slams a wave trough.</summary>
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

                // Multi-puff organic sea-mist cloud (soft feathery edges, never hard circle!)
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
}
