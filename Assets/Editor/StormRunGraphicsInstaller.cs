using RTLTMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Vibrant Daylight Coastal-Squall Sky, Water, Lighting & Title Installer for GameScene.unity:
/// - Bright, lively Persian Gulf azure sky with sculpted sunlit rain clouds + driving rain (TV-ready colors!)
/// - Vivid sapphire-turquoise Persian Gulf sea with 5-band ocean swells & crisp PBR vessel lighting
/// - Updates start screen game title to «شکارچی هرمز» with subtitle «نبرد در دریا»
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string CloudsTexPath = "Assets/StormRun/Textures/storm_clouds.jpg";
    private const string SkyMatPath = "Assets/StormRun/Materials/StormRun_Skybox.mat";
    private const string RainMatPath = "Assets/StormRun/Materials/StormRun_DrivingRain.mat";
    private const string RainMeshPath = "Assets/StormRun/StormRunDrivingRain.asset";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string OriginalSkyCubePath = "Assets/Enviroment/Skybox/kloppenheim_06_puresky_4k.hdr";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Storm-Run/Install Storm Sky & Driving Rain Only")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[StormRunInstaller] Exit Play Mode before installing.");
            return;
        }

        Texture2D cloudsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudsTexPath);

        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
        if (skyMat != null && skyShader != null)
        {
            skyMat.shader = skyShader;
            if (cloudsTex != null) skyMat.SetTexture("_CloudsFallback", cloudsTex);
            EditorUtility.SetDirty(skyMat);
        }

        Material rainMat = AssetDatabase.LoadAssetAtPath<Material>(RainMatPath);
        Shader rainShader = Shader.Find("EndlessInSea/URP Storm-Run Driving Rain");
        if (rainMat != null && rainShader != null)
        {
            rainMat.shader = rainShader;
            rainMat.SetFloat("_RainAlpha", 0.34f);
            rainMat.SetFloat("_StreakWidth", 0.011f);
            rainMat.SetFloat("_StreakLength", 0.018f);
            EditorUtility.SetDirty(rainMat);
        }

        Mesh rainMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RainMeshPath);
        Cubemap origCube = AssetDatabase.LoadAssetAtPath<Cubemap>(OriginalSkyCubePath);

        // Rich, vibrant Persian Gulf sapphire-turquoise palette for TV & exhibition clarity!
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null && seaMat.HasProperty("_StormCloudsFallback"))
        {
            if (cloudsTex != null) seaMat.SetTexture("_StormCloudsFallback", cloudsTex);
            seaMat.SetColor("_DeepColor", new Color(0.022f, 0.21f, 0.43f, 1f));
            seaMat.SetColor("_MidColor", new Color(0.055f, 0.45f, 0.68f, 1f));
            seaMat.SetColor("_SSSColor", new Color(0.14f, 0.82f, 0.85f, 1f));
            seaMat.SetColor("_SkyZenithColor", new Color(0.22f, 0.56f, 0.88f, 1f));
            seaMat.SetColor("_SkyHorizonColor", new Color(0.66f, 0.86f, 0.96f, 1f));
            seaMat.SetFloat("_NormalStrength", 1.15f);
            seaMat.SetFloat("_SpecularStrength", 2.4f);
            seaMat.SetFloat("_FoamIntensity", 0.54f);
            EditorUtility.SetDirty(seaMat);
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        StormRunAtmosphereController ctrl = Object.FindFirstObjectByType<StormRunAtmosphereController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            GameObject go = new GameObject("StormRunAtmosphere");
            ctrl = go.AddComponent<StormRunAtmosphereController>();
        }

        DestroyChildIfExists(ctrl.transform, "StormRunLighthouse");
        DestroyChildIfExists(ctrl.transform, "StormVesselWarmLantern");
        DestroyChildIfExists(ctrl.transform, "StormRunDrivingRain");

        PersianGulfHorizonManager horiz = Object.FindFirstObjectByType<PersianGulfHorizonManager>(FindObjectsInactive.Include);
        if (horiz != null)
            DestroyChildIfExists(horiz.transform, "InfiniteHorizonOceanSkirt");

        // Re-create clean single-draw-call Driving Rain child using pre-baked mesh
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

        // Bright warm-daylight coastal DirectionalLight so warships, sea & flags pop vividly on TV
        Color sunCol = new Color(1.0f, 0.97f, 0.92f, 1f);
        Color horizonBlue = new Color(0.56f, 0.78f, 0.93f, 1f);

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
            mainDirLight.color = sunCol;
            mainDirLight.intensity = 2.25f;
            EditorUtility.SetDirty(mainDirLight);
        }

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("stormEnabled").boolValue = true;
        so.FindProperty("stormCloudsTexture").objectReferenceValue = cloudsTex;
        so.FindProperty("stormSkyboxMaterial").objectReferenceValue = skyMat;
        so.FindProperty("rainObjectTransform").objectReferenceValue = rainObj.transform;
        so.FindProperty("mainDirectionalLight").objectReferenceValue = mainDirLight;
        so.FindProperty("rainStrength").floatValue = 0.72f;
        so.FindProperty("horizonEdgeColor").colorValue = horizonBlue;
        so.FindProperty("fogStartDistance").floatValue = 1250f;
        so.FindProperty("fogEndDistance").floatValue = 2750f;
        so.FindProperty("baseLightIntensity").floatValue = 2.25f;
        SerializedProperty sunColProp = so.FindProperty("daylightSunColor");
        if (sunColProp != null) sunColProp.colorValue = sunCol;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Bright vibrant daytime maritime reflections, trilight ambient & crisp horizon-only fog
        RenderSettings.skybox = skyMat;
        if (origCube != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = origCube;
            RenderSettings.reflectionIntensity = 1.05f;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.76f, 0.94f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.64f, 0.78f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.36f, 0.46f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = horizonBlue;
        RenderSettings.fogStartDistance = 1250f;
        RenderSettings.fogEndDistance = 2750f;

        // Update Start Screen Title -> «شکارچی هرمز» & Subtitle -> «نبرد در دریا» + updated vessel subtitles
        UpdateSceneRTLText("GameTitle", "شکارچی هرمز");
        UpdateSceneRTLText("GameSub", "نبرد در دریا");
        UpdateCardSubRTL("Card_Taregh", "تندرو سبک · دریفت و پرش روی موج");
        UpdateCardSubRTL("Card_Heydar110", "کاتاماران بالدار · پرواز روی آب");
        UpdateCardSubRTL("Card_Azarakhsh", "گشتی موشکی · مانور سنگین و متعادل");
        UpdateCardSubRTL("Card_Almohandes", "ناوچه موج‌شکن · زره سنگین");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Applied vibrant daytime Persian Gulf sky/sea/lighting & updated title to «شکارچی هرمز»!");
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
