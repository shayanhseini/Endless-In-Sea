using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Dual-Weather Atmosphere & Start Menu Toggle Installer for Hormuz Hunter (شکارچی هرمز):
/// - Wires BOTH Stormy (5102cb8 emerald-slate-teal ocean, smoky-silver clouds, visible rain)
///   AND SunnyDay (4K HDRI kloppenheim_06_puresky daylight sky, golden sunlight, high-contrast sapphire-turquoise sea)
///   on StormRunAtmosphereController for instant zero-lag live switching!
/// - Adds & wires the sleek Bottom-Left Weather Selector («طوفانی» | «روز آفتابی») right above StartButton in GameScene.unity.
/// - Preserves «شکارچی هرمز» / «نبرد در دریا» title, 4 distinct vessel hydrodynamics, and zero lighthouse/lightning/orange glow.
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string CloudsTexPath = "Assets/StormRun/Textures/storm_clouds.jpg";
    private const string SkyMatPath = "Assets/StormRun/Materials/StormRun_Skybox.mat";
    private const string RainMatPath = "Assets/StormRun/Materials/StormRun_DrivingRain.mat";
    private const string HorizonWaterMatPath = "Assets/StormRun/Materials/StormRun_HorizonOcean.mat";
    private const string RainMeshPath = "Assets/StormRun/StormRunDrivingRain.asset";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string SunnySkyMatPath = "Assets/PersianGulf/Materials/PG_RealisticSky_HDRI.mat";
    private const string SunnyCubePath = "Assets/Enviroment/Skybox/kloppenheim_06_puresky_4k.hdr";
    private const string PostProfilePath = "Assets/PersianGulf/PG_PostProcessProfile.asset";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    private const string SpriteFolder = "Assets/UI/SeaMinimal/Sprites";
    private const string FontFolder = "Assets/Font/NavalPersian";

    [MenuItem("Tools/Hormuz Hunter/Install Dual-Weather System (Stormy + Sunny Day)")]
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
        Material sunnySkyMat = AssetDatabase.LoadAssetAtPath<Material>(SunnySkyMatPath);
        Cubemap sunnyCube = AssetDatabase.LoadAssetAtPath<Cubemap>(SunnyCubePath);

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
            rainMat.SetFloat("_RainAlpha", 0.48f);
            rainMat.SetFloat("_StreakWidth", 0.012f);
            rainMat.SetFloat("_StreakLength", 0.019f);
            EditorUtility.SetDirty(rainMat);
        }
        Mesh rainMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RainMeshPath);

        // 4. Configure SeaSurface_Gray.mat & StormRun_HorizonOcean.mat for BOTH Stormy & SunnyDay!
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null)
        {
            if (cloudsTex != null && seaMat.HasProperty("_StormCloudsFallback"))
                seaMat.SetTexture("_StormCloudsFallback", cloudsTex);
            if (sunnyCube != null && seaMat.HasProperty("_SkyCube"))
            {
                seaMat.SetTexture("_SkyCube", sunnyCube);
                seaMat.EnableKeyword("_SKYCUBE");
            }
            seaMat.SetColor("_DeepColor", new Color(0.015f, 0.14f, 0.27f, 1f));
            seaMat.SetColor("_MidColor", new Color(0.04f, 0.34f, 0.50f, 1f));
            seaMat.SetColor("_SSSColor", new Color(0.10f, 0.72f, 0.76f, 1f));
            seaMat.SetColor("_SkyZenithColor", new Color(0.26f, 0.54f, 0.84f, 1f));
            seaMat.SetColor("_SkyHorizonColor", new Color(0.76f, 0.84f, 0.92f, 1f));
            seaMat.SetFloat("_NormalStrength", 1.15f);
            seaMat.SetFloat("_SpecularStrength", 2.4f);
            seaMat.SetFloat("_FoamIntensity", 0.55f);
            EditorUtility.SetDirty(seaMat);
        }

        Material horizonWaterMat = AssetDatabase.LoadAssetAtPath<Material>(HorizonWaterMatPath);
        if (seaMat != null && horizonWaterMat != null)
        {
            horizonWaterMat.CopyPropertiesFromMaterial(seaMat);
            horizonWaterMat.EnableKeyword("_SKYCUBE");
            horizonWaterMat.SetFloat("_CurvatureScale", 0f);
            horizonWaterMat.SetFloat("_WaveSwellScale", 0f);
            horizonWaterMat.SetFloat("_WakeEnabled", 0f);
            horizonWaterMat.SetFloat("_LaneHaloEnabled", 0f);
            EditorUtility.SetDirty(horizonWaterMat);
        }

        // 5. Clean subtle Bloom-only Post-Process Profile (works seamlessly for BOTH Stormy & SunnyDay!)
        RebuildCleanPostProcessProfile();
        AssetDatabase.SaveAssets();

        // 6. Open GameScene & wire Dual-Weather Atmosphere Rig (defaults to Stormy in Edit Mode)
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

        Color stormKeyCol = new Color(0.84f, 0.90f, 0.98f, 1f);
        Color stormHazeCol = new Color(0.538f, 0.598f, 0.656f, 1f);
        const float fogDensity = 0.00135f;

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
            mainDirLight.intensity = 1.75f;
            mainDirLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
            EditorUtility.SetDirty(mainDirLight);
        }

        Transform skirtTf = null;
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
            skirtTf = skirt.transform;
        }

        // Wire ALL Stormy + SunnyDay serialized fields on StormRunAtmosphereController
        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("currentWeatherMode").enumValueIndex = (int)SeaWeatherMode.Stormy;
        so.FindProperty("stormEnabled").boolValue = true;
        so.FindProperty("stormCloudsTexture").objectReferenceValue = cloudsTex;
        so.FindProperty("stormSkyboxMaterial").objectReferenceValue = skyMat;
        so.FindProperty("stormRainMaterial").objectReferenceValue = rainMat;
        so.FindProperty("prebakedRainMesh").objectReferenceValue = rainMesh;
        so.FindProperty("sunnySkyboxMaterial").objectReferenceValue = sunnySkyMat;
        so.FindProperty("sunnyReflectionCubemap").objectReferenceValue = sunnyCube;
        so.FindProperty("seaWaterMaterial").objectReferenceValue = seaMat;
        so.FindProperty("horizonWaterMaterial").objectReferenceValue = horizonWaterMat;
        so.FindProperty("rainObjectTransform").objectReferenceValue = rainObj.transform;
        so.FindProperty("horizonOceanSkirtTransform").objectReferenceValue = skirtTf;
        so.FindProperty("mainDirectionalLight").objectReferenceValue = mainDirLight;
        so.FindProperty("rainStrength").floatValue = 0.85f;
        so.FindProperty("stormHazeColor").colorValue = stormHazeCol;
        so.FindProperty("stormFogDensity").floatValue = fogDensity;
        so.FindProperty("stormKeyLightColor").colorValue = stormKeyCol;
        so.FindProperty("stormKeyLightIntensity").floatValue = 1.75f;
        so.FindProperty("sunnyFogColor").colorValue = new Color(0.75f, 0.83f, 0.90f, 1f);
        so.FindProperty("sunnyFogStart").floatValue = 420f;
        so.FindProperty("sunnyFogEnd").floatValue = 2100f;
        so.FindProperty("sunnyKeyLightColor").colorValue = new Color(1.0f, 0.97f, 0.91f, 1f);
        so.FindProperty("sunnyKeyLightIntensity").floatValue = 2.05f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Default RenderSettings to Stormy so Edit Mode matches our current look cleanly
        RenderSettings.skybox = skyMat;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0.72f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.58f, 0.68f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.45f, 0.54f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.24f, 0.30f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHazeCol;
        RenderSettings.fogDensity = fogDensity;

        // 7. Build & Wire Weather Selector UI directly on StartPanel in GameScene.unity!
        InstallWeatherSelectorUIInScene();

        // 8. Preserve Start Screen Title -> «شکارچی هرمز» & Subtitle -> «نبرد در دریا» + 4-vessel descriptions
        UpdateSceneRTLText("GameTitle", "شکارچی هرمز");
        UpdateSceneRTLText("GameSub", "نبرد در دریا");
        UpdateCardSubRTL("Card_Taregh", "تندرو سبک · دریفت و پرش روی موج");
        UpdateCardSubRTL("Card_Heydar110", "کاتاماران بالدار · پرواز روی آب");
        UpdateCardSubRTL("Card_Azarakhsh", "گشتی موشکی · مانور سنگین و متعادل");
        UpdateCardSubRTL("Card_Almohandes", "ناوچه موج‌شکن · زره سنگین");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Installed Dual-Weather System (Stormy + Sunny Day) & wired Start Menu Weather Toggle!");
    }

    private static void InstallWeatherSelectorUIInScene()
    {
        SeaUIController uiCtrl = Object.FindFirstObjectByType<SeaUIController>(FindObjectsInactive.Include);
        if (uiCtrl == null)
        {
            Debug.LogWarning("[StormRunInstaller] SeaUIController not found in scene; skipping Weather UI install.");
            return;
        }

        SerializedObject uiSo = new SerializedObject(uiCtrl);
        GameObject startPanel = uiSo.FindProperty("startPanel")?.objectReferenceValue as GameObject;
        if (startPanel == null)
        {
            Transform found = uiCtrl.transform.Find("StartPanel");
            if (found != null) startPanel = found.gameObject;
        }
        if (startPanel == null)
        {
            Debug.LogWarning("[StormRunInstaller] StartPanel not found; skipping Weather UI install.");
            return;
        }

        DestroyChildIfExists(startPanel.transform, "WeatherSelectorGroup");

        Sprite sprSegmentRail = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/SegmentedRail_Glass.png");
        Sprite sprSegmentPill = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/SegmentPill_Active.png");
        Sprite sprDot = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/ProgressDot.png");
        TMP_FontAsset fontExtraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/Vazirmatn-ExtraBold SDF.asset");
        if (fontExtraBold == null)
            fontExtraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/Vazirmatn-Bold SDF.asset");

        Color IceCyan = new Color(0.24f, 0.80f, 0.98f, 1f);
        Color SignalYellow = new Color(0.97f, 0.79f, 0.19f, 1f);
        Color DarkSlateInk = new Color(0.07f, 0.13f, 0.19f, 1f);
        Color SoftWhite = new Color(0.90f, 0.94f, 0.98f, 0.92f);

        GameObject weatherGroup = new GameObject("WeatherSelectorGroup", typeof(RectTransform));
        weatherGroup.transform.SetParent(startPanel.transform, false);
        weatherGroup.layer = startPanel.layer;
        RectTransform wrt = weatherGroup.GetComponent<RectTransform>();
        wrt.anchorMin = wrt.anchorMax = wrt.pivot = new Vector2(0f, 0f);
        wrt.anchoredPosition = new Vector2(32f, 156f);
        wrt.sizeDelta = new Vector2(336f, 80f);

        // Glowing cyan indicator pip + Persian caption above the rail
        CreateUiSprite("WeatherPip", weatherGroup.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-8f, -12f), new Vector2(8f, 8f), sprDot, IceCyan, Image.Type.Simple);
        CreateUiRTLText(weatherGroup.transform, "WeatherCaption", "شرایط آب و هوایی", fontExtraBold, 16f,
            new Vector2(-12f, 28f), new Vector2(300f, 24f), SoftWhite, TextAlignmentOptions.Right);

        // Frosted marine glass segmented rail (matches DifficultyRail design language 100%)
        GameObject railObj = CreateUiSprite("WeatherRail", weatherGroup.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(336f, 48f), sprSegmentRail, Color.white, Image.Type.Sliced);

        CreateWeatherPill(railObj.transform, "Weather_Stormy", "طوفانی", fontExtraBold, 18.5f,
            new Vector2(81f, 0f), new Vector2(160f, 38f), sprSegmentPill, SignalYellow, DarkSlateInk,
            out Button stormyBtn, out Image stormyBg, out TMP_Text stormyLbl);

        CreateWeatherPill(railObj.transform, "Weather_Sunny", "روز آفتابی", fontExtraBold, 18.5f,
            new Vector2(-81f, 0f), new Vector2(160f, 38f), sprSegmentPill, new Color(1f, 1f, 1f, 0.01f), SoftWhite,
            out Button sunnyBtn, out Image sunnyBg, out TMP_Text sunnyLbl);

        uiSo.FindProperty("weatherStormyButton").objectReferenceValue = stormyBtn;
        uiSo.FindProperty("weatherSunnyButton").objectReferenceValue = sunnyBtn;
        uiSo.FindProperty("weatherStormyBg").objectReferenceValue = stormyBg;
        uiSo.FindProperty("weatherSunnyBg").objectReferenceValue = sunnyBg;
        uiSo.FindProperty("weatherStormyLabel").objectReferenceValue = stormyLbl;
        uiSo.FindProperty("weatherSunnyLabel").objectReferenceValue = sunnyLbl;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(uiCtrl);
    }

    private static GameObject CreateUiSprite(
        string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, Sprite sprite, Color color, Image.Type type)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.type = type;
        img.color = color;
        img.raycastTarget = false;
        return obj;
    }

    private static TMP_Text CreateUiRTLText(
        Transform parent, string name, string text, TMP_FontAsset font, float size,
        Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        RTLTextMeshPro tmp = obj.GetComponent<RTLTextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.Farsi = true;
        tmp.PreserveNumbers = false;
        tmp.FixTags = true;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        tmp.UpdateText();
        return tmp;
    }

    private static void CreateWeatherPill(
        Transform parent, string name, string labelText, TMP_FontAsset font, float fontSize,
        Vector2 pos, Vector2 size, Sprite bgSprite, Color bgColor, Color textColor,
        out Button button, out Image bg, out TMP_Text label)
    {
        GameObject obj = CreateUiSprite(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, size, bgSprite, bgColor, Image.Type.Sliced);
        bg = obj.GetComponent<Image>();
        bg.raycastTarget = true;
        button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        label = CreateUiRTLText(obj.transform, "Label", labelText, font, fontSize,
            Vector2.zero, size - new Vector2(8f, 4f), textColor, TextAlignmentOptions.Center);
    }

    private static void RebuildCleanPostProcessProfile()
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

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.15f);
        bloom.intensity.Override(0.20f);
        bloom.scatter.Override(0.55f);
        bloom.tint.Override(new Color(0.88f, 0.95f, 1.0f, 1f));
        AssetDatabase.AddObjectToAsset(bloom, profile);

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
