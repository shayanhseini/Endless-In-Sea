using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Converts the copied flying drone project into "Endless In Sea" greyscale prototype:
/// - Builds curated greyscale URP materials + procedural ocean wave/grid texture
/// - Rebuilds all game prefabs (Obstacle, Shield, Speed, Coin, Missile, Patriot, Chunk) in pure greyscale at water level
/// - Rebuilds GameScene player with selectable greyscale USV (شهپاد) and Speedboat (قایق تندرو)
/// - Adds Vessel Selection UI on Start Panel
/// - Removes all extra/legacy 3D models, desert/snow/drone/fighter assets cleanly
/// </summary>
public static class SeaConversionBuilder
{
    private const string GreyscaleFolder = "Assets/GreyscaleSea";
    private const string MatFolder = "Assets/GreyscaleSea/Materials";
    private const string TexFolder = "Assets/GreyscaleSea/Textures";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ReportPath = "Temp/sea_conversion_report.txt";

    private const float SeaLevelY = -3f;
    private const float ChunkRootY = -1.3f;
    private const float ChunkWaterLocalY = SeaLevelY - ChunkRootY; // -1.7f => world Y = -3.0f
    private const float ChunkLength = 200f;

    private static Material matSeaSurface;
    private static Material matHullDark;
    private static Material matHullMid;
    private static Material matHullLight;
    private static Material matAccentBright;
    private static Material matHazardBlack;
    private static Material matShieldGlass;
    private static Material matWakeTrail;
    private static Material matGreyscaleSkybox;

    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Convert Project To Sea Greybox")]
    public static void ConvertProjectToSeaGreybox()
    {
        report = new StringBuilder();
        Log("Starting Endless In Sea Greyscale Conversion...");

        try
        {
            EnsureFolders();
            CreateGreyscaleMaterials();
            RebuildGamePrefabs();
            RebuildGameScene();
            DeleteExtraLegacyAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Log("SUCCESS: Endless In Sea conversion completed cleanly!");
        }
        catch (Exception ex)
        {
            Log($"ERROR: {ex.Message}\n{ex.StackTrace}");
            Debug.LogException(ex);
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, report.ToString());
        }
    }

    private static void Log(string msg)
    {
        report?.AppendLine(msg);
        Debug.Log("[SeaConversion] " + msg);
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "GreyscaleSea");
        CreateFolderIfMissing(GreyscaleFolder, "Materials");
        CreateFolderIfMissing(GreyscaleFolder, "Textures");
        CreateFolderIfMissing("Assets", "Prefabs");
        CreateFolderIfMissing("Assets/Prefabs", "Game");
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        string full = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, name);
    }

    // =========================================================================
    // 1. Greyscale Materials & Procedural Wave Grid Texture
    // =========================================================================

    private static void CreateGreyscaleMaterials()
    {
        Texture2D seaTex = CreateOrLoadSeaWaveTexture();
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

        matSeaSurface = CreateOrUpdateLitMat(
            $"{MatFolder}/SeaSurface_Gray.mat",
            litShader,
            new Color(0.32f, 0.34f, 0.37f, 1f),
            0.05f,
            0.55f,
            seaTex,
            new Vector2(20f, 22f)
        );

        matHullDark = CreateOrUpdateLitMat(
            $"{MatFolder}/HullDark_Gray.mat",
            litShader,
            new Color(0.16f, 0.17f, 0.19f, 1f),
            0.22f,
            0.48f
        );

        matHullMid = CreateOrUpdateLitMat(
            $"{MatFolder}/HullMid_Gray.mat",
            litShader,
            new Color(0.40f, 0.42f, 0.45f, 1f),
            0.20f,
            0.50f
        );

        matHullLight = CreateOrUpdateLitMat(
            $"{MatFolder}/HullLight_Gray.mat",
            litShader,
            new Color(0.74f, 0.76f, 0.79f, 1f),
            0.12f,
            0.58f
        );

        matAccentBright = CreateOrUpdateLitMat(
            $"{MatFolder}/AccentBright_Gray.mat",
            litShader,
            new Color(0.92f, 0.93f, 0.95f, 1f),
            0.08f,
            0.65f
        );

        matHazardBlack = CreateOrUpdateLitMat(
            $"{MatFolder}/HazardBlack_Gray.mat",
            litShader,
            new Color(0.09f, 0.10f, 0.11f, 1f),
            0.30f,
            0.35f
        );

        matShieldGlass = CreateOrUpdateTransparentMat(
            $"{MatFolder}/ShieldGlass_Gray.mat",
            litShader,
            new Color(0.86f, 0.88f, 0.90f, 0.28f)
        );

        matWakeTrail = CreateOrUpdateWakeMat(
            $"{MatFolder}/WakeTrail_Gray.mat",
            Shader.Find("Sprites/Default") ?? unlitShader
        );

        matGreyscaleSkybox = CreateOrUpdateSkyboxMat($"{MatFolder}/GreyscaleSkybox.mat");

        Log("Created greyscale URP materials and procedural sea surface texture.");
    }

    private static Texture2D CreateOrLoadSeaWaveTexture()
    {
        string texPath = $"{TexFolder}/SeaWaveGrid_Gray.png";
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                // Seamless multi-frequency greyscale wave ripples
                float w1 = Mathf.Sin((v * 2f + u * 0.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float w2 = Mathf.Sin((v * 5f - u * 2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float w3 = Mathf.Sin((u * 4f + v * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float ripple = w1 * 0.45f + w2 * 0.35f + w3 * 0.20f;

                // Subtle greyscale prototype grid line for crisp speed perception
                bool gridLine = (x < 3 || y < 3);
                float val = Mathf.Lerp(0.46f, 0.80f, ripple);
                if (gridLine) val = Mathf.Min(1f, val + 0.14f);

                pixels[y * size + x] = new Color(val, val, val, 1f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        byte[] png = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        File.WriteAllBytes(texPath, png);

        AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
    }

    private static Material CreateOrUpdateLitMat(
        string path,
        Shader shader,
        Color color,
        float metallic,
        float smoothness,
        Texture2D mainTex = null,
        Vector2? tiling = null)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (mainTex != null)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", mainTex);
                if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", mainTex);
                if (tiling.HasValue) mat.SetTextureScale("_MainTex", tiling.Value);
            }
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateTransparentMat(string path, Shader shader, Color color)
    {
        Material mat = CreateOrUpdateLitMat(path, shader, color, 0f, 0.85f);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // URP Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateWakeMat(string path, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.92f, 0.94f, 0.96f, 0.72f));
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.96f, 0.72f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateSkyboxMat(string path)
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader == null) skyShader = Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(skyShader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = skyShader;
        }

        if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", 0.025f);
        if (mat.HasProperty("_SunSizeConvergence")) mat.SetFloat("_SunSizeConvergence", 6f);
        if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 0.45f);
        if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", new Color(0.58f, 0.60f, 0.63f, 1f));
        if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", new Color(0.32f, 0.34f, 0.37f, 1f));
        if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // 2. Rebuild All Game Prefabs in Greyscale
    // =========================================================================

    private static void RebuildGamePrefabs()
    {
        GameObject obstaclePrefab = BuildObstaclePrefab("Assets/Prefabs/Game/Obstacle.prefab");
        GameObject shieldPrefab = BuildShieldPrefab("Assets/Prefabs/Game/Shield.prefab");
        GameObject speedPrefab = BuildSpeedPrefab("Assets/Prefabs/Game/Speed.prefab");
        GameObject coinPrefab = BuildCoinPrefab("Assets/Prefabs/Game/Coin.prefab");
        GameObject missilePrefab = BuildMissilePrefab("Assets/Prefabs/Game/Missile.prefab");
        GameObject turretPrefab = BuildSeaTurretPrefab("Assets/Prefabs/Game/Patriot.prefab", missilePrefab);

        BuildSeaChunkPrefab(
            "Assets/Prefabs/Game/Chunk.prefab",
            obstaclePrefab,
            shieldPrefab,
            speedPrefab,
            coinPrefab,
            turretPrefab
        );

        Log("Rebuilt all greyscale game prefabs (Obstacle, Shield, Speed, Coin, Missile, Patriot/SeaTurret, Chunk).");
    }

    private static GameObject BuildObstaclePrefab(string path)
    {
        GameObject root = new GameObject("SeaMine_Obstacle");
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.15f;
        col.center = new Vector3(0f, 0.35f, 0f);

        Obstacle obs = root.AddComponent<Obstacle>();
        root.AddComponent<SeaFloatingItem>();

        // Box visual (naval sea mine)
        GameObject box = new GameObject("Box");
        box.transform.SetParent(root.transform, false);

        CreatePrimitive(PrimitiveType.Sphere, "MineBody", box.transform, new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(1.55f, 1.55f, 1.55f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cylinder, "WarningBand", box.transform, new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(1.68f, 0.14f, 1.68f), matHullLight);

        Vector3[] spikeDirs =
        {
            Vector3.up,
            new Vector3(1f, 0.45f, 0f).normalized,
            new Vector3(-1f, 0.45f, 0f).normalized,
            new Vector3(0f, 0.45f, 1f).normalized,
            new Vector3(0f, 0.45f, -1f).normalized,
            new Vector3(0.7f, 0.7f, 0.7f).normalized,
            new Vector3(-0.7f, 0.7f, -0.7f).normalized
        };
        for (int i = 0; i < spikeDirs.Length; i++)
        {
            Vector3 d = spikeDirs[i];
            GameObject spike = CreatePrimitive(
                PrimitiveType.Cylinder,
                $"Horn_{i}",
                box.transform,
                new Vector3(0f, 0.35f, 0f) + d * 0.85f,
                Quaternion.FromToRotation(Vector3.up, d).eulerAngles,
                new Vector3(0.18f, 0.28f, 0.18f),
                matHullMid
            );
            spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
        }

        // Inner splash marker
        GameObject inner = new GameObject("Inner");
        inner.transform.SetParent(root.transform, false);
        CreatePrimitive(PrimitiveType.Sphere, "Core", inner.transform, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f), matAccentBright);

        SerializedObject so = new SerializedObject(obs);
        so.FindProperty("box").objectReferenceValue = box;
        so.FindProperty("inner").objectReferenceValue = inner.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildShieldPrefab(string path)
    {
        GameObject root = new GameObject("SeaShield_Pickup");
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.25f;
        col.center = new Vector3(0f, 0.55f, 0f);

        ShieldPickup pickup = root.AddComponent<ShieldPickup>();
        root.AddComponent<SeaFloatingItem>();

        GameObject box = new GameObject("Box");
        box.transform.SetParent(root.transform, false);
        CreatePrimitive(PrimitiveType.Cylinder, "BuoyBase", box.transform, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(1.5f, 0.25f, 1.5f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "ShieldFrame", box.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.95f, 0.95f, 0.95f), matHullLight);

        GameObject inner = new GameObject("Inner");
        inner.transform.SetParent(root.transform, false);
        CreatePrimitive(PrimitiveType.Sphere, "ShieldOrb", inner.transform, new Vector3(0f, 0.85f, 0f), Vector3.zero, new Vector3(1.1f, 1.1f, 1.1f), matAccentBright);
        inner.AddComponent<SelfRotate>();

        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("box").objectReferenceValue = box;
        so.FindProperty("inner").objectReferenceValue = inner.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildSpeedPrefab(string path)
    {
        GameObject root = new GameObject("SeaSpeed_Pickup");
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(2.2f, 1.8f, 2.2f);
        col.center = new Vector3(0f, 0.55f, 0f);

        SpeedPowerUpPickup pickup = root.AddComponent<SpeedPowerUpPickup>();
        root.AddComponent<SeaFloatingItem>();

        GameObject box = new GameObject("Box");
        box.transform.SetParent(root.transform, false);
        CreatePrimitive(PrimitiveType.Cube, "PontoonL", box.transform, new Vector3(-0.75f, 0.15f, 0f), Vector3.zero, new Vector3(0.32f, 0.28f, 1.9f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "PontoonR", box.transform, new Vector3(0.75f, 0.15f, 0f), Vector3.zero, new Vector3(0.32f, 0.28f, 1.9f), matHullDark);

        GameObject inner = new GameObject("Inner");
        inner.transform.SetParent(root.transform, false);
        // Forward-pointing greyscale speed chevrons
        CreatePrimitive(PrimitiveType.Cube, "ChevronL", inner.transform, new Vector3(-0.32f, 0.72f, 0.1f), new Vector3(0f, 35f, 0f), new Vector3(0.24f, 0.45f, 1.15f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "ChevronR", inner.transform, new Vector3(0.32f, 0.72f, 0.1f), new Vector3(0f, -35f, 0f), new Vector3(0.24f, 0.45f, 1.15f), matAccentBright);

        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("box").objectReferenceValue = box;
        so.FindProperty("inner").objectReferenceValue = inner.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildCoinPrefab(string path)
    {
        GameObject root = new GameObject("SeaCoin_Pickup");
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.95f;
        col.center = new Vector3(0f, 0.65f, 0f);

        root.AddComponent<Coin>();
        root.AddComponent<SeaFloatingItem>();

        GameObject visual = CreatePrimitive(PrimitiveType.Cylinder, "CoinDisc", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.95f, 0.12f, 0.95f), matAccentBright);
        visual.AddComponent<SelfRotate>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildMissilePrefab(string path)
    {
        GameObject root = new GameObject("SeaMissile");
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.direction = 2; // Z axis
        col.radius = 0.35f;
        col.height = 2.4f;

        Missile missile = root.AddComponent<Missile>();

        CreatePrimitive(PrimitiveType.Cylinder, "Body", root.transform, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.32f, 1.1f, 0.32f), matHullLight);
        CreatePrimitive(PrimitiveType.Sphere, "Nose", root.transform, new Vector3(0f, 0f, 1.1f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.55f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cube, "FinH", root.transform, new Vector3(0f, 0f, -0.85f), Vector3.zero, new Vector3(0.85f, 0.08f, 0.45f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "FinV", root.transform, new Vector3(0f, 0f, -0.85f), Vector3.zero, new Vector3(0.08f, 0.85f, 0.45f), matHullDark);

        SerializedObject so = new SerializedObject(missile);
        so.FindProperty("initialLocalPosition").vector3Value = new Vector3(0f, 1.5f, 0.6f);
        so.FindProperty("initialLocalRotation").vector3Value = Vector3.zero;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject BuildSeaTurretPrefab(string path, GameObject missilePrefab)
    {
        GameObject root = new GameObject("SeaDefenseTurret");
        AirDefenseController adc = root.AddComponent<AirDefenseController>();

        // Greyscale floating turret buoy
        CreatePrimitive(PrimitiveType.Cylinder, "FloatingPlatform", root.transform, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(3.4f, 0.45f, 3.4f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "TurretHousing", root.transform, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(1.8f, 1.1f, 2.2f), matHullMid);
        CreatePrimitive(PrimitiveType.Cylinder, "LauncherTubeL", root.transform, new Vector3(-0.42f, 1.55f, 0.4f), new Vector3(72f, 0f, 0f), new Vector3(0.36f, 0.95f, 0.36f), matHullLight);
        CreatePrimitive(PrimitiveType.Cylinder, "LauncherTubeR", root.transform, new Vector3(0.42f, 1.55f, 0.4f), new Vector3(72f, 0f, 0f), new Vector3(0.36f, 0.95f, 0.36f), matHullLight);

        GameObject spawnPt = new GameObject("MissileSpawnPoint");
        spawnPt.transform.SetParent(root.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 1.5f, 0.9f);

        GameObject missileInst = (GameObject)PrefabUtility.InstantiatePrefab(missilePrefab, root.transform);
        missileInst.name = "Missile";
        missileInst.transform.localPosition = new Vector3(0f, 1.5f, 0.6f);
        missileInst.transform.localRotation = Quaternion.identity;
        missileInst.SetActive(false);

        GameObject radarObj = new GameObject("Radar");
        radarObj.transform.SetParent(root.transform, false);
        BoxCollider radarCol = radarObj.AddComponent<BoxCollider>();
        radarCol.isTrigger = true;
        radarCol.size = new Vector3(26f, 8f, 26f);
        radarCol.center = new Vector3(0f, 2f, -35f);
        Radar radar = radarObj.AddComponent<Radar>();
        SerializedObject rso = new SerializedObject(radar);
        rso.FindProperty("airDefense").objectReferenceValue = adc;
        rso.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject aso = new SerializedObject(adc);
        aso.FindProperty("radar").objectReferenceValue = radar;
        aso.FindProperty("missileSpawnPoint").objectReferenceValue = spawnPt.transform;
        aso.FindProperty("missile").objectReferenceValue = missileInst.GetComponent<Missile>();
        aso.FindProperty("modelRotationOffset").vector3Value = Vector3.zero;
        aso.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static void BuildSeaChunkPrefab(
        string path,
        GameObject obstaclePrefab,
        GameObject shieldPrefab,
        GameObject speedPrefab,
        GameObject coinPrefab,
        GameObject turretPrefab)
    {
        GameObject root = new GameObject("Chunk");
        root.transform.position = new Vector3(0f, ChunkRootY, 0f);

        WorldChunk worldChunk = root.AddComponent<WorldChunk>();
        ChunkContent chunkContent = root.AddComponent<ChunkContent>();

        // 1. Environment (water surface at world Y = -3f)
        GameObject envRoot = new GameObject("Enviroment");
        envRoot.transform.SetParent(root.transform, false);
        envRoot.transform.localPosition = new Vector3(0f, ChunkWaterLocalY, 0f);

        GameObject seaVarA = BuildSeaVariant("Sea_Variant_A", envRoot.transform, turretPrefab, sideSign: 1f, includeTurret: true);
        GameObject seaVarB = BuildSeaVariant("Sea_Variant_B", envRoot.transform, turretPrefab, sideSign: -1f, includeTurret: true);
        seaVarB.SetActive(false);

        // Final Ground (greyscale enemy naval carrier/platform at water level)
        GameObject finalGround = BuildFinalNavalPlatform(envRoot.transform, out Transform finalTargetTransform);
        finalGround.SetActive(false);

        // 2. Spawn Area (ALL items strictly on water surface localY = 0 relative to sea level!)
        GameObject spawnArea = new GameObject("Spawn Area");
        spawnArea.transform.SetParent(root.transform, false);
        spawnArea.transform.localPosition = new Vector3(0f, ChunkWaterLocalY, 0f);

        // Obstacles (20 staggered floating sea mines across lanes)
        GameObject obsParent = new GameObject("Obstacles");
        obsParent.transform.SetParent(spawnArea.transform, false);
        List<GameObject> obsList = new List<GameObject>();
        float[] laneXs = { -5.8f, -3.5f, -1.2f, 1.2f, 3.5f, 5.8f };
        for (int i = 0; i < 20; i++)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(obstaclePrefab, obsParent.transform);
            inst.name = $"SeaMine_{i:00}";
            float z = Mathf.Lerp(-86f, 86f, i / 19f);
            float x = laneXs[(i * 5 + 2) % laneXs.Length];
            inst.transform.localPosition = new Vector3(x, 0f, z);
            inst.SetActive(false);
            obsList.Add(inst);
        }

        // Shields (6 floating shield buoys)
        GameObject shieldParent = new GameObject("Shields");
        shieldParent.transform.SetParent(spawnArea.transform, false);
        List<GameObject> shieldList = new List<GameObject>();
        for (int i = 0; i < 6; i++)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(shieldPrefab, shieldParent.transform);
            inst.name = $"SeaShield_{i:00}";
            float z = Mathf.Lerp(-74f, 74f, i / 5f);
            float x = laneXs[(i * 3 + 1) % laneXs.Length];
            inst.transform.localPosition = new Vector3(x, 0f, z);
            inst.SetActive(false);
            shieldList.Add(inst);
        }

        // Speed PowerUps (4 floating speed chevrons)
        GameObject speedParent = new GameObject("SpeedUp");
        speedParent.transform.SetParent(spawnArea.transform, false);
        List<GameObject> speedList = new List<GameObject>();
        for (int i = 0; i < 4; i++)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(speedPrefab, speedParent.transform);
            inst.name = $"SeaSpeed_{i:00}";
            float z = Mathf.Lerp(-68f, 68f, i / 3f);
            float x = laneXs[(i * 2 + 4) % laneXs.Length];
            inst.transform.localPosition = new Vector3(x, 0f, z);
            inst.SetActive(false);
            speedList.Add(inst);
        }

        // Coins (18 floating sea tokens)
        GameObject coinParent = new GameObject("Coins");
        coinParent.transform.SetParent(spawnArea.transform, false);
        List<GameObject> coinList = new List<GameObject>();
        for (int i = 0; i < 18; i++)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab, coinParent.transform);
            inst.name = $"SeaCoin_{i:00}";
            float z = Mathf.Lerp(-82f, 82f, i / 17f);
            float x = Mathf.Sin(i * 0.7f) * 4.8f;
            inst.transform.localPosition = new Vector3(x, 0f, z);
            inst.SetActive(false);
            coinList.Add(inst);
        }

        // Wire ChunkContent
        SerializedObject cso = new SerializedObject(chunkContent);
        AssignObjectArray(cso.FindProperty("obstacles"), obsList);
        AssignObjectArray(cso.FindProperty("shields"), shieldList);
        AssignObjectArray(cso.FindProperty("speedPowerUps"), speedList);
        AssignObjectArray(cso.FindProperty("coins"), coinList);
        cso.ApplyModifiedPropertiesWithoutUndo();

        // Wire WorldChunk
        SerializedObject wso = new SerializedObject(worldChunk);
        wso.FindProperty("length").floatValue = ChunkLength;
        wso.FindProperty("content").objectReferenceValue = chunkContent;
        AssignObjectArray(wso.FindProperty("seaVariants"), new List<GameObject> { seaVarA, seaVarB });
        AssignObjectArray(wso.FindProperty("dirtVariants"), new List<GameObject> { seaVarA, seaVarB });
        AssignObjectArray(wso.FindProperty("desertVariants"), new List<GameObject> { seaVarA, seaVarB });
        wso.FindProperty("finalGround").objectReferenceValue = finalGround;
        wso.FindProperty("finalTarget").objectReferenceValue = finalTargetTransform;
        wso.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static GameObject BuildSeaVariant(string name, Transform parent, GameObject turretPrefab, float sideSign, bool includeTurret)
    {
        GameObject variant = new GameObject(name);
        variant.transform.SetParent(parent, false);

        // Greyscale Sea Water Plane (240m wide x 200m long -> Unity Plane is 10x10 so scale 24 x 1 x 20)
        GameObject water = CreatePrimitive(
            PrimitiveType.Plane,
            "WaterSurface",
            variant.transform,
            Vector3.zero,
            Vector3.zero,
            new Vector3(24f, 1f, ChunkLength / 10f),
            matSeaSurface
        );
        water.AddComponent<SeaSurfaceScroller>();

        // Channel marker buoys along corridor boundaries (x = ±10.5m) for crisp speed perception
        for (int i = 0; i < 5; i++)
        {
            float z = -80f + i * 40f;
            CreateChannelBuoy(variant.transform, $"Buoy_L_{i}", new Vector3(-10.5f, 0f, z));
            CreateChannelBuoy(variant.transform, $"Buoy_R_{i}", new Vector3(10.5f, 0f, z));
        }

        // Distant greyscale sea rocks / breakwater monoliths for horizon depth (well outside playable lane)
        CreatePrimitive(PrimitiveType.Cube, "DistantRock_L1", variant.transform, new Vector3(-42f, 3.5f, -35f * sideSign), new Vector3(0f, 18f, 0f), new Vector3(18f, 9f, 28f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "DistantRock_R1", variant.transform, new Vector3(48f, 4.5f, 40f * sideSign), new Vector3(0f, -24f, 0f), new Vector3(22f, 11f, 32f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "DistantRock_L2", variant.transform, new Vector3(-68f, 6.5f, 55f * sideSign), new Vector3(0f, 32f, 0f), new Vector3(26f, 15f, 36f), matHullMid);

        if (includeTurret && turretPrefab != null)
        {
            GroundDefenceHolder holder = variant.AddComponent<GroundDefenceHolder>();
            GameObject turretInst = (GameObject)PrefabUtility.InstantiatePrefab(turretPrefab, variant.transform);
            turretInst.name = "SeaDefenseTurret";
            turretInst.transform.localPosition = new Vector3(13.5f * sideSign, 0f, 30f);

            Radar r = turretInst.GetComponentInChildren<Radar>(true);
            Missile m = turretInst.GetComponentInChildren<Missile>(true);

            SerializedObject hso = new SerializedObject(holder);
            SerializedProperty radarsProp = hso.FindProperty("radars");
            radarsProp.arraySize = r != null ? 1 : 0;
            if (r != null) radarsProp.GetArrayElementAtIndex(0).objectReferenceValue = r;

            SerializedProperty missilesProp = hso.FindProperty("missiles");
            missilesProp.arraySize = m != null ? 1 : 0;
            if (m != null) missilesProp.GetArrayElementAtIndex(0).objectReferenceValue = m;
            hso.ApplyModifiedPropertiesWithoutUndo();
        }

        return variant;
    }

    private static GameObject BuildFinalNavalPlatform(Transform parent, out Transform finalTargetTransform)
    {
        GameObject finalRoot = new GameObject("Finall Ground");
        finalRoot.transform.SetParent(parent, false);

        // Water surface under final naval base
        GameObject water = CreatePrimitive(
            PrimitiveType.Plane,
            "FinalWaterSurface",
            finalRoot.transform,
            Vector3.zero,
            Vector3.zero,
            new Vector3(26f, 1f, ChunkLength / 10f),
            matSeaSurface
        );
        water.AddComponent<SeaSurfaceScroller>();

        // Greyscale Enemy Naval Target Ship / Carrier Platform at z = 45
        GameObject targetShip = new GameObject("FinalNavalTarget");
        targetShip.transform.SetParent(finalRoot.transform, false);
        targetShip.transform.localPosition = new Vector3(0f, 0f, 45f);
        BoxCollider targetCol = targetShip.AddComponent<BoxCollider>();
        targetCol.isTrigger = true;
        targetCol.size = new Vector3(14f, 6f, 16f);
        targetCol.center = new Vector3(0f, 2f, 0f);
        targetShip.AddComponent<FinallTarget>();

        // Greyscale Warship / Sea Platform Geometry
        CreatePrimitive(PrimitiveType.Cube, "CarrierHull", targetShip.transform, new Vector3(0f, 1.4f, 0f), Vector3.zero, new Vector3(13f, 3.2f, 28f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "FlightDeck", targetShip.transform, new Vector3(0f, 3.2f, 0f), Vector3.zero, new Vector3(15f, 0.6f, 30f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "BridgeTower", targetShip.transform, new Vector3(4.2f, 6.2f, 3f), Vector3.zero, new Vector3(3.6f, 5.5f, 7.5f), matHullLight);
        CreatePrimitive(PrimitiveType.Cylinder, "RadarMast", targetShip.transform, new Vector3(4.2f, 10.2f, 3f), Vector3.zero, new Vector3(0.45f, 2.0f, 0.45f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "TargetBeacon", targetShip.transform, new Vector3(0f, 4.1f, -10f), Vector3.zero, new Vector3(3.2f, 1.2f, 1.2f), matAccentBright);

        // Final Ground Trigger across entire sea lane at z = -45
        GameObject triggerObj = new GameObject("FinalGroundTrigger");
        triggerObj.transform.SetParent(finalRoot.transform, false);
        triggerObj.transform.localPosition = new Vector3(0f, 1f, -45f);
        BoxCollider trigCol = triggerObj.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(26f, 8f, 6f);

        FinalGroundTrigger fgt = triggerObj.AddComponent<FinalGroundTrigger>();
        SerializedObject fgso = new SerializedObject(fgt);
        fgso.FindProperty("finalTarget").objectReferenceValue = targetShip.transform;
        fgso.ApplyModifiedPropertiesWithoutUndo();

        finalTargetTransform = targetShip.transform;
        return finalRoot;
    }

    private static void CreateChannelBuoy(Transform parent, string name, Vector3 localPos)
    {
        GameObject buoy = new GameObject(name);
        buoy.transform.SetParent(parent, false);
        buoy.transform.localPosition = localPos;
        CreatePrimitive(PrimitiveType.Cylinder, "Base", buoy.transform, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.95f, 0.35f, 0.95f), matHullDark);
        CreatePrimitive(PrimitiveType.Cylinder, "Pole", buoy.transform, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.20f, 0.85f, 0.20f), matHullLight);
        CreatePrimitive(PrimitiveType.Sphere, "Beacon", buoy.transform, new Vector3(0f, 2.05f, 0f), Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), matAccentBright);
    }

    // =========================================================================
    // 3. Rebuild GameScene.unity for Endless In Sea
    // =========================================================================

    private static void RebuildGameScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 3a. Greyscale Skybox & Fog
        RenderSettings.skybox = matGreyscaleSkybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.56f, 0.58f, 0.61f, 1f);
        RenderSettings.fogStartDistance = 95f;
        RenderSettings.fogEndDistance = 330f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.74f, 0.77f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.50f, 0.53f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.26f, 0.28f, 1f);

        // 3b. Remove obsolete Fighters Manager and desert GroundFog instances
        RemoveByNameInScene(scene, "Fighters Manager");
        RemoveByNameInScene(scene, "GroundFog");
        RemoveByNameInScene(scene, "GroundFog (1)");
        RemoveByNameInScene(scene, "GroundFog (2)");
        RemoveByNameInScene(scene, "GroundFog (3)");

        // 3c. Add SeaWaveField & VesselSelectionManager under Manager
        GameObject managerObj = FindObjectInScene(scene, "Manager");
        WorldMovementManager worldMovement = UnityEngine.Object.FindFirstObjectByType<WorldMovementManager>();
        GameManager gameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        PlaneCameraController camController = UnityEngine.Object.FindFirstObjectByType<PlaneCameraController>();

        SeaWaveField waveField = UnityEngine.Object.FindFirstObjectByType<SeaWaveField>();
        if (waveField == null)
        {
            GameObject wfObj = new GameObject("Sea Wave Field");
            if (managerObj != null) wfObj.transform.SetParent(managerObj.transform, false);
            waveField = wfObj.AddComponent<SeaWaveField>();
        }
        SerializedObject wfso = new SerializedObject(waveField);
        wfso.FindProperty("seaLevel").floatValue = SeaLevelY;
        wfso.FindProperty("worldMovement").objectReferenceValue = worldMovement;
        wfso.ApplyModifiedPropertiesWithoutUndo();

        VesselSelectionManager vesselMgr = UnityEngine.Object.FindFirstObjectByType<VesselSelectionManager>();
        if (vesselMgr == null)
        {
            GameObject vmObj = new GameObject("Vessel Selection Manager");
            if (managerObj != null) vmObj.transform.SetParent(managerObj.transform, false);
            vesselMgr = vmObj.AddComponent<VesselSelectionManager>();
        }

        // 3d. Rebuild Player ("Plane") with Greyscale USV (شهپاد) and Speedboat (قایق تندرو)
        PlaneController playerCtrl = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        if (playerCtrl != null)
        {
            RebuildPlayerVessels(playerCtrl, worldMovement, camController);
        }
        else
        {
            Log("WARNING: PlaneController not found in GameScene!");
        }

        // 3e. Rebuild Start Chunk ("Chunk Satrt") and align Chunk 0 / 1 / 2
        RebuildStartAndWorldChunks(scene, gameManager);

        // 3f. Refine Camera Wait & Gameplay Transforms for Sea Vessels
        GameObject camWait = FindObjectInScene(scene, "Camera Wait Transform");
        GameObject camGame = FindObjectInScene(scene, "Camera Game Transform");
        GameObject mainCam = FindObjectInScene(scene, "Main Camera");

        if (camWait != null)
        {
            camWait.transform.position = new Vector3(4.1f, -1.15f, -170.8f);
            camWait.transform.LookAt(new Vector3(0f, -2.75f, -174.4f));
        }

        if (mainCam != null && camWait != null)
        {
            mainCam.transform.SetPositionAndRotation(camWait.transform.position, camWait.transform.rotation);
        }

        if (camGame != null)
        {
            camGame.transform.position = new Vector3(0f, 1.75f, -183.4f);
            camGame.transform.rotation = Quaternion.Euler(12.5f, 0f, 0f);
        }

        // 3g. Build Vessel Selection UI Panel on Start Panel
        BuildVesselSelectionUI(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Rebuilt and saved GameScene.unity for Endless In Sea.");
    }

    private static void RebuildPlayerVessels(
        PlaneController playerCtrl,
        WorldMovementManager worldMovement,
        PlaneCameraController camController)
    {
        GameObject playerObj = playerCtrl.gameObject;
        playerObj.transform.position = new Vector3(0f, SeaLevelY, -174.4f);
        playerObj.transform.rotation = Quaternion.identity;

        // Remove old Shahed drone visual and any previous generated vessels
        string[] childrenToDelete = { "Shahed", "USV_Shahpad_Greyscale", "Speedboat_Greyscale" };
        foreach (string childName in childrenToDelete)
        {
            Transform child = playerObj.transform.Find(childName);
            if (child != null)
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        // Replace old airplane wing BoxColliders with single clean watercraft hull trigger collider
        BoxCollider[] existingColliders = playerObj.GetComponents<BoxCollider>();
        for (int i = 0; i < existingColliders.Length; i++)
        {
            UnityEngine.Object.DestroyImmediate(existingColliders[i]);
        }

        BoxCollider hullCol = playerObj.AddComponent<BoxCollider>();
        hullCol.isTrigger = true;
        hullCol.center = new Vector3(0f, 0.35f, 0f);
        hullCol.size = new Vector3(1.55f, 1.15f, 3.65f);

        // Replace Shield Interface mesh with clean greyscale translucent shield sphere
        Transform shieldInterface = playerObj.transform.Find("Shield Interface");
        if (shieldInterface != null)
        {
            for (int i = shieldInterface.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(shieldInterface.GetChild(i).gameObject);

            MeshRenderer oldMr = shieldInterface.GetComponent<MeshRenderer>();
            if (oldMr != null) UnityEngine.Object.DestroyImmediate(oldMr);
            MeshFilter oldMf = shieldInterface.GetComponent<MeshFilter>();
            if (oldMf != null) UnityEngine.Object.DestroyImmediate(oldMf);

            CreatePrimitive(PrimitiveType.Sphere, "GreyscaleShieldBubble", shieldInterface, new Vector3(0f, 0.45f, 0.48f), Vector3.zero, new Vector3(2.8f, 1.7f, 4.4f), matShieldGlass);
        }

        // --- Vessel 1: USV / شهپاد (Low-Profile Wave-Piercing Stealth Hull) ---
        GameObject usvRoot = new GameObject("USV_Shahpad_Greyscale");
        usvRoot.transform.SetParent(playerObj.transform, false);

        // Lower stealth hull (sits deep & wide)
        CreatePrimitive(PrimitiveType.Cube, "LowerHull", usvRoot.transform, new Vector3(0f, 0.08f, -0.1f), Vector3.zero, new Vector3(1.55f, 0.38f, 3.1f), matHullDark);
        // Side stealth pontoons / sponsons for wide wave-piercing stability
        CreatePrimitive(PrimitiveType.Cube, "SponsonL", usvRoot.transform, new Vector3(-0.88f, 0.04f, -0.15f), new Vector3(0f, 4f, -12f), new Vector3(0.32f, 0.28f, 2.75f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "SponsonR", usvRoot.transform, new Vector3(0.88f, 0.04f, -0.15f), new Vector3(0f, -4f, 12f), new Vector3(0.32f, 0.28f, 2.75f), matHullDark);
        // Angular upper stealth deck
        CreatePrimitive(PrimitiveType.Cube, "StealthDeck", usvRoot.transform, new Vector3(0f, 0.34f, -0.15f), Vector3.zero, new Vector3(1.32f, 0.22f, 2.75f), matHullMid);
        // Wave-piercing sharp stealth bow wedge
        CreatePrimitive(PrimitiveType.Cube, "BowWedge", usvRoot.transform, new Vector3(0f, 0.18f, 1.55f), new Vector3(10f, 45f, 0f), new Vector3(1.06f, 0.32f, 1.06f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "BowTip", usvRoot.transform, new Vector3(0f, 0.14f, 2.18f), new Vector3(0f, 45f, 0f), new Vector3(0.45f, 0.22f, 0.45f), matHullDark);
        // Compact stealth superstructure & EO/Radar mast
        CreatePrimitive(PrimitiveType.Cube, "SensorPod", usvRoot.transform, new Vector3(0f, 0.56f, 0.15f), new Vector3(-8f, 0f, 0f), new Vector3(0.74f, 0.30f, 1.15f), matHullLight);
        CreatePrimitive(PrimitiveType.Sphere, "ElectroOpticalDome", usvRoot.transform, new Vector3(0f, 0.84f, 0.35f), Vector3.zero, new Vector3(0.34f, 0.30f, 0.34f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cylinder, "CommsAntenna", usvRoot.transform, new Vector3(0.22f, 0.95f, -0.55f), new Vector3(-12f, 0f, 0f), new Vector3(0.05f, 0.45f, 0.05f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "DeckStripe", usvRoot.transform, new Vector3(0f, 0.46f, -0.85f), Vector3.zero, new Vector3(0.18f, 0.04f, 1.15f), matAccentBright);

        // Twin waterjet nozzle pivot
        GameObject usvRudder = new GameObject("USV_RudderPivot");
        usvRudder.transform.SetParent(usvRoot.transform, false);
        usvRudder.transform.localPosition = new Vector3(0f, 0.12f, -1.72f);
        CreatePrimitive(PrimitiveType.Cylinder, "WaterjetL", usvRudder.transform, new Vector3(-0.34f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.25f, 0.24f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cylinder, "WaterjetR", usvRudder.transform, new Vector3(0.34f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.25f, 0.24f), matHazardBlack);

        TrailRenderer[] usvTrails =
        {
            CreateWakeTrail(usvRoot.transform, "USV_WakeL", new Vector3(-0.42f, 0.02f, -1.85f), 0.28f, 0.45f),
            CreateWakeTrail(usvRoot.transform, "USV_WakeR", new Vector3(0.42f, 0.02f, -1.85f), 0.28f, 0.45f)
        };

        // --- Vessel 2: Speedboat / قایق تندرو (Sporty Planing V-Hull) ---
        GameObject boatRoot = new GameObject("Speedboat_Greyscale");
        boatRoot.transform.SetParent(playerObj.transform, false);

        // Sleek sculpted planing V-hull (bright light grey with dark chine & racing stripe)
        CreatePrimitive(PrimitiveType.Cube, "ChineKeel", boatRoot.transform, new Vector3(0f, 0.06f, -0.05f), Vector3.zero, new Vector3(1.18f, 0.34f, 2.85f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "MainHull", boatRoot.transform, new Vector3(0f, 0.30f, -0.05f), Vector3.zero, new Vector3(1.48f, 0.34f, 2.95f), matHullLight);
        // Pointed raised planing bow
        CreatePrimitive(PrimitiveType.Cube, "PlaningBow", boatRoot.transform, new Vector3(0f, 0.32f, 1.48f), new Vector3(-6f, 45f, 0f), new Vector3(1.06f, 0.34f, 1.06f), matHullLight);
        CreatePrimitive(PrimitiveType.Cube, "BowPeak", boatRoot.transform, new Vector3(0f, 0.34f, 2.15f), new Vector3(-8f, 45f, 0f), new Vector3(0.48f, 0.26f, 0.48f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "RacingStripe", boatRoot.transform, new Vector3(0f, 0.50f, 0.95f), new Vector3(-5f, 0f, 0f), new Vector3(0.24f, 0.04f, 1.65f), matHazardBlack);
        // Raked sport windshield + cockpit console + twin seats + sporty radar arch
        CreatePrimitive(PrimitiveType.Cube, "Windshield", boatRoot.transform, new Vector3(0f, 0.66f, 0.32f), new Vector3(-38f, 0f, 0f), new Vector3(1.24f, 0.42f, 0.14f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cube, "CockpitWell", boatRoot.transform, new Vector3(0f, 0.48f, -0.35f), Vector3.zero, new Vector3(1.08f, 0.22f, 1.35f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "SeatL", boatRoot.transform, new Vector3(-0.30f, 0.64f, -0.42f), new Vector3(-12f, 0f, 0f), new Vector3(0.34f, 0.42f, 0.28f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "SeatR", boatRoot.transform, new Vector3(0.30f, 0.64f, -0.42f), new Vector3(-12f, 0f, 0f), new Vector3(0.34f, 0.42f, 0.28f), matHullMid);
        // Sport spoiler / radar arch
        CreatePrimitive(PrimitiveType.Cube, "ArchPillarL", boatRoot.transform, new Vector3(-0.62f, 0.85f, -0.95f), new Vector3(-22f, 0f, 0f), new Vector3(0.12f, 0.72f, 0.20f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "ArchPillarR", boatRoot.transform, new Vector3(0.62f, 0.85f, -0.95f), new Vector3(-22f, 0f, 0f), new Vector3(0.12f, 0.72f, 0.20f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "ArchTop", boatRoot.transform, new Vector3(0f, 1.15f, -1.08f), Vector3.zero, new Vector3(1.36f, 0.10f, 0.26f), matAccentBright);

        // Swiveling twin outboard motors
        GameObject outboardPivot = new GameObject("Speedboat_OutboardPivot");
        outboardPivot.transform.SetParent(boatRoot.transform, false);
        outboardPivot.transform.localPosition = new Vector3(0f, 0.32f, -1.62f);
        CreatePrimitive(PrimitiveType.Cube, "OutboardL", outboardPivot.transform, new Vector3(-0.34f, 0.12f, -0.10f), Vector3.zero, new Vector3(0.28f, 0.58f, 0.42f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cube, "OutboardR", outboardPivot.transform, new Vector3(0.34f, 0.12f, -0.10f), Vector3.zero, new Vector3(0.28f, 0.58f, 0.42f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Cube, "OutboardCapL", outboardPivot.transform, new Vector3(-0.34f, 0.42f, -0.10f), Vector3.zero, new Vector3(0.26f, 0.12f, 0.40f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "OutboardCapR", outboardPivot.transform, new Vector3(0.34f, 0.42f, -0.10f), Vector3.zero, new Vector3(0.26f, 0.12f, 0.40f), matAccentBright);

        TrailRenderer[] boatTrails =
        {
            CreateWakeTrail(boatRoot.transform, "Boat_WakeL", new Vector3(-0.62f, 0.04f, -1.75f), 0.52f, 0.72f),
            CreateWakeTrail(boatRoot.transform, "Boat_WakeR", new Vector3(0.62f, 0.04f, -1.75f), 0.52f, 0.72f)
        };

        // Default preview: show Speedboat active, USV inactive (switched dynamically at runtime)
        usvRoot.SetActive(false);
        boatRoot.SetActive(true);

        // Wire PlaneController references
        SerializedObject pso = new SerializedObject(playerCtrl);
        pso.FindProperty("xLimit").floatValue = 6.5f;
        pso.FindProperty("usvVisualRoot").objectReferenceValue = usvRoot;
        pso.FindProperty("speedboatVisualRoot").objectReferenceValue = boatRoot;
        pso.FindProperty("usvRudderPivot").objectReferenceValue = usvRudder.transform;
        pso.FindProperty("speedboatOutboardPivot").objectReferenceValue = outboardPivot.transform;
        AssignTypedArray(pso.FindProperty("usvWakeTrails"), usvTrails);
        AssignTypedArray(pso.FindProperty("speedboatWakeTrails"), boatTrails);
        pso.FindProperty("useDefaultPresets").boolValue = true;
        pso.FindProperty("worldMovement").objectReferenceValue = worldMovement;
        pso.FindProperty("speedPowerUp").objectReferenceValue = playerObj.GetComponent<SpeedPowerUpController>();
        pso.FindProperty("planeCameraController").objectReferenceValue = camController;
        pso.ApplyModifiedPropertiesWithoutUndo();

        Log("Rebuilt Player with greyscale USV (شهپاد) and Speedboat (قایق تندرو) vessels.");
    }

    private static TrailRenderer CreateWakeTrail(Transform parent, string name, Vector3 localPos, float width, float duration)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;

        TrailRenderer tr = obj.AddComponent<TrailRenderer>();
        tr.sharedMaterial = matWakeTrail;
        tr.time = duration;
        tr.minVertexDistance = 0.15f;
        tr.startWidth = width;
        tr.endWidth = width * 2.1f;
        tr.emitting = false;
        tr.shadowCastingMode = ShadowCastingMode.Off;
        tr.receiveShadows = false;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(0.95f, 0.96f, 0.98f), 0f), new GradientColorKey(new Color(0.60f, 0.63f, 0.66f), 1f) },
            new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        tr.colorGradient = grad;
        return tr;
    }

    private static void RebuildStartAndWorldChunks(Scene scene, GameManager gameManager)
    {
        GameObject startChunk = FindObjectInScene(scene, "Chunk Satrt");
        if (startChunk != null)
        {
            startChunk.transform.position = new Vector3(0f, ChunkRootY, -150f);

            // Clear old environment children (Sahara / Desert)
            Transform env = startChunk.transform.Find("Enviroment");
            if (env != null)
            {
                for (int i = env.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(env.GetChild(i).gameObject);
            }
            else
            {
                GameObject envObj = new GameObject("Enviroment");
                envObj.transform.SetParent(startChunk.transform, false);
                env = envObj.transform;
            }

            env.localPosition = new Vector3(0f, ChunkWaterLocalY, 0f);
            GameObject startSea = BuildSeaVariant("Sea_Start_Env", env, null, sideSign: 1f, includeTurret: false);

            WorldChunk swc = startChunk.GetComponent<WorldChunk>();
            if (swc != null)
            {
                SerializedObject wso = new SerializedObject(swc);
                wso.FindProperty("length").floatValue = ChunkLength;
                wso.ApplyModifiedPropertiesWithoutUndo();
            }

            StartChunkEnvironment sce = startChunk.GetComponent<StartChunkEnvironment>();
            if (sce != null)
            {
                SerializedObject sso = new SerializedObject(sce);
                sso.FindProperty("seaEnvironment").objectReferenceValue = startSea;
                sso.FindProperty("desertEnvironment").objectReferenceValue = null;
                sso.FindProperty("dirtEnvironment").objectReferenceValue = null;
                sso.FindProperty("gameManager").objectReferenceValue = gameManager;
                sso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Re-align Chunk 0, Chunk 0 (1), Chunk 0 (2) right ahead of Chunk Satrt (-150 -> 50, 250, 450)
        string[] chunkNames = { "Chunk 0", "Chunk 0 (1)", "Chunk 0 (2)" };
        float[] chunkZs = { 50f, 250f, 450f };
        for (int i = 0; i < chunkNames.Length; i++)
        {
            GameObject chunkObj = FindObjectInScene(scene, chunkNames[i]);
            if (chunkObj != null)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(chunkObj))
                {
                    PrefabUtility.RevertPrefabInstance(chunkObj, InteractionMode.AutomatedAction);
                }
                chunkObj.transform.position = new Vector3(0f, ChunkRootY, chunkZs[i]);
            }
        }

        Log("Rebuilt Start Chunk and aligned endless greyscale sea chunks (seamless from z=-250 to z=+550).");
    }

    private static void BuildVesselSelectionUI(Scene scene)
    {
        GameObject startPanel = FindObjectInScene(scene, "Start Panel");
        if (startPanel == null)
        {
            Log("WARNING: Start Panel not found; skipped Vessel Selection UI.");
            return;
        }

        Transform existing = startPanel.transform.Find("Vessel Selection Panel");
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        TMP_FontAsset persianFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RTLTMPro/Fonts/IRANSansMobile Bold SDF Arabic.asset");
        TMP_FontAsset englishFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Orbitron/Orbitron-Regular SDF.asset");
        if (englishFont == null) englishFont = persianFont;

        // Root panel positioned cleanly above Difficulty Panel
        GameObject panelObj = new GameObject("Vessel Selection Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObj.transform.SetParent(startPanel.transform, false);
        panelObj.transform.SetAsLastSibling();
        panelObj.layer = 5;

        RectTransform panelRT = panelObj.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0f);
        panelRT.anchorMax = new Vector2(0.5f, 0f);
        panelRT.pivot = new Vector2(0.5f, 0f);
        panelRT.anchoredPosition = new Vector2(0f, 300f);
        panelRT.sizeDelta = new Vector2(760f, 152f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color(0.11f, 0.12f, 0.14f, 0.84f);
        panelBg.raycastTarget = false;

        // Title header
        CreateRTLText(panelObj.transform, "HeaderLabel", "انتخاب شناور  /  SELECT VESSEL", persianFont, 22f,
            new Vector2(0f, 52f), new Vector2(720f, 34f), new Color(0.84f, 0.86f, 0.88f, 1f));

        // Button 1: USV (شهپاد)
        Button usvBtn = CreateVesselButton(
            panelObj.transform,
            "Button_USV",
            "شهپاد (USV)",
            persianFont,
            new Vector2(-175f, 4f),
            new Vector2(320f, 62f),
            out Image usvBg,
            out TMP_Text usvTxt
        );

        // Button 2: Speedboat (قایق تندرو)
        Button boatBtn = CreateVesselButton(
            panelObj.transform,
            "Button_Speedboat",
            "قایق تندرو (SPEEDBOAT)",
            persianFont,
            new Vector2(175f, 4f),
            new Vector2(320f, 62f),
            out Image boatBg,
            out TMP_Text boatTxt
        );

        // Specs bar at bottom
        GameObject specsObj = new GameObject("SpecsLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        specsObj.transform.SetParent(panelObj.transform, false);
        specsObj.layer = 5;
        RectTransform specsRT = specsObj.GetComponent<RectTransform>();
        specsRT.anchorMin = new Vector2(0.5f, 0.5f);
        specsRT.anchorMax = new Vector2(0.5f, 0.5f);
        specsRT.pivot = new Vector2(0.5f, 0.5f);
        specsRT.anchoredPosition = new Vector2(0f, -50f);
        specsRT.sizeDelta = new Vector2(730f, 30f);

        TextMeshProUGUI specsTmp = specsObj.GetComponent<TextMeshProUGUI>();
        specsTmp.font = englishFont;
        specsTmp.text = "SPEEDBOAT  |  PLANING V-HULL  |  HIGH-SPEED CARVE  |  AGILE HYDRO-DRIFT";
        specsTmp.fontSize = 15f;
        specsTmp.alignment = TextAlignmentOptions.Center;
        specsTmp.color = new Color(0.76f, 0.78f, 0.81f, 1f);
        specsTmp.raycastTarget = false;

        // Wire VesselSelectionUIController
        VesselSelectionUIController uiCtrl = panelObj.AddComponent<VesselSelectionUIController>();
        SerializedObject uso = new SerializedObject(uiCtrl);
        uso.FindProperty("usvButton").objectReferenceValue = usvBtn;
        uso.FindProperty("speedboatButton").objectReferenceValue = boatBtn;
        uso.FindProperty("usvBackground").objectReferenceValue = usvBg;
        uso.FindProperty("speedboatBackground").objectReferenceValue = boatBg;
        uso.FindProperty("usvLabel").objectReferenceValue = usvTxt;
        uso.FindProperty("speedboatLabel").objectReferenceValue = boatTxt;
        uso.FindProperty("specsLabel").objectReferenceValue = specsTmp;
        uso.ApplyModifiedPropertiesWithoutUndo();

        SetLayerRecursive(panelObj, 5);
        Log("Added greyscale Vessel Selection UI (شهپاد / قایق تندرو) to Start Panel.");
    }

    private static Button CreateVesselButton(
        Transform parent,
        string name,
        string label,
        TMP_FontAsset font,
        Vector2 anchoredPos,
        Vector2 size,
        out Image bgImage,
        out TMP_Text textComp)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        btnObj.layer = 5;

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        bgImage = btnObj.GetComponent<Image>();
        bgImage.color = new Color(0.22f, 0.23f, 0.25f, 0.92f);
        bgImage.raycastTarget = true;

        Button btn = btnObj.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;

        textComp = CreateRTLText(btnObj.transform, "Label", label, font, 24f, Vector2.zero, size - new Vector2(16f, 8f), Color.white);
        return btn;
    }

    private static TMP_Text CreateRTLText(
        Transform parent,
        string name,
        string text,
        TMP_FontAsset font,
        float fontSize,
        Vector2 anchoredPos,
        Vector2 size,
        Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        obj.transform.SetParent(parent, false);
        obj.layer = 5;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        RTLTextMeshPro tmp = obj.GetComponent<RTLTextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // =========================================================================
    // 4. Delete Extra / Legacy 3D Models & Assets
    // =========================================================================

    private static void DeleteExtraLegacyAssets()
    {
        string[] pathsToDelete =
        {
            "Assets/Models",
            "Assets/Enviroment/Blender",
            "Assets/Enviroment/Models",
            "Assets/Enviroment/LOD",
            "Assets/Enviroment/Texures",
            "Assets/Enviroment/Update-02",
            "Assets/Enviroment/Update_03",
            "Assets/Enviroment/Scenes",
            "Assets/Enviroment/Prefabs/Boost_Box.prefab",
            "Assets/Enviroment/Prefabs/Boost_Drone.prefab",
            "Assets/Enviroment/Prefabs/Carier_Drone-Sound.prefab",
            "Assets/Enviroment/Prefabs/Drone_Carier.prefab",
            "Assets/Enviroment/Prefabs/Drone_Light.prefab",
            "Assets/Enviroment/Prefabs/Drone_Light 1.prefab",
            "Assets/Enviroment/Prefabs/Drone_Light 2.prefab",
            "Assets/Enviroment/Prefabs/Ground.prefab",
            "Assets/Enviroment/Prefabs/Heal_Box.prefab",
            "Assets/Enviroment/Prefabs/Heal_Drone.prefab",
            "Assets/Enviroment/Prefabs/Shahed136.prefab",
            "Assets/Enviroment/Prefabs/Sheaild_Box.prefab",
            "Assets/Enviroment/Prefabs/Sheaild_Drone.prefab",
            "Assets/Update_1",
            "Assets/Update-05",
            "Assets/Upadate_3_Wave_Attack",
            "Assets/Scripts/Fighter",
            "Assets/Mirage/Generated",
            "Assets/Mirage/Demo",
            "Assets/Prefabs/Game/EXP/Final Env.prefab",
            "Assets/Texture/Asphalt",
            "Assets/Animations",
            "Assets/_Recovery"
        };

        int deleted = 0;
        foreach (string p in pathsToDelete)
        {
            if (AssetDatabase.IsValidFolder(p) || File.Exists(p))
            {
                if (AssetDatabase.DeleteAsset(p))
                {
                    deleted++;
                    Log($"Deleted legacy asset: {p}");
                }
                else
                {
                    Log($"WARNING: Failed to delete: {p}");
                }
            }
        }

        Log($"Deleted {deleted} extra/legacy 3D model folders & assets.");
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static GameObject CreatePrimitive(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.Euler(localEuler);
        obj.transform.localScale = localScale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
        }

        return obj;
    }

    private static void AssignObjectArray(SerializedProperty prop, List<GameObject> items)
    {
        if (prop == null) return;
        prop.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static void AssignTypedArray<T>(SerializedProperty prop, T[] items) where T : UnityEngine.Object
    {
        if (prop == null) return;
        prop.arraySize = items != null ? items.Length : 0;
        for (int i = 0; i < prop.arraySize; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static GameObject FindObjectInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static void RemoveByNameInScene(Scene scene, string name)
    {
        GameObject obj = FindObjectInScene(scene, name);
        if (obj != null)
        {
            UnityEngine.Object.DestroyImmediate(obj);
            Log($"Removed obsolete scene object: {name}");
        }
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform res = FindRecursive(root.GetChild(i), name);
            if (res != null) return res;
        }
        return null;
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
            SetLayerRecursive(obj.transform.GetChild(i).gameObject, layer);
    }
}
