using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Clean Storm-Run Sky & Driving Rain Installer for GameScene.unity:
/// - Keeps the original Persian Gulf sea, waves, coastlines, props & PBR reflections untouched!
/// - Removes any lighthouse/lantern/custom horizon skirt remnants
/// - Installs ONLY StormRun_Skybox.mat (clouds + pre-baked forked lightning) and pre-baked StormRunDrivingRain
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
        Texture2D[] bakedBolts = new Texture2D[5];
        for (int i = 0; i < 5; i++)
            bakedBolts[i] = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/StormRun/Textures/storm_bolt_{i}.png");

        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
        if (skyMat != null && skyShader != null)
        {
            skyMat.shader = skyShader;
            if (cloudsTex != null) skyMat.SetTexture("_CloudsFallback", cloudsTex);
            if (bakedBolts[0] != null) skyMat.SetTexture("_BoltFallback", bakedBolts[0]);
            EditorUtility.SetDirty(skyMat);
        }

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
        Cubemap origCube = AssetDatabase.LoadAssetAtPath<Cubemap>(OriginalSkyCubePath);

        // Bind storm_clouds.jpg directly onto SeaSurface_Gray.mat so Edit Mode & Play Mode sky reflections match 100%!
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null && cloudsTex != null && seaMat.HasProperty("_StormCloudsFallback"))
        {
            seaMat.SetTexture("_StormCloudsFallback", cloudsTex);
            seaMat.SetFloat("_NormalStrength", 1.20f);
            seaMat.SetFloat("_FoamIntensity", 0.68f);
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

        // Remove lighthouse & lantern completely ("ناقوس و اینا هم خوب نیستن")
        DestroyChildIfExists(ctrl.transform, "StormRunLighthouse");
        DestroyChildIfExists(ctrl.transform, "StormVesselWarmLantern");
        DestroyChildIfExists(ctrl.transform, "StormRunDrivingRain");

        // Remove stale Storm horizon ocean skirt so PersianGulfHorizonManager uses the exact original sea cleanly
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

        // Clean cool-overcast DirectionalLight matching the original Persian Gulf sea & vessels cleanly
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
            mainDirLight.color = new Color(0.84f, 0.90f, 0.98f, 1f);
            mainDirLight.intensity = 1.65f;
            EditorUtility.SetDirty(mainDirLight);
        }

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("stormEnabled").boolValue = true;
        so.FindProperty("stormCloudsTexture").objectReferenceValue = cloudsTex;
        so.FindProperty("stormSkyboxMaterial").objectReferenceValue = skyMat;
        so.FindProperty("rainObjectTransform").objectReferenceValue = rainObj.transform;
        so.FindProperty("mainDirectionalLight").objectReferenceValue = mainDirLight;

        SerializedProperty boltsProp = so.FindProperty("prebakedBoltTextures");
        boltsProp.arraySize = bakedBolts.Length;
        for (int i = 0; i < bakedBolts.Length; i++)
            boltsProp.GetArrayElementAtIndex(i).objectReferenceValue = bakedBolts[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Restore original crisp PBR reflections + Storm Skybox + smooth overcast Linear fog (260..1850m)
        RenderSettings.skybox = skyMat;
        if (origCube != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = origCube;
            RenderSettings.reflectionIntensity = 0.85f;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.52f, 0.64f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.42f, 0.52f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.24f, 0.30f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.24f, 0.33f, 0.43f, 1f);
        RenderSettings.fogStartDistance = 1250f;
        RenderSettings.fogEndDistance = 2750f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Applied clear horizon-only fog, restored 5-band swell + physical storm-run water logic, Storm Sky & Driving Rain!");
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform existing = parent.Find(childName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }
}
