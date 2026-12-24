using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Installs & serializes the Storm-Run Visual Engine (from StarKnightt/storm-run) into GameScene.unity:
/// - Configures storm_clouds.jpg & storm_rock.jpg TextureImporters (Repeat wrap, WebGL-friendly size)
/// - Creates & saves StormRun_Skybox.mat and StormRun_DrivingRain.mat so WebGL never strips the shaders
/// - Attaches StormRunAtmosphereController to GameScene with serialized references & sets storm Skybox/fog defaults
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string CloudsTexPath = "Assets/StormRun/Textures/storm_clouds.jpg";
    private const string RockTexPath = "Assets/StormRun/Textures/storm_rock.jpg";
    private const string SkyMatPath = "Assets/StormRun/Materials/StormRun_Skybox.mat";
    private const string RainMatPath = "Assets/StormRun/Materials/StormRun_DrivingRain.mat";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Storm-Run/Install Storm-Run Visual Engine in GameScene")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[StormRunInstaller] Exit Play Mode before installing.");
            return;
        }

        EnsureFolder("Assets/StormRun");
        EnsureFolder("Assets/StormRun/Materials");

        // 1. Configure Storm-Run textures for seamless sky/water tiling & crisp WebGL size
        ConfigureTexture(CloudsTexPath, maxSize: 1024, srgb: false);
        ConfigureTexture(RockTexPath, maxSize: 1024, srgb: true);
        AssetDatabase.ImportAsset(CloudsTexPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(RockTexPath, ImportAssetOptions.ForceUpdate);

        Texture2D cloudsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudsTexPath);

        // 2. Create/Update Storm-Run Skybox Material
        Shader skyShader = Shader.Find("EndlessInSea/URP Storm-Run Skybox");
        if (skyShader == null)
        {
            Debug.LogError("[StormRunInstaller] Missing shader: EndlessInSea/URP Storm-Run Skybox");
            return;
        }

        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        if (skyMat == null)
        {
            skyMat = new Material(skyShader);
            AssetDatabase.CreateAsset(skyMat, SkyMatPath);
        }
        else
        {
            skyMat.shader = skyShader;
        }
        if (cloudsTex != null)
            skyMat.SetTexture("_CloudsFallback", cloudsTex);
        EditorUtility.SetDirty(skyMat);

        // 3. Create/Update Storm-Run Driving Rain Material
        Shader rainShader = Shader.Find("EndlessInSea/URP Storm-Run Driving Rain");
        if (rainShader == null)
        {
            Debug.LogError("[StormRunInstaller] Missing shader: EndlessInSea/URP Storm-Run Driving Rain");
            return;
        }

        Material rainMat = AssetDatabase.LoadAssetAtPath<Material>(RainMatPath);
        if (rainMat == null)
        {
            rainMat = new Material(rainShader);
            AssetDatabase.CreateAsset(rainMat, RainMatPath);
        }
        else
        {
            rainMat.shader = rainShader;
        }
        rainMat.SetFloat("_RainAlpha", 0.54f);
        rainMat.SetFloat("_StreakWidth", 0.015f);
        rainMat.SetFloat("_StreakLength", 0.022f);
        EditorUtility.SetDirty(rainMat);

        AssetDatabase.SaveAssets();

        // 4. Open GameScene & wire StormRunAtmosphereController + Scene RenderSettings
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        StormRunAtmosphereController ctrl = Object.FindFirstObjectByType<StormRunAtmosphereController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            GameObject go = new GameObject("StormRunAtmosphere");
            ctrl = go.AddComponent<StormRunAtmosphereController>();
        }

        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("stormEnabled").boolValue = true;
        so.FindProperty("stormCloudsTexture").objectReferenceValue = cloudsTex;
        so.FindProperty("stormSkyboxMaterial").objectReferenceValue = skyMat;
        so.FindProperty("stormRainMaterial").objectReferenceValue = rainMat;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        // Apply Storm Skybox & mood lighting defaults directly to GameScene RenderSettings so Scene View matches!
        RenderSettings.skybox = skyMat;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.45f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.33f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.14f, 0.19f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.252f, 0.317f, 0.392f, 1f);
        RenderSettings.fogDensity = 0.00175f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[StormRunInstaller] Successfully installed Storm-Run Visual Engine into GameScene!");
    }

    private static void ConfigureTexture(string path, int maxSize, bool srgb)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.wrapMode = TextureWrapMode.Repeat;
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
