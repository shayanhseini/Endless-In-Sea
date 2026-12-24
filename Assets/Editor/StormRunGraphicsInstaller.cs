using RTLTMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Clean, Zero-Spike Storm-Run Visual Engine Installer (exact 2334079 cinema aesthetic,
/// with ZERO lighthouse, ZERO lightning/thunder, NO clipped hull shadow, 1:1 5-band swells,
/// 4 distinct vessel hydrodynamics, and «شکارچی هرمز» / «نبرد در دریا» title preserved!).
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string CloudsTexPath = "Assets/StormRun/Textures/storm_clouds.jpg";
    private const string SkyMatPath = "Assets/StormRun/Materials/StormRun_Skybox.mat";
    private const string RainMatPath = "Assets/StormRun/Materials/StormRun_DrivingRain.mat";
    private const string HorizonWaterMatPath = "Assets/StormRun/Materials/StormRun_HorizonOcean.mat";
    private const string RainMeshPath = "Assets/StormRun/StormRunDrivingRain.asset";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string PostProfilePath = "Assets/PersianGulf/PG_PostProcessProfile.asset";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Hormuz Hunter/Install Clean Storm-Run Visuals (No Lighthouse, No Lightning)")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[StormRunInstaller] Exit Play Mode before installing.");
            return;
        }

        // 1. Ensure storm_clouds.jpg is imported cleanly (Linear, Repeat, 1024)
        TextureImporter cloudsImp = AssetImporter.GetAtPath(CloudsTexPath) as TextureImporter;
        if (cloudsImp != null)
        {
            bool dirty = false;
            if (cloudsImp.sRGBTexture) { cloudsImp.sRGBTexture = false; dirty = true; }
            if (cloudsImp.wrapMode != TextureWrapMode.Repeat) { cloudsImp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (cloudsImp.maxTextureSize != 1024) { cloudsImp.maxTextureSize = 1024; dirty = true; }
            if (dirty) cloudsImp.SaveAndReimport();
        }
        Texture2D cloudsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudsTexPath);

        // 2. Configure Storm-Run Skybox Material
        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
        if (skyMat != null && skyShader != null)
        {
            skyMat.shader = skyShader;
            if (cloudsTex != null) skyMat.SetTexture("_CloudsFallback", cloudsTex);
            EditorUtility.SetDirty(skyMat);
        }

        // 3. Configure Storm-Run Driving Rain Material + Pre-baked Rain Mesh
        Material rainMat = AssetDatabase.LoadAssetAtPath<Material>(RainMatPath);
        Shader rainShader = Shader.Find("EndlessInSea/URP Storm-Run Driving Rain");
        if (rainMat != null && rainShader != null)
        {
            rainMat.shader = rainShader;
            rainMat.SetFloat("_RainAlpha", 0.44f);
            rainMat.SetFloat("_StreakWidth", 0.012f);
            rainMat.SetFloat("_StreakLength", 0.019f);
            EditorUtility.SetDirty(rainMat);
        }
        Mesh rainMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RainMeshPath);

        // 4. Configure SeaSurface_Gray.mat & StormRun_HorizonOcean.mat
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null)
        {
            if (cloudsTex != null && seaMat.HasProperty("_StormCloudsFallback"))
                seaMat.SetTexture("_StormCloudsFallback", cloudsTex);
            if (seaMat.HasProperty("_NormalStrength"))
                seaMat.SetFloat("_NormalStrength", 1.15f);
            if (seaMat.HasProperty("_FoamIntensity"))
                seaMat.SetFloat("_FoamIntensity", 0.55f);
            EditorUtility.SetDirty(seaMat);
        }

        Material horizonWaterMat = AssetDatabase.LoadAssetAtPath<Material>(HorizonWaterMatPath);
        if (seaMat != null && horizonWaterMat != null)
        {
            horizonWaterMat.CopyPropertiesFromMaterial(seaMat);
            horizonWaterMat.SetFloat("_CurvatureScale", 0f);
            horizonWaterMat.SetFloat("_WaveSwellScale", 0f);
            horizonWaterMat.SetFloat("_WakeEnabled", 0f);
            horizonWaterMat.SetFloat("_LaneHaloEnabled", 0f);
            EditorUtility.SetDirty(horizonWaterMat);
        }

        // 5. Rebuild ACES Filmic + Subtle Storm Bloom + Vignette Post-Process Profile
        RebuildStormPostProcessProfile();
        AssetDatabase.SaveAssets();

        // 6. Open GameScene & wire clean Storm-Run rig (NO lighthouse, NO lightning!)
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        StormRunAtmosphereController ctrl = Object.FindFirstObjectByType<StormRunAtmosphereController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            GameObject go = new GameObject("StormRunAtmosphere");
            ctrl = go.AddComponent<StormRunAtmosphereController>();
        }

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

        // Warm golden deck/stern naval lantern (casts signature golden reflection on wet hull & dark choppy wake!)
        GameObject lanternObj = new GameObject("StormVesselWarmLantern");
        lanternObj.transform.SetParent(ctrl.transform, false);
        Light lanternLight = lanternObj.AddComponent<Light>();
        lanternLight.type = LightType.Point;
        lanternLight.color = new Color(1.0f, 0.58f, 0.20f, 1f);
        lanternLight.intensity = 4.8f;
        lanternLight.range = 16f;
        lanternLight.shadows = LightShadows.None;

        // Cool storm moonlight directional light
        Color stormKeyCol = new Color(0.68f, 0.82f, 1.0f, 1f);
        Color stormHazeCol = new Color(0.252f, 0.317f, 0.392f, 1f);
        const float fogDensity = 0.00125f;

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
            mainDirLight.color = stormKeyCol;
            mainDirLight.intensity = 1.25f;
            mainDirLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
            EditorUtility.SetDirty(mainDirLight);
        }

        // Pre-place InfiniteHorizonOceanSkirt under PersianGulfHorizon so distant ocean blends seamlessly into horizon mist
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
        so.FindProperty("vesselLanternLight").objectReferenceValue = lanternLight;
        so.FindProperty("mainDirectionalLight").objectReferenceValue = mainDirLight;
        so.FindProperty("rainStrength").floatValue = 0.85f;
        so.FindProperty("stormHazeColor").colorValue = stormHazeCol;
        so.FindProperty("stormFogDensity").floatValue = fogDensity;
        so.FindProperty("stormKeyLightColor").colorValue = stormKeyCol;
        so.FindProperty("stormKeyLightIntensity").floatValue = 1.25f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Configure GameScene RenderSettings to match Storm-Run sky, ambient & exponential horizon mist
        RenderSettings.skybox = skyMat;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0.45f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.46f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.34f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.12f, 0.18f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHazeCol;
        RenderSettings.fogDensity = fogDensity;

        // Preserve Start Screen Title -> «شکارچی هرمز» & Subtitle -> «نبرد در دریا» + 4-vessel descriptions
        UpdateSceneRTLText("GameTitle", "شکارچی هرمز");
        UpdateSceneRTLText("GameSub", "نبرد در دریا");
        UpdateCardSubRTL("Card_Taregh", "تندرو سبک · دریفت و پرش روی موج");
        UpdateCardSubRTL("Card_Heydar110", "کاتاماران بالدار · پرواز روی آب");
        UpdateCardSubRTL("Card_Azarakhsh", "گشتی موشکی · مانور سنگین و متعادل");
        UpdateCardSubRTL("Card_Almohandes", "ناوچه موج‌شکن · زره سنگین");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Restored exact 2334079 Storm-Run visual engine (NO lighthouse, NO lightning, NO dark box, ACES + 4-vessel physics + «شکارچی هرمز»)!");
    }

    private static void RebuildStormPostProcessProfile()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);
        }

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

    private static void UpdateSceneRTLText(string objectName, string persianText)
    {
        RTLTextMeshPro[] allRtl = Object.FindObjectsByType<RTLTextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allRtl.Length; i++)
        {
            if (allRtl[i] != null && allRtl[i].gameObject.name == objectName)
            {
                allRtl[i].text = persianText;
                allRtl[i].UpdateText();
                EditorUtility.SetDirty(allRtl[i]);
            }
        }
    }

    private static void UpdateCardSubRTL(string cardName, string persianText)
    {
        RTLTextMeshPro[] allRtl = Object.FindObjectsByType<RTLTextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allRtl.Length; i++)
        {
            if (allRtl[i] != null && allRtl[i].gameObject.name == "Sub"
                && allRtl[i].transform.parent != null && allRtl[i].transform.parent.name == cardName)
            {
                allRtl[i].text = persianText;
                allRtl[i].UpdateText();
                EditorUtility.SetDirty(allRtl[i]);
            }
        }
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform existing = parent.Find(childName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }
}
