using RTLTMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Restores the photorealistic 4K HDRI Persian Gulf daylight sky, crisp golden sunlight,
/// high-contrast sapphire-turquoise water material (paired with 5-band 3D ocean swells),
/// removes StormRun sky/rain objects, and preserves the «شکارچی هرمز» / «نبرد در دریا» title & 4-vessel cards.
/// </summary>
public static class StormRunGraphicsInstaller
{
    private const string HdriSkyMatPath = "Assets/PersianGulf/Materials/PG_RealisticSky_HDRI.mat";
    private const string OriginalSkyCubePath = "Assets/Enviroment/Skybox/kloppenheim_06_puresky_4k.hdr";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Hormuz Hunter/Restore Photorealistic 4K HDRI Persian Gulf Daylight")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[HormuzVisuals] Exit Play Mode before applying.");
            return;
        }

        Material hdriSkyMat = AssetDatabase.LoadAssetAtPath<Material>(HdriSkyMatPath);
        Cubemap origCube = AssetDatabase.LoadAssetAtPath<Cubemap>(OriginalSkyCubePath);

        // Restore Image 2's exact high-contrast photorealistic Persian Gulf sapphire-turquoise water material
        Material seaMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (seaMat != null)
        {
            seaMat.EnableKeyword("_SKYCUBE");
            if (origCube != null && seaMat.HasProperty("_SkyCube"))
                seaMat.SetTexture("_SkyCube", origCube);
            seaMat.SetColor("_DeepColor", new Color(0.015f, 0.14f, 0.27f, 1f));
            seaMat.SetColor("_MidColor", new Color(0.04f, 0.34f, 0.50f, 1f));
            seaMat.SetColor("_SSSColor", new Color(0.10f, 0.72f, 0.76f, 1f));
            seaMat.SetColor("_SkyZenithColor", new Color(0.26f, 0.54f, 0.84f, 1f));
            seaMat.SetColor("_SkyHorizonColor", new Color(0.76f, 0.84f, 0.92f, 1f));
            seaMat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 1f));
            seaMat.SetFloat("_NormalStrength", 1.35f);
            seaMat.SetFloat("_SpecularStrength", 2.8f);
            seaMat.SetFloat("_FoamCrestThreshold", 0.74f);
            seaMat.SetFloat("_FoamIntensity", 0.55f);
            EditorUtility.SetDirty(seaMat);
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Remove any leftover StormRunAtmosphere object cleanly from GameScene
        GameObject leftoverStorm = GameObject.Find("StormRunAtmosphere");
        if (leftoverStorm != null)
            Object.DestroyImmediate(leftoverStorm);

        // Restore exact Image 2 crisp golden Persian Gulf sunlight
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < allLights.Length; i++)
        {
            if (allLights[i] != null && allLights[i].type == LightType.Directional && allLights[i].gameObject.activeInHierarchy)
            {
                allLights[i].useColorTemperature = false;
                allLights[i].color = new Color(1.0f, 0.97f, 0.91f, 1f);
                allLights[i].intensity = 2.05f;
                EditorUtility.SetDirty(allLights[i]);
                break;
            }
        }

        // Restore Image 2's exact 4K HDRI Skybox, PBR reflection cubemap, Trilight ambient & clean horizon fog
        if (hdriSkyMat != null)
            RenderSettings.skybox = hdriSkyMat;

        if (origCube != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = origCube;
            RenderSettings.reflectionIntensity = 1.15f;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.96f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.82f, 0.89f, 0.95f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.50f, 0.60f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.83f, 0.90f, 1f);
        RenderSettings.fogStartDistance = 420f;
        RenderSettings.fogEndDistance = 2100f;

        Shader.SetGlobalFloat("_StormMode", 0f);
        Shader.SetGlobalFloat("_StormRainStrength", 0f);

        // Ensure Start Screen Title -> «شکارچی هرمز» & Subtitle -> «نبرد در دریا» + 4-vessel descriptions stay intact
        UpdateSceneRTLText("GameTitle", "شکارچی هرمز");
        UpdateSceneRTLText("GameSub", "نبرد در دریا");
        UpdateCardSubRTL("Card_Taregh", "تندرو سبک · دریفت و پرش روی موج");
        UpdateCardSubRTL("Card_Heydar110", "کاتاماران بالدار · پرواز روی آب");
        UpdateCardSubRTL("Card_Azarakhsh", "گشتی موشکی · مانور سنگین و متعادل");
        UpdateCardSubRTL("Card_Almohandes", "ناوچه موج‌شکن · زره سنگین");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[HormuzVisuals] Restored 4K HDRI Persian Gulf daylight sky, high-contrast water + 5-band 3D swells, and preserved «شکارچی هرمز»!");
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
}
