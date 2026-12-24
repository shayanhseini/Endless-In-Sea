using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Full Unity 6 URP port of StarKnightt/storm-run's atmospheric visual engine:
/// - Procedural forked lightning bolts (exact recursive midpoint-displacement algorithm) + 68s storm burst cadence
/// - Sweeping volumetric golden lighthouse searchlight + coastal red-and-white masonry lighthouse tower
/// - Dynamic storm skybox, exponential horizon mist & lightning-reactive moonlight key lighting
/// - Single-draw-call GPU driving wind-slanted rain volume wrapping seamlessly around camera
/// - Warm amber naval stern/bridge lantern on player vessel casting golden reflections in the churning wake
/// - Periodic storm raindrop beads on the camera lens + subtle procedural distant thunder rumbles
/// </summary>
public class StormRunAtmosphereController : MonoBehaviour
{
    public static StormRunAtmosphereController Instance { get; private set; }
    public static bool IsStormActive => Instance != null && Instance.stormEnabled;
    public static float StormTime => Instance != null ? Instance.stormElapsed : Time.time;

    [Header("Storm Master Toggle")]
    [SerializeField] private bool stormEnabled = true;

    [Header("Serialized Storm Assets (Preserved in WebGL Builds)")]
    [SerializeField] private Texture2D stormCloudsTexture;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Material stormRainMaterial;

    [Header("Storm Lighting & Atmosphere")]
    [SerializeField] private float rainStrength = 0.88f;
    [SerializeField] private float lighthouseSweepSpeed = 0.42f;
    [SerializeField] private Vector3 lighthouseOffsetFromPlayer = new Vector3(112f, 24f, 275f);
    [SerializeField] private bool enableThunderAudio = true;

    // Exact 68-second storm lightning cadence from StarKnightt/storm-run/src/navigation.js
    private static readonly float[] LightningBursts = { 0f, 5.8f, 13.6f, 19.9f, 28.6f, 34f, 41.7f, 47.3f, 55f, 61.8f };
    private static readonly float[] LightningBearings = { -0.58f, 0.25f, -0.20f, -0.78f, 0.46f, 0.72f, -0.44f, -0.10f, 0.62f, -0.48f };

    // Global Shader IDs shared across Water, Skybox, Coastline & Rain shaders
    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormFlashId = Shader.PropertyToID("_StormFlash");
    private static readonly int StormStrikeDirId = Shader.PropertyToID("_StormStrikeDir");
    private static readonly int StormBeaconPosId = Shader.PropertyToID("_StormBeaconPos");
    private static readonly int StormBeamDirId = Shader.PropertyToID("_StormBeamDir");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormLanternPosId = Shader.PropertyToID("_StormLanternPos");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormBoltTexId = Shader.PropertyToID("_StormBoltTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");

    private float stormElapsed;
    private int lastBurstIndex = -1;
    private float nextLensRaindropTime;

    private Texture2D[] boltTextures;
    private Material runtimeSkyMat;
    private Material runtimeRainMat;
    private Mesh rainMesh;
    private GameObject rainObject;

    private Light mainDirectionalLight;
    private Light vesselLanternLight;
    private Transform playerTransform;
    private Transform lighthouseRoot;
    private Transform lighthouseHalo;
    private Material lighthouseHaloMat;
    private readonly List<Material> runtimeMaterials = new List<Material>();

    private AudioSource thunderSource;
    private AudioClip[] thunderClips;
    private float pendingThunderAt = -1f;
    private float pendingThunderVol = 0.45f;

    public static StormRunAtmosphereController EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        StormRunAtmosphereController existing = FindFirstObjectByType<StormRunAtmosphereController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("StormRunAtmosphere");
        return go.AddComponent<StormRunAtmosphereController>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (!stormEnabled)
        {
            Shader.SetGlobalFloat(StormModeId, 0f);
            return;
        }

        ResolveSceneReferences();
        GenerateProceduralLightningBolts();
        SetupStormSkyboxAndFog();
        BuildDrivingStormRainMesh();
        BuildCoastalLighthouseLandmark();
        AttachVesselWarmLantern();
        SetupProceduralThunderAudio();

        // Start 1.4s before first lightning burst so opening frame immediately feels dramatic!
        stormElapsed = 4.4f;
        nextLensRaindropTime = Time.time + 1.8f;

        ApplyStormFrame(0f);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Shader.SetGlobalFloat(StormModeId, 0f);
        }

        if (boltTextures != null)
        {
            for (int i = 0; i < boltTextures.Length; i++)
                if (boltTextures[i] != null) Destroy(boltTextures[i]);
        }

        if (rainMesh != null) Destroy(rainMesh);
        if (runtimeSkyMat != null) Destroy(runtimeSkyMat);
        if (runtimeRainMat != null) Destroy(runtimeRainMat);
        if (lighthouseHaloMat != null) Destroy(lighthouseHaloMat);
        for (int i = 0; i < runtimeMaterials.Count; i++)
            if (runtimeMaterials[i] != null) Destroy(runtimeMaterials[i]);
        runtimeMaterials.Clear();

        if (thunderClips != null)
        {
            for (int i = 0; i < thunderClips.Length; i++)
                if (thunderClips[i] != null) Destroy(thunderClips[i]);
        }
    }

    private void ResolveSceneReferences()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTransform = p.transform;

        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].isActiveAndEnabled)
            {
                mainDirectionalLight = lights[i];
                break;
            }
        }
    }

    private void SetupStormSkyboxAndFog()
    {
        if (stormCloudsTexture != null)
        {
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);
        }

        if (stormSkyboxMaterial != null)
        {
            runtimeSkyMat = new Material(stormSkyboxMaterial);
        }
        else
        {
            Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
            if (skyShader != null)
                runtimeSkyMat = new Material(skyShader);
        }

        if (runtimeSkyMat != null)
        {
            if (stormCloudsTexture != null && runtimeSkyMat.HasProperty("_CloudsFallback"))
                runtimeSkyMat.SetTexture("_CloudsFallback", stormCloudsTexture);
            RenderSettings.skybox = runtimeSkyMat;
        }

        // Cool storm twilight ambient lighting (keeps vessels & mines crystal-clear while preserving night storm mood!)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.45f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.33f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.14f, 0.19f, 1f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.00175f;
        RenderSettings.fogColor = new Color(0.252f, 0.317f, 0.392f, 1f);

        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
    }

    private void LateUpdate()
    {
        if (!stormEnabled)
            return;

        stormElapsed += Time.deltaTime;
        ApplyStormFrame(Time.deltaTime);

        // Occasional subtle raindrop beads on the camera lens during the storm
        if (Time.time >= nextLensRaindropTime && Time.timeScale > 0.1f)
        {
            nextLensRaindropTime = Time.time + Random.Range(2.8f, 5.2f);
            bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
            CameraWaterSplashController.TriggerWaveSplash(Random.Range(0.14f, 0.28f), isUsv, Random.Range(-0.4f, 0.4f));
        }

        // Play delayed distant thunder roll after major lightning strike
        if (enableThunderAudio && pendingThunderAt > 0f && Time.time >= pendingThunderAt)
        {
            pendingThunderAt = -1f;
            PlayThunderRumble(pendingThunderVol);
        }
    }

    private void ApplyStormFrame(float dt)
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        // 1. Storm-Run 68s Lightning Weather Cadence (double/triple flicker decay)
        float phase = Mathf.Repeat(stormElapsed, 68f);
        int burstIdx = 0;
        for (int i = LightningBursts.Length - 1; i >= 0; i--)
        {
            if (LightningBursts[i] <= phase)
            {
                burstIdx = i;
                break;
            }
        }

        float age = phase - LightningBursts[burstIdx];
        float flash = Mathf.Exp(-age * 6.7f)
                    + 0.68f * Mathf.Exp(-Mathf.Abs(age - 0.21f) * 35f)
                    + 0.26f * Mathf.Exp(-Mathf.Abs(age - 0.39f) * 50f);
        flash = Mathf.Clamp(flash, 0f, 1.55f);

        if (burstIdx != lastBurstIndex && age < 0.35f)
        {
            lastBurstIndex = burstIdx;
            if (boltTextures != null && boltTextures.Length > 0)
            {
                Shader.SetGlobalTexture(StormBoltTexId, boltTextures[burstIdx % boltTextures.Length]);
            }
            if (enableThunderAudio && Time.time > 1.5f)
            {
                pendingThunderAt = Time.time + Random.Range(0.32f, 0.72f);
                pendingThunderVol = Random.Range(0.34f, 0.56f);
            }
        }

        float bearing = LightningBearings[burstIdx];
        // Lightning occurs cleanly in front of the vessel (+Z horizon in Unity!)
        Vector3 strikeDir = new Vector3(Mathf.Sin(bearing), 0.205f, Mathf.Cos(bearing)).normalized;

        // 2. Lighthouse Beacon Position & Sweeping Volumetric Searchlight Beam
        float seaY = SeaWaveField.SeaLevel;
        Vector3 anchorPos = playerTransform != null ? new Vector3(0f, seaY, playerTransform.position.z) : new Vector3(0f, seaY, -174.4f);

        // Rotate coastal lighthouse gently with the curved strait heading just like PersianGulfHorizonManager
        float headingDeg = SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.CurrentHeadingDeg
            : 0f;
        Quaternion horizonRot = Quaternion.Euler(0f, -headingDeg, 0f);
        Vector3 beaconWorldPos = anchorPos + horizonRot * lighthouseOffsetFromPlayer;

        if (lighthouseRoot != null)
        {
            lighthouseRoot.position = beaconWorldPos;
            lighthouseRoot.rotation = horizonRot;
        }

        // Sweep beam dramatically across the misty storm channel in front of the player
        float sweepAngle = -2.35f + Mathf.Sin(stormElapsed * lighthouseSweepSpeed) * 0.78f;
        Vector3 beamDir = (horizonRot * new Vector3(Mathf.Sin(sweepAngle), -0.055f, Mathf.Cos(sweepAngle))).normalized;

        if (lighthouseHalo != null && Camera.main != null)
        {
            lighthouseHalo.LookAt(Camera.main.transform.position);
            Vector3 toCam = (Camera.main.transform.position - beaconWorldPos).normalized;
            float hot = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(toCam, beamDir)), 24f);
            float haloScale = 14f + hot * 24f;
            lighthouseHalo.localScale = Vector3.one * haloScale;
            if (lighthouseHaloMat != null)
            {
                Color c = new Color(1.0f, 0.87f, 0.62f, Mathf.Clamp01(0.55f + hot * 0.45f));
                if (lighthouseHaloMat.HasProperty("_BaseColor")) lighthouseHaloMat.SetColor("_BaseColor", c);
                if (lighthouseHaloMat.HasProperty("_Color")) lighthouseHaloMat.SetColor("_Color", c);
            }
        }

        // 3. Dynamic Storm Haze Color (brightens organically with every lightning strike!)
        Color baseHaze = new Color(0.252f, 0.317f, 0.392f, 1f);
        Color flashHaze = new Color(0.39f, 0.428f, 0.48f, 1f);
        Color stormHaze = baseHaze + flashHaze * (flash * 0.72f);
        stormHaze.a = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHaze;
        RenderSettings.fogDensity = 0.00172f;

        // 4. Lightning-Reactive Moonlight / Storm-Cloud Key Light + Ambient Pulse
        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.color = Color.Lerp(new Color(0.68f, 0.81f, 1.0f, 1f), new Color(0.86f, 0.93f, 1.0f, 1f), Mathf.Clamp01(flash * 0.7f));
            mainDirectionalLight.intensity = 1.25f + flash * 3.15f;
            mainDirectionalLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
        }

        float ambBoost = 1f + flash * 0.88f;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.45f, 1f) * ambBoost;
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.33f, 1f) * ambBoost;

        // 5. Vessel Warm Stern/Bridge Lantern Position (glows into churning wake & onto wet deck!)
        Vector3 lanternPos = playerTransform != null
            ? playerTransform.TransformPoint(new Vector3(0f, 1.85f, -1.65f))
            : new Vector3(0f, seaY + 1.85f, -176f);

        if (vesselLanternLight != null && playerTransform != null)
        {
            vesselLanternLight.transform.position = lanternPos;
            vesselLanternLight.intensity = 5.4f + 0.35f * Mathf.Sin(stormElapsed * 7.5f);
        }

        // 6. Push All Shared Global Shader Uniforms (Water + Skybox + Coastline + Rain)
        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, stormElapsed);
        Shader.SetGlobalFloat(StormFlashId, flash);
        Shader.SetGlobalVector(StormStrikeDirId, strikeDir);
        Shader.SetGlobalVector(StormBeaconPosId, beaconWorldPos);
        Shader.SetGlobalVector(StormBeamDirId, beamDir);
        Shader.SetGlobalVector(StormHazeColorId, new Vector4(stormHaze.r, stormHaze.g, stormHaze.b, 1f));
        Shader.SetGlobalVector(StormLanternPosId, lanternPos);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        // Keep rain volume bounds centered on main camera so frustum culling never clips it
        if (rainObject != null && Camera.main != null)
        {
            rainObject.transform.position = Camera.main.transform.position;
        }
    }

    // =========================================================================
    // 1. Procedural Forked Lightning Bolts (Port of storm-run/src/sky.js fork())
    // =========================================================================

    private void GenerateProceduralLightningBolts()
    {
        int[] seeds = { 33, 55, 87, 79, 36 };
        boltTextures = new Texture2D[seeds.Length];
        for (int i = 0; i < seeds.Length; i++)
        {
            boltTextures[i] = BuildLightningBoltTexture(512, 512, seeds[i]);
        }
        Shader.SetGlobalTexture(StormBoltTexId, boltTextures[0]);
    }

    private static Texture2D BuildLightningBoltTexture(int w, int h, int seed)
    {
        float[] accum = new float[w * h];
        System.Random rng = new System.Random(seed * 7919 + 17);

        void Fork(float x, float y, float dx, float dy, float width, int depth)
        {
            List<Vector2> pts = new List<Vector2>
            {
                new Vector2(x, y),
                new Vector2(x + dx, y + dy)
            };

            for (int k = 0; k < 7; k++)
            {
                List<Vector2> next = new List<Vector2>(pts.Count * 2);
                for (int i = 1; i < pts.Count; i++)
                {
                    Vector2 a = pts[i - 1];
                    Vector2 b = pts[i];
                    float s = Vector2.Distance(a, b);
                    next.Add(a);
                    next.Add(new Vector2(
                        (a.x + b.x) * 0.5f + ((float)rng.NextDouble() - 0.5f) * s * 0.60f,
                        (a.y + b.y) * 0.5f + ((float)rng.NextDouble() - 0.5f) * s * 0.28f
                    ));
                }
                next.Add(pts[pts.Count - 1]);
                pts = next;
            }

            // Rasterize multi-halo electric bolt segments into accumulation buffer
            float coreRadius = Mathf.Max(0.85f, width * 1.15f);
            float haloRadius = Mathf.Max(3.2f, width * 4.8f);
            for (int i = 1; i < pts.Count; i++)
            {
                DrawBoltSegment(accum, w, h, pts[i - 1], pts[i], coreRadius, haloRadius, width / 1.55f);
            }

            if (depth > 0)
            {
                int branchCount = depth == 2 ? 10 : 3;
                for (int b = 0; b < branchCount; b++)
                {
                    int idx = Mathf.Clamp(rng.Next(12, Mathf.Max(13, pts.Count - 12)), 0, pts.Count - 1);
                    Vector2 p = pts[idx];
                    Fork(
                        p.x,
                        p.y,
                        ((float)rng.NextDouble() - 0.5f) * dy * 0.72f,
                        dy * (0.10f + (float)rng.NextDouble() * 0.30f),
                        width * (0.34f + (float)rng.NextDouble() * 0.22f),
                        depth - 1
                    );
                }
            }
        }

        Fork(w * 0.44f, 0f, w * 0.08f, h, 1.85f, 2);

        Color32[] pixels = new Color32[w * h];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(accum[i]) * 255f), 0, 255);
            pixels[i] = new Color32(v, v, v, v);
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static void DrawBoltSegment(float[] buf, int w, int h, Vector2 a, Vector2 b, float coreR, float haloR, float strength)
    {
        int rCeil = Mathf.CeilToInt(haloR);
        int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x)) - rCeil, 0, w - 1);
        int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x)) + rCeil, 0, w - 1);
        int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y)) - rCeil, 0, h - 1);
        int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y)) + rCeil, 0, h - 1);

        Vector2 ab = b - a;
        float abLen2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
        float invCore2 = 1f / (coreR * coreR);
        float invHalo2 = 1f / (haloR * haloR);

        for (int y = minY; y <= maxY; y++)
        {
            int row = y * w;
            for (int x = minX; x <= maxX; x++)
            {
                float proj = Mathf.Clamp01(((x - a.x) * ab.x + (y - a.y) * ab.y) / abLen2);
                float dx = x - (a.x + ab.x * proj);
                float dy = y - (a.y + ab.y * proj);
                float d2 = dx * dx + dy * dy;
                if (d2 > haloR * haloR) continue;

                float energy = (Mathf.Exp(-d2 * invCore2) * 0.92f + Mathf.Exp(-d2 * invHalo2) * 0.16f) * strength;
                buf[row + x] = Mathf.Min(1.6f, buf[row + x] + energy);
            }
        }
    }

    // =========================================================================
    // 2. Single-Draw-Call GPU Driving Storm Rain Mesh (2,800 wind-slanted streaks)
    // =========================================================================

    private void BuildDrivingStormRainMesh()
    {
        if (stormRainMaterial != null)
        {
            runtimeRainMat = new Material(stormRainMaterial);
        }
        else
        {
            Shader rainShader = Shader.Find("EndlessInSea/URP Storm-Run Driving Rain");
            if (rainShader == null) return;
            runtimeRainMat = new Material(rainShader);
        }

        const int dropCount = 2800;
        Vector3[] verts = new Vector3[dropCount * 4];
        Vector2[] uv0 = new Vector2[dropCount * 4];
        Vector2[] uv1 = new Vector2[dropCount * 4];
        int[] tris = new int[dropCount * 6];

        System.Random rng = new System.Random(440);
        for (int i = 0; i < dropCount; i++)
        {
            Vector3 seed = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
            float k = (float)rng.NextDouble();

            int v = i * 4;
            verts[v + 0] = seed;
            verts[v + 1] = seed;
            verts[v + 2] = seed;
            verts[v + 3] = seed;

            uv0[v + 0] = new Vector2(k, -0.5f);
            uv0[v + 1] = new Vector2(k, -0.5f);
            uv0[v + 2] = new Vector2(k, 0.5f);
            uv0[v + 3] = new Vector2(k, 0.5f);

            uv1[v + 0] = new Vector2(-1f, 0f);
            uv1[v + 1] = new Vector2(1f, 0f);
            uv1[v + 2] = new Vector2(-1f, 0f);
            uv1[v + 3] = new Vector2(1f, 0f);

            int t = i * 6;
            tris[t + 0] = v + 0;
            tris[t + 1] = v + 2;
            tris[t + 2] = v + 1;
            tris[t + 3] = v + 1;
            tris[t + 4] = v + 2;
            tris[t + 5] = v + 3;
        }

        rainMesh = new Mesh { name = "StormRunDrivingRain_Runtime" };
        rainMesh.indexFormat = IndexFormat.UInt32;
        rainMesh.vertices = verts;
        rainMesh.uv = uv0;
        rainMesh.uv2 = uv1;
        rainMesh.triangles = tris;
        // Large bounds centered on camera so Unity never frustum-culls the rain volume
        rainMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 80f);

        rainObject = new GameObject("StormRunDrivingRain");
        rainObject.transform.SetParent(transform, false);
        MeshFilter mf = rainObject.AddComponent<MeshFilter>();
        mf.sharedMesh = rainMesh;
        MeshRenderer mr = rainObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial = runtimeRainMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    // =========================================================================
    // 3. Coastal Red-and-White Storm Lighthouse Landmark + Warm Lamp Halo
    // =========================================================================

    private void BuildCoastalLighthouseLandmark()
    {
        GameObject root = new GameObject("StormRunLighthouse");
        root.transform.SetParent(transform, false);
        lighthouseRoot = root.transform;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (lit == null) lit = Shader.Find("Standard");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");

        Material whiteStone = CreateMat(lit, new Color(0.84f, 0.81f, 0.74f, 1f));
        Material redBand = CreateMat(lit, new Color(0.56f, 0.18f, 0.15f, 1f));
        Material darkIron = CreateMat(lit, new Color(0.14f, 0.15f, 0.18f, 1f));
        Material warmGlass = CreateMat(unlit, new Color(1.0f, 0.88f, 0.62f, 1f));

        // Base tower positioned below lamp origin (0,0,0 = lamp center matching _StormBeaconPos!)
        AddPart(lighthouseRoot, "BaseRockMound", PrimitiveType.Sphere, new Vector3(0f, -24f, 0f), new Vector3(26f, 14f, 26f), darkIron);
        AddPart(lighthouseRoot, "TowerShaft", PrimitiveType.Cylinder, new Vector3(0f, -12.5f, 0f), new Vector3(5.6f, 11.5f, 5.6f), whiteStone);
        AddPart(lighthouseRoot, "RedStripe", PrimitiveType.Cylinder, new Vector3(0f, -8.8f, 0f), new Vector3(5.85f, 2.2f, 5.85f), redBand);
        AddPart(lighthouseRoot, "GalleryDeck", PrimitiveType.Cylinder, new Vector3(0f, -1.6f, 0f), new Vector3(6.8f, 0.45f, 6.8f), darkIron);
        AddPart(lighthouseRoot, "LanternGlass", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(3.8f, 1.6f, 3.8f), warmGlass);
        AddPart(lighthouseRoot, "RoofDome", PrimitiveType.Sphere, new Vector3(0f, 1.9f, 0f), new Vector3(4.6f, 2.6f, 4.6f), redBand);

        // Soft glowing billboard halo around the lighthouse lantern
        GameObject haloObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        haloObj.name = "LighthouseLampHalo";
        haloObj.transform.SetParent(lighthouseRoot, false);
        haloObj.transform.localPosition = Vector3.zero;
        Collider hc = haloObj.GetComponent<Collider>();
        if (hc != null) Destroy(hc);

        lighthouseHalo = haloObj.transform;
        lighthouseHaloMat = new Material(unlit);
        lighthouseHaloMat.mainTexture = CreateSoftRadialHaloTex(64);
        ConfigureAdditiveTransparent(lighthouseHaloMat, new Color(1.0f, 0.87f, 0.62f, 0.72f));
        Renderer hr = haloObj.GetComponent<Renderer>();
        if (hr != null)
        {
            hr.sharedMaterial = lighthouseHaloMat;
            hr.shadowCastingMode = ShadowCastingMode.Off;
            hr.receiveShadows = false;
        }
    }

    private void AttachVesselWarmLantern()
    {
        GameObject lampObj = new GameObject("StormVesselWarmLantern");
        lampObj.transform.SetParent(transform, false);
        vesselLanternLight = lampObj.AddComponent<Light>();
        vesselLanternLight.type = LightType.Point;
        vesselLanternLight.color = new Color(1.0f, 0.62f, 0.24f, 1f);
        vesselLanternLight.intensity = 5.4f;
        vesselLanternLight.range = 16f;
        vesselLanternLight.shadows = LightShadows.None;
    }

    // =========================================================================
    // 4. Procedural Distant Storm Thunder Rumble Audio (WebGL2 Safe PCM)
    // =========================================================================

    private void SetupProceduralThunderAudio()
    {
        if (!enableThunderAudio) return;

        GameObject go = new GameObject("StormThunderAudio");
        go.transform.SetParent(transform, false);
        thunderSource = go.AddComponent<AudioSource>();
        thunderSource.playOnAwake = false;
        thunderSource.loop = false;
        thunderSource.spatialBlend = 0f;
        thunderSource.priority = 95;

        thunderClips = new AudioClip[]
        {
            SynthesizeThunderRumble(2.8f, 107u),
            SynthesizeThunderRumble(3.2f, 419u)
        };
    }

    private void PlayThunderRumble(float vol)
    {
        if (thunderSource == null || thunderClips == null || thunderClips.Length == 0) return;
        if (Time.timeScale <= 0.01f) return;

        AudioClip clip = thunderClips[Random.Range(0, thunderClips.Length)];
        thunderSource.pitch = Random.Range(0.86f, 1.06f);
        thunderSource.PlayOneShot(clip, vol);
    }

    private static AudioClip SynthesizeThunderRumble(float dur, uint seed)
    {
        const int sr = 16000;
        int n = Mathf.RoundToInt(sr * dur);
        float[] data = new float[n];
        uint rng = seed * 2654435761u + 31u;
        float lp1 = 0f, lp2 = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float u = t / dur;
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float noise = ((rng & 0x00FFFFFFu) / 8388607.5f) - 1f;

            // Deep low-pass filtering for cinematic rolling ocean thunder
            lp1 += (noise - lp1) * 0.045f;
            lp2 += (lp1 - lp2) * 0.032f;

            float crack = Mathf.Exp(-t * 9.5f) * 0.45f;
            float swell = Mathf.Clamp01(t / 0.14f) * Mathf.Exp(-t * 1.15f)
                        * (0.72f + 0.28f * Mathf.Sin(t * 7.2f + seed));
            data[i] = Mathf.Clamp((lp2 * 4.8f * swell + lp1 * crack) * (1f - u * 0.25f), -0.92f, 0.92f);
        }

        AudioClip clip = AudioClip.Create($"StormThunder_{seed}", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private Material CreateMat(Shader shader, Color col)
    {
        Material m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        runtimeMaterials.Add(m);
        return m;
    }

    private static void AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        Collider c = obj.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static Texture2D CreateSoftRadialHaloTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * a;
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static void ConfigureAdditiveTransparent(Material mat, Color col)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.One);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)CullMode.Off);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + 20;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
    }
}
