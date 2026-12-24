using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Pre-bakes ALL Storm-Run visual assets statically at Edit time so Play Mode has ZERO startup spike
/// and Edit Mode, Start Menu, and Gameplay render the EXACT same Storm-Run ocean, sky, rain, lighthouse,
/// lighting, reflections, and ACES Filmic post-processing from Frame 0!
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string CloudsTexPath = "Assets/StormRun/Textures/storm_clouds.jpg";
    private const string RockTexPath = "Assets/StormRun/Textures/storm_rock.jpg";
    private const string HaloTexPath = "Assets/StormRun/Textures/storm_lighthouse_halo.png";
    private const string SkyMatPath = "Assets/StormRun/Materials/StormRun_Skybox.mat";
    private const string RainMatPath = "Assets/StormRun/Materials/StormRun_DrivingRain.mat";
    private const string HaloMatPath = "Assets/StormRun/Materials/StormRun_LighthouseHalo.mat";
    private const string HorizonWaterMatPath = "Assets/StormRun/Materials/StormRun_HorizonOcean.mat";
    private const string RainMeshPath = "Assets/StormRun/StormRunDrivingRain.asset";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string PostProfilePath = "Assets/PersianGulf/PG_PostProcessProfile.asset";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Storm-Run/Install & Bake Storm-Run Visual Engine")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[StormRunInstaller] Exit Play Mode before installing.");
            return;
        }

        EnsureFolder("Assets/StormRun");
        EnsureFolder("Assets/StormRun/Textures");
        EnsureFolder("Assets/StormRun/Materials");

        // 1. Configure Storm-Run cloud & rock textures (Linear non-sRGB clouds for smooth sampling!)
        ConfigureTexture(CloudsTexPath, maxSize: 1024, srgb: false, wrap: TextureWrapMode.Repeat);
        ConfigureTexture(RockTexPath, maxSize: 1024, srgb: true, wrap: TextureWrapMode.Repeat);
        Texture2D cloudsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudsTexPath);

        // 2. Pre-bake all 5 Forked Lightning Bolt PNGs ONCE at edit time (eliminates ~1000ms Awake spike!)
        int[] boltSeeds = { 33, 55, 87, 79, 36 };
        Texture2D[] bakedBolts = new Texture2D[boltSeeds.Length];
        for (int i = 0; i < boltSeeds.Length; i++)
        {
            string boltPath = $"Assets/StormRun/Textures/storm_bolt_{i}.png";
            BakeLightningBoltPng(boltPath, 512, 512, boltSeeds[i]);
            AssetDatabase.ImportAsset(boltPath, ImportAssetOptions.ForceUpdate);
            ConfigureTexture(boltPath, maxSize: 512, srgb: false, wrap: TextureWrapMode.Clamp);
            bakedBolts[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(boltPath);
        }

        // 3. Pre-bake soft radial Lighthouse Lamp Halo PNG
        BakeSoftRadialHaloPng(HaloTexPath, 128);
        AssetDatabase.ImportAsset(HaloTexPath, ImportAssetOptions.ForceUpdate);
        ConfigureTexture(HaloTexPath, maxSize: 128, srgb: true, wrap: TextureWrapMode.Clamp);
        Texture2D haloTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HaloTexPath);

        // 4. Bind storm_clouds.jpg directly onto SeaSurface_Gray.mat so Edit Mode & Play Mode match 100%!
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null)
        {
            if (cloudsTex != null && seaMat.HasProperty("_StormCloudsFallback"))
                seaMat.SetTexture("_StormCloudsFallback", cloudsTex);
            if (seaMat.HasProperty("_NormalStrength"))
                seaMat.SetFloat("_NormalStrength", 1.15f);
            EditorUtility.SetDirty(seaMat);
        }

        // 5. Create/Update Storm-Run Skybox Material
        Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
        if (skyShader == null)
        {
            Debug.LogError("[StormRunInstaller] Missing shader: EndlessInSea/URP Storm-Run Skybox");
            return;
        }
        Material skyMat = CreateOrUpdateMat(SkyMatPath, skyShader);
        if (cloudsTex != null) skyMat.SetTexture("_CloudsFallback", cloudsTex);
        if (bakedBolts[0] != null) skyMat.SetTexture("_BoltFallback", bakedBolts[0]);
        EditorUtility.SetDirty(skyMat);

        // 6. Create/Update Storm-Run Driving Rain Material + Pre-baked 2200-streak Rain Mesh asset
        Shader rainShader = Shader.Find("EndlessInSea/URP Storm-Run Driving Rain");
        if (rainShader == null)
        {
            Debug.LogError("[StormRunInstaller] Missing shader: EndlessInSea/URP Storm-Run Driving Rain");
            return;
        }
        Material rainMat = CreateOrUpdateMat(RainMatPath, rainShader);
        rainMat.SetFloat("_RainAlpha", 0.44f);
        rainMat.SetFloat("_StreakWidth", 0.012f);
        rainMat.SetFloat("_StreakLength", 0.019f);
        EditorUtility.SetDirty(rainMat);

        Mesh rainMesh = BakeDrivingRainMeshAsset(RainMeshPath, 2200);

        // 7. Create/Update Lighthouse Halo Material & Static Infinite Horizon Ocean Material
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        Material haloMat = CreateOrUpdateMat(HaloMatPath, unlitShader);
        haloMat.mainTexture = haloTex;
        ConfigureAdditiveTransparent(haloMat, new Color(1.0f, 0.87f, 0.62f, 0.72f));
        EditorUtility.SetDirty(haloMat);

        Material horizonWaterMat = null;
        if (seaMat != null)
        {
            horizonWaterMat = AssetDatabase.LoadAssetAtPath<Material>(HorizonWaterMatPath);
            if (horizonWaterMat == null)
            {
                horizonWaterMat = new Material(seaMat);
                AssetDatabase.CreateAsset(horizonWaterMat, HorizonWaterMatPath);
            }
            else
            {
                horizonWaterMat.CopyPropertiesFromMaterial(seaMat);
            }
            horizonWaterMat.SetFloat("_CurvatureScale", 0f);
            horizonWaterMat.SetFloat("_WaveSwellScale", 0f);
            horizonWaterMat.SetFloat("_WakeEnabled", 0f);
            horizonWaterMat.SetFloat("_LaneHaloEnabled", 0f);
            EditorUtility.SetDirty(horizonWaterMat);
        }

        // 8. Rebuild PG_PostProcessProfile.asset with ACES Filmic Tonemapping + Subtle Storm Bloom + Vignette!
        RebuildStormPostProcessProfile();

        AssetDatabase.SaveAssets();

        // 9. Open GameScene & wire static Storm-Run rig, Lights, Reflections, Fog, Skybox, and Horizon Skirt!
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        StormRunAtmosphereController ctrl = Object.FindFirstObjectByType<StormRunAtmosphereController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            GameObject go = new GameObject("StormRunAtmosphere");
            ctrl = go.AddComponent<StormRunAtmosphereController>();
        }

        // Clean rebuild of serialized rig children under StormRunAtmosphere (ZERO runtime spawning!)
        DestroyChildIfExists(ctrl.transform, "StormRunDrivingRain");
        DestroyChildIfExists(ctrl.transform, "StormRunLighthouse");
        DestroyChildIfExists(ctrl.transform, "StormVesselWarmLantern");

        GameObject rainObj = new GameObject("StormRunDrivingRain");
        rainObj.transform.SetParent(ctrl.transform, false);
        MeshFilter rmf = rainObj.AddComponent<MeshFilter>();
        rmf.sharedMesh = rainMesh;
        MeshRenderer rmr = rainObj.AddComponent<MeshRenderer>();
        rmr.sharedMaterial = rainMat;
        rmr.shadowCastingMode = ShadowCastingMode.Off;
        rmr.receiveShadows = false;
        rmr.lightProbeUsage = LightProbeUsage.Off;
        rmr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        Transform lighthouseRoot = BuildStaticLighthouse(ctrl.transform, haloMat, out Transform lighthouseHalo);

        GameObject lanternObj = new GameObject("StormVesselWarmLantern");
        lanternObj.transform.SetParent(ctrl.transform, false);
        Light lanternLight = lanternObj.AddComponent<Light>();
        lanternLight.type = LightType.Point;
        lanternLight.color = new Color(1.0f, 0.58f, 0.20f, 1f);
        lanternLight.intensity = 4.8f;
        lanternLight.range = 16f;
        lanternLight.shadows = LightShadows.None;

        // Fix main Directional Light in GameScene: disable 5000K sunny warm ColorTemperature & set cool storm moonlight!
        Light mainDirLight = null;
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < allLights.Length; i++)
        {
            if (allLights[i] != null && allLights[i].type == LightType.Directional && allLights[i].gameObject.activeInHierarchy)
            {
                mainDirLight = allLights[i];
                break;
            }
        }
        if (mainDirLight != null)
        {
            mainDirLight.useColorTemperature = false;
            mainDirLight.color = new Color(0.66f, 0.80f, 1.0f, 1f);
            mainDirLight.intensity = 1.15f;
            mainDirLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
            EditorUtility.SetDirty(mainDirLight);
        }

        // Pre-place InfiniteHorizonOceanSkirt under PersianGulfHorizon so distant 2800m sea is already present in Edit Mode!
        PersianGulfHorizonManager horiz = Object.FindFirstObjectByType<PersianGulfHorizonManager>(FindObjectsInactive.Include);
        if (horiz != null && horizonWaterMat != null)
        {
            DestroyChildIfExists(horiz.transform, "InfiniteHorizonOceanSkirt");
            GameObject skirt = GameObject.CreatePrimitive(PrimitiveType.Plane);
            skirt.name = "InfiniteHorizonOceanSkirt";
            skirt.transform.SetParent(horiz.transform, false);
            skirt.transform.localPosition = new Vector3(0f, -0.44f, 1100f);
            skirt.transform.localRotation = Quaternion.identity;
            skirt.transform.localScale = new Vector3(480f, 1f, 320f);
            Collider col = skirt.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer sr = skirt.GetComponent<Renderer>();
            if (sr != null)
            {
                sr.sharedMaterial = horizonWaterMat;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
                sr.lightProbeUsage = LightProbeUsage.Off;
                sr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        // Wire all serialized references on StormRunAtmosphereController
        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("stormEnabled").boolValue = true;
        so.FindProperty("stormCloudsTexture").objectReferenceValue = cloudsTex;
        so.FindProperty("stormSkyboxMaterial").objectReferenceValue = skyMat;
        so.FindProperty("stormRainMaterial").objectReferenceValue = rainMat;
        so.FindProperty("prebakedRainMesh").objectReferenceValue = rainMesh;
        so.FindProperty("rainObjectTransform").objectReferenceValue = rainObj.transform;
        so.FindProperty("lighthouseRoot").objectReferenceValue = lighthouseRoot;
        so.FindProperty("lighthouseHalo").objectReferenceValue = lighthouseHalo;
        so.FindProperty("vesselLanternLight").objectReferenceValue = lanternLight;
        so.FindProperty("mainDirectionalLight").objectReferenceValue = mainDirLight;

        SerializedProperty boltsProp = so.FindProperty("prebakedBoltTextures");
        boltsProp.arraySize = bakedBolts.Length;
        for (int i = 0; i < bakedBolts.Length; i++)
            boltsProp.GetArrayElementAtIndex(i).objectReferenceValue = bakedBolts[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Fix GameScene RenderSettings: remove bright sunny midday CustomReflection cubemap!
        RenderSettings.skybox = skyMat;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0.42f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.22f, 0.31f, 0.42f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.16f, 0.23f, 0.31f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.06f, 0.11f, 0.16f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.252f, 0.317f, 0.392f, 1f);
        RenderSettings.fogDensity = 0.00175f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Baked all Storm-Run assets, fixed Linear colors/lights/reflections/ACES profile, and saved GameScene!");
    }

    private static void RebuildStormPostProcessProfile()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);
        }

        // Remove any broken null sub-assets / references
        for (int i = profile.components.Count - 1; i >= 0; i--)
        {
            if (profile.components[i] != null)
                Object.DestroyImmediate(profile.components[i], true);
        }
        profile.components.Clear();

        Tonemapping tm = profile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);
        AssetDatabase.AddObjectToAsset(tm, profile);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.32f);
        bloom.scatter.Override(0.62f);
        bloom.tint.Override(new Color(0.84f, 0.92f, 1.0f, 1f));
        AssetDatabase.AddObjectToAsset(bloom, profile);

        Vignette vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.16f);
        vig.smoothness.Override(0.45f);
        AssetDatabase.AddObjectToAsset(vig, profile);

        EditorUtility.SetDirty(profile);
    }

    private static Transform BuildStaticLighthouse(Transform parent, Material haloMat, out Transform haloTf)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

        Material whiteStone = CreateOrUpdateMat("Assets/StormRun/Materials/StormRun_LH_Stone.mat", lit);
        SetMatColor(whiteStone, new Color(0.76f, 0.74f, 0.69f, 1f));
        whiteStone.SetFloat("_Smoothness", 0.18f);

        Material redBand = CreateOrUpdateMat("Assets/StormRun/Materials/StormRun_LH_Red.mat", lit);
        SetMatColor(redBand, new Color(0.50f, 0.16f, 0.14f, 1f));
        redBand.SetFloat("_Smoothness", 0.22f);

        Material darkIron = CreateOrUpdateMat("Assets/StormRun/Materials/StormRun_LH_Iron.mat", lit);
        SetMatColor(darkIron, new Color(0.14f, 0.16f, 0.19f, 1f));
        darkIron.SetFloat("_Smoothness", 0.35f);

        Material warmGlass = CreateOrUpdateMat("Assets/StormRun/Materials/StormRun_LH_Glass.mat", unlit);
        SetMatColor(warmGlass, new Color(1.45f, 1.05f, 0.45f, 1f));

        GameObject root = new GameObject("StormRunLighthouse");
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(112f, 21f, 100f);

        AddPart(root.transform, "BaseRockMound", PrimitiveType.Sphere, new Vector3(0f, -24f, 0f), new Vector3(26f, 14f, 26f), darkIron);
        AddPart(root.transform, "TowerShaft", PrimitiveType.Cylinder, new Vector3(0f, -12.5f, 0f), new Vector3(5.6f, 11.5f, 5.6f), whiteStone);
        AddPart(root.transform, "RedStripe", PrimitiveType.Cylinder, new Vector3(0f, -8.8f, 0f), new Vector3(5.85f, 2.2f, 5.85f), redBand);
        AddPart(root.transform, "GalleryDeck", PrimitiveType.Cylinder, new Vector3(0f, -1.6f, 0f), new Vector3(6.8f, 0.45f, 6.8f), darkIron);
        AddPart(root.transform, "LanternGlass", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(3.8f, 1.6f, 3.8f), warmGlass);
        AddPart(root.transform, "RoofDome", PrimitiveType.Sphere, new Vector3(0f, 1.9f, 0f), new Vector3(4.6f, 2.6f, 4.6f), redBand);

        GameObject haloObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        haloObj.name = "LighthouseLampHalo";
        haloObj.transform.SetParent(root.transform, false);
        haloObj.transform.localPosition = Vector3.zero;
        haloObj.transform.localScale = Vector3.one * 18f;
        Collider hc = haloObj.GetComponent<Collider>();
        if (hc != null) Object.DestroyImmediate(hc);
        Renderer hr = haloObj.GetComponent<Renderer>();
        if (hr != null)
        {
            hr.sharedMaterial = haloMat;
            hr.shadowCastingMode = ShadowCastingMode.Off;
            hr.receiveShadows = false;
        }

        haloTf = haloObj.transform;
        return root.transform;
    }

    private static Mesh BakeDrivingRainMeshAsset(string assetPath, int dropCount)
    {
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

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(assetPath);

        Mesh mesh = new Mesh { name = "StormRunDrivingRain" };
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.uv = uv0;
        mesh.uv2 = uv1;
        mesh.triangles = tris;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 80f);

        AssetDatabase.CreateAsset(mesh, assetPath);
        return mesh;
    }

    private static void BakeLightningBoltPng(string assetPath, int w, int h, int seed)
    {
        float[] accum = new float[w * h];
        System.Random rng = new System.Random(seed * 7919 + 17);

        void Fork(float x, float y, float dx, float dy, float width, int depth)
        {
            List<Vector2> pts = new List<Vector2> { new Vector2(x, y), new Vector2(x + dx, y + dy) };
            for (int k = 0; k < 7; k++)
            {
                List<Vector2> next = new List<Vector2>(pts.Count * 2);
                for (int i = 1; i < pts.Count; i++)
                {
                    Vector2 a = pts[i - 1], b = pts[i];
                    float s = Vector2.Distance(a, b);
                    next.Add(a);
                    next.Add(new Vector2(
                        (a.x + b.x) * 0.5f + ((float)rng.NextDouble() - 0.5f) * s * 0.60f,
                        (a.y + b.y) * 0.5f + ((float)rng.NextDouble() - 0.5f) * s * 0.28f));
                }
                next.Add(pts[pts.Count - 1]);
                pts = next;
            }

            float coreR = Mathf.Max(0.85f, width * 1.15f);
            float haloR = Mathf.Max(3.2f, width * 4.8f);
            for (int i = 1; i < pts.Count; i++)
                DrawBoltSegment(accum, w, h, pts[i - 1], pts[i], coreR, haloR, width / 1.55f);

            if (depth > 0)
            {
                int branchCount = depth == 2 ? 10 : 3;
                for (int b = 0; b < branchCount; b++)
                {
                    int idx = Mathf.Clamp(rng.Next(12, Mathf.Max(13, pts.Count - 12)), 0, pts.Count - 1);
                    Vector2 p = pts[idx];
                    Fork(p.x, p.y, ((float)rng.NextDouble() - 0.5f) * dy * 0.72f,
                        dy * (0.10f + (float)rng.NextDouble() * 0.30f),
                        width * (0.34f + (float)rng.NextDouble() * 0.22f), depth - 1);
                }
            }
        }

        Fork(w * 0.44f, 0f, w * 0.08f, h, 1.85f, 2);

        Color32[] px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(accum[i]) * 255f), 0, 255);
            px[i] = new Color32(v, v, v, v);
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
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

    private static void BakeSoftRadialHaloPng(string assetPath, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * a;
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static Material CreateOrUpdateMat(string path, Shader shader)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.shader = shader;
        }
        return m;
    }

    private static void SetMatColor(Material m, Color col)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        EditorUtility.SetDirty(m);
    }

    private static void AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        Collider c = obj.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static void ConfigureAdditiveTransparent(Material mat, Color col)
    {
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.One);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)CullMode.Off);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + 20;
        SetMatColor(mat, col);
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform existing = parent.Find(childName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }

    private static void ConfigureTexture(string path, int maxSize, bool srgb, TextureWrapMode wrap)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.wrapMode = wrap;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = true;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = maxSize;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int idx = path.LastIndexOf('/');
        string parent = path.Substring(0, idx);
        string name = path.Substring(idx + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
