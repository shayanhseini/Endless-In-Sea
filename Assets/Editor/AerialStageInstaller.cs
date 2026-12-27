using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Configures all Stage 2 (Shahed-136 Aerial Combat) assets under Assets/AerialStage/:
///   - Shahed-136 3D flight model + PBR URP/Lit material + Shahed136_Player.prefab
///   - Optimized Blue & Red Sky Barrage Balloons (from 3D Shahed project) + prefabs
///   - Hunyuan 3D V3.6 + Blender optimized US Navy Anti-Air Destroyer + calibrated weapon mounts + US_AA_Warship.prefab
///   - Creates/updates ShahedStageManager inside Assets/Scenes/GameScene.unity and wires all 8 asset references.
/// </summary>
public static class AerialStageInstaller
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ReportPath = "Temp/aerial_stage_install_report.txt";

    // Shahed-136
    private const string ShahedDir = "Assets/AerialStage/Shahed136";
    private const string ShahedFbx = ShahedDir + "/Shahed136_Flight.fbx";
    private const string ShahedAlbedo = ShahedDir + "/shahed_co.png";
    private const string ShahedNormal = ShahedDir + "/shahed_nm.png";
    private const string ShahedMS = ShahedDir + "/shahed_MetallicSmoothness.png";
    private const string ShahedAO = ShahedDir + "/shahed_ao.png";
    private const string ShahedMatPath = ShahedDir + "/Shahed136_Mat.mat";
    private const string ShahedPrefabPath = ShahedDir + "/Shahed136_Player.prefab";

    // Sky Balloons (from 3D Shahed project)
    private const string BalloonsDir = "Assets/AerialStage/Balloons";
    private const string BalloonBlueFbx = BalloonsDir + "/Balloon_Blue_low.fbx";
    private const string BalloonBlueAlb = BalloonsDir + "/Balloon_Blue_Albedo.png";
    private const string BalloonBlueNrm = BalloonsDir + "/Balloon_Blue_Normal.png";
    private const string BalloonBlueMatPath = BalloonsDir + "/Balloon_Blue_Mat.mat";
    private const string BalloonBluePrefabPath = BalloonsDir + "/AerialBalloon_Blue.prefab";

    private const string BalloonRedFbx = BalloonsDir + "/Balloon_Red_low.fbx";
    private const string BalloonRedAlb = BalloonsDir + "/Balloon_Red_Albedo.png";
    private const string BalloonRedNrm = BalloonsDir + "/Balloon_Red_Normal.png";
    private const string BalloonRedMatPath = BalloonsDir + "/Balloon_Red_Mat.mat";
    private const string BalloonRedPrefabPath = BalloonsDir + "/AerialBalloon_Red.prefab";

    // Hunyuan 3D V3.6 American Anti-Air Destroyer
    private const string WarshipDir = "Assets/AerialStage/US_AA_Warship";
    private const string WarshipFbx = WarshipDir + "/US_AA_Destroyer.fbx";
    private const string WarshipAlb = WarshipDir + "/US_AA_Destroyer_Albedo.png";
    private const string WarshipNrm = WarshipDir + "/US_AA_Destroyer_Normal.png";
    private const string WarshipMS = WarshipDir + "/US_AA_Destroyer_MetallicSmoothness.png";
    private const string WarshipMatPath = WarshipDir + "/US_AA_Destroyer_Mat.mat";
    private const string WarshipPrefabPath = WarshipDir + "/US_AA_Warship.prefab";

    // Pickups & Audio
    private const string ShieldPickupPrefabPath = "Assets/Prefabs/Game/Shield.prefab";
    private const string SpeedPickupPrefabPath = "Assets/Prefabs/Game/Speed.prefab";
    private const string ShahedEngineClipPath = "Assets/AerialStage/Audio/ShahedEngineLoop.wav";
    private const string AaMissileClipPath = "Assets/Sounds/SFX/Explosion/Missile Launch.mp3";

    [MenuItem("Tools/Endless In Sea/Install Stage 2 Aerial Combat (Shahed + Balloons + US AA Warship)")]
    public static void InstallAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== AerialStageInstaller Report ===");

        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new Exception("Universal Render Pipeline/Lit shader not found!");

            // 1. Shahed-136 3D Player Drone
            GameObject shahedPrefab = InstallShahed136(urpLit, sb);

            // 2. Sky Barrage Balloons (Blue & Red)
            GameObject balloonBluePrefab = InstallBalloon(
                "AerialBalloon_Blue", BalloonBlueFbx, BalloonBlueAlb, BalloonBlueNrm,
                BalloonBlueMatPath, BalloonBluePrefabPath, urpLit, sb);
            GameObject balloonRedPrefab = InstallBalloon(
                "AerialBalloon_Red", BalloonRedFbx, BalloonRedAlb, BalloonRedNrm,
                BalloonRedMatPath, BalloonRedPrefabPath, urpLit, sb);

            // 3. Hunyuan 3D American Anti-Air Warship
            GameObject warshipPrefab = InstallAmericanAAWarship(urpLit, sb);

            // 4. Wire everything cleanly into GameScene.unity
            WireIntoGameScene(shahedPrefab, balloonBluePrefab, balloonRedPrefab, warshipPrefab, sb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine("SUCCESS: Stage 2 (Shahed-136 + Sky Balloons + Hunyuan 3D US AA Warship) installed and wired cleanly!");
            Debug.Log("[AerialStageInstaller] SUCCESS!");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"ERROR: {ex.Message}\n{ex.StackTrace}");
            Debug.LogException(ex);
            throw;
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, sb.ToString());
        }
    }

    private static GameObject InstallShahed136(Shader urpLit, StringBuilder sb)
    {
        ConfigureModelImporter(ShahedFbx, readable: true, weldVertices: false);
        ConfigureTextureImporter(ShahedAlbedo, isNormal: false, isSrgb: true, webglMaxSize: 1024);
        ConfigureTextureImporter(ShahedNormal, isNormal: true, isSrgb: false, webglMaxSize: 1024);
        ConfigureTextureImporter(ShahedMS, isNormal: false, isSrgb: false, webglMaxSize: 1024);
        if (File.Exists(ShahedAO))
            ConfigureTextureImporter(ShahedAO, isNormal: false, isSrgb: false, webglMaxSize: 1024);

        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>(ShahedAlbedo);
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(ShahedNormal);
        Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(ShahedMS);
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(ShahedAO);

        Material mat = CreateOrUpdateUrpMaterial(
            ShahedMatPath, urpLit, alb, nrm, ms, ao,
            smoothnessScale: 0.78f, metallicFallback: 0.15f, smoothnessFallback: 0.45f);

        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ShahedFbx);
        if (fbx == null)
            throw new Exception($"Shahed-136 FBX not found at {ShahedFbx}");

        GameObject root = new GameObject("Shahed136_Player");
        GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        modelInst.name = "MeshModel";
        modelInst.transform.SetParent(root.transform, false);
        modelInst.transform.localPosition = Vector3.zero;
        modelInst.transform.localRotation = Quaternion.identity;
        modelInst.transform.localScale = Vector3.one;

        ApplyMaterialAndMeasure(modelInst, mat, out int verts, out int tris, out Bounds bounds);

        // Attach ShahedDroneController and pre-wire propeller + engine audio clip
        ShahedDroneController ctrl = root.AddComponent<ShahedDroneController>();
        Transform prop = FindChildRecursive(modelInst.transform, "Shahed136_Propeller")
                      ?? FindChildRecursive(modelInst.transform, "prop");
        AudioClip engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ShahedEngineClipPath);

        SerializedObject so = new SerializedObject(ctrl);
        SerializedProperty propField = so.FindProperty("propellerTransform");
        if (propField != null) propField.objectReferenceValue = prop;
        SerializedProperty clipField = so.FindProperty("engineLoopClip");
        if (clipField != null) clipField.objectReferenceValue = engineClip;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ShahedPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        ConfigureModelImporter(ShahedFbx, readable: false, weldVertices: false);

        sb.AppendLine($"Shahed136_Player: GPUVerts={verts}, Tris={tris}, BoundsSize={bounds.size}, Propeller={(prop != null ? prop.name : "NONE")}");
        return saved;
    }

    private static GameObject InstallBalloon(
        string prefabName,
        string fbxPath,
        string albedoPath,
        string normalPath,
        string matPath,
        string prefabPath,
        Shader urpLit,
        StringBuilder sb)
    {
        ConfigureModelImporter(fbxPath, readable: true, weldVertices: false);
        ConfigureTextureImporter(albedoPath, isNormal: false, isSrgb: true, webglMaxSize: 512);
        ConfigureTextureImporter(normalPath, isNormal: true, isSrgb: false, webglMaxSize: 512);

        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

        Material mat = CreateOrUpdateUrpMaterial(
            matPath, urpLit, alb, nrm, null, null,
            smoothnessScale: 0.55f, metallicFallback: 0.02f, smoothnessFallback: 0.55f);

        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
            throw new Exception($"Balloon FBX not found at {fbxPath}");

        GameObject root = new GameObject(prefabName);
        GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        modelInst.name = "MeshModel";
        modelInst.transform.SetParent(root.transform, false);
        modelInst.transform.localPosition = Vector3.zero;
        modelInst.transform.localRotation = Quaternion.identity;
        modelInst.transform.localScale = Vector3.one;

        ApplyMaterialAndMeasure(modelInst, mat, out int verts, out int tris, out Bounds bounds);

        // Center mesh visually around prefab origin so hit sphere matches balloon envelope cleanly
        if (bounds.size.sqrMagnitude > 0.0001f)
        {
            modelInst.transform.localPosition = -bounds.center;
        }

        root.AddComponent<AerialBalloonObstacle>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        ConfigureModelImporter(fbxPath, readable: false, weldVertices: false);

        sb.AppendLine($"{prefabName}: GPUVerts={verts}, Tris={tris}, BoundsSize={bounds.size}");
        return saved;
    }

    private static GameObject InstallAmericanAAWarship(Shader urpLit, StringBuilder sb)
    {
        if (!File.Exists(WarshipFbx))
            throw new Exception($"Hunyuan 3D US AA Warship FBX not found at {WarshipFbx}!");

        ConfigureModelImporter(WarshipFbx, readable: true, weldVertices: false);
        ConfigureTextureImporter(WarshipAlb, isNormal: false, isSrgb: true, webglMaxSize: 2048);
        ConfigureTextureImporter(WarshipNrm, isNormal: true, isSrgb: false, webglMaxSize: 2048);
        ConfigureTextureImporter(WarshipMS, isNormal: false, isSrgb: false, webglMaxSize: 1024);

        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>(WarshipAlb);
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(WarshipNrm);
        Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(WarshipMS);

        Material mat = CreateOrUpdateUrpMaterial(
            WarshipMatPath, urpLit, alb, nrm, ms, null,
            smoothnessScale: 0.84f, metallicFallback: 0.25f, smoothnessFallback: 0.45f);

        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(WarshipFbx);
        if (fbx == null)
            throw new Exception($"US AA Warship FBX GameObject failed to load at {WarshipFbx}");

        GameObject root = new GameObject("US_AA_Warship");
        GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        modelInst.name = "MeshModel";
        modelInst.transform.SetParent(root.transform, false);
        modelInst.transform.localPosition = Vector3.zero;
        modelInst.transform.localRotation = Quaternion.identity;
        modelInst.transform.localScale = Vector3.one;

        ApplyMaterialAndMeasure(modelInst, mat, out int verts, out int tris, out Bounds bounds);

        // Attach AmericanAAWarshipController and calibrate VLS / CIWS / Bridge offsets directly from actual mesh bounds!
        AmericanAAWarshipController ctrl = root.AddComponent<AmericanAAWarshipController>();

        float minZ = bounds.min.z;
        float maxZ = bounds.max.z;
        float lenZ = Mathf.Max(1f, maxZ - minZ);
        float maxY = Mathf.Max(2f, bounds.max.y);

        // Bow is at +Z, stern at -Z, waterline around Y=0
        Vector3 fwdVls = new Vector3(0f, maxY * 0.34f, minZ + lenZ * 0.78f);
        Vector3 aftVls = new Vector3(0f, maxY * 0.36f, minZ + lenZ * 0.26f);
        Vector3 ciwsPos = new Vector3(0f, maxY * 0.62f, minZ + lenZ * 0.62f);
        Vector3 bridgePos = new Vector3(0f, maxY * 0.56f, minZ + lenZ * 0.56f);

        SerializedObject so = new SerializedObject(ctrl);
        SetVec3(so, "forwardVlsLocalPos", fwdVls);
        SetVec3(so, "aftVlsLocalPos", aftVls);
        SetVec3(so, "ciwsMountLocalPos", ciwsPos);
        SetVec3(so, "bridgeImpactLocalPos", bridgePos);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, WarshipPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        ConfigureModelImporter(WarshipFbx, readable: false, weldVertices: false);

        sb.AppendLine(
            $"US_AA_Warship: GPUVerts={verts}, Tris={tris}, BoundsMin={bounds.min}, BoundsMax={bounds.max}, Size={bounds.size} | " +
            $"FwdVLS={fwdVls}, AftVLS={aftVls}, CIWS={ciwsPos}, Bridge={bridgePos}");
        return saved;
    }

    private static void WireIntoGameScene(
        GameObject shahedPrefab,
        GameObject balloonBluePrefab,
        GameObject balloonRedPrefab,
        GameObject warshipPrefab,
        StringBuilder sb)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        ShahedStageManager mgr = UnityEngine.Object.FindFirstObjectByType<ShahedStageManager>();
        if (mgr == null)
        {
            GameObject go = new GameObject("ShahedStageManager");
            mgr = go.AddComponent<ShahedStageManager>();
        }

        GameObject shieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShieldPickupPrefabPath);
        GameObject speedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpeedPickupPrefabPath);
        AudioClip engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ShahedEngineClipPath);
        AudioClip missileClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AaMissileClipPath);

        SerializedObject so = new SerializedObject(mgr);
        SetObj(so, "shahedPrefab", shahedPrefab);
        SetObj(so, "balloonBluePrefab", balloonBluePrefab);
        SetObj(so, "balloonRedPrefab", balloonRedPrefab);
        SetObj(so, "americanWarshipPrefab", warshipPrefab);
        SetObj(so, "shieldPickupPrefab", shieldPrefab);
        SetObj(so, "speedPickupPrefab", speedPrefab);
        SetObj(so, "shahedEngineClip", engineClip);
        SetObj(so, "aaMissileLaunchClip", missileClip);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        sb.AppendLine(
            $"GameScene.unity wired ShahedStageManager: shahed={(shahedPrefab != null)}, " +
            $"balloonBlue={(balloonBluePrefab != null)}, balloonRed={(balloonRedPrefab != null)}, " +
            $"warship={(warshipPrefab != null)}, shield={(shieldPrefab != null)}, speed={(speedPrefab != null)}, " +
            $"engineClip={(engineClip != null)}, aaClip={(missileClip != null)}");
    }

    private static void ConfigureModelImporter(string fbxPath, bool readable, bool weldVertices)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
            throw new Exception($"ModelImporter not found for {fbxPath}");

        importer.globalScale = 1.0f;
        importer.useFileScale = true;
        importer.importBlendShapes = false;
        importer.importVisibility = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.isReadable = readable;
        importer.meshCompression = ModelImporterMeshCompression.Low;
        importer.optimizeMeshPolygons = true;
        importer.optimizeMeshVertices = true;
        importer.weldVertices = weldVertices;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;

        importer.SaveAndReimport();
    }

    private static void ConfigureTextureImporter(string texPath, bool isNormal, bool isSrgb, int webglMaxSize)
    {
        TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (importer == null)
            throw new Exception($"TextureImporter not found for {texPath}");

        importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = isSrgb;
        importer.alphaSource = isNormal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = true;
        importer.streamingMipmaps = false;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        TextureImporterPlatformSettings webgl = importer.GetPlatformTextureSettings("WebGL");
        webgl.overridden = true;
        webgl.maxTextureSize = webglMaxSize;
        webgl.textureCompression = TextureImporterCompression.CompressedHQ;
        webgl.crunchedCompression = !isNormal;
        webgl.compressionQuality = isNormal ? 100 : 88;
        importer.SetPlatformTextureSettings(webgl);

        importer.SaveAndReimport();
    }

    private static Material CreateOrUpdateUrpMaterial(
        string matPath,
        Shader shader,
        Texture2D albedo,
        Texture2D normal,
        Texture2D metallicSmoothness,
        Texture2D occlusion,
        float smoothnessScale,
        float metallicFallback,
        float smoothnessFallback)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetFloat("_WorkflowMode", 1f); // Metallic workflow
        mat.SetFloat("_Surface", 0f);      // Opaque
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", albedo);

        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1.0f);
            mat.EnableKeyword("_NORMALMAP");
        }
        else
        {
            mat.DisableKeyword("_NORMALMAP");
        }

        if (metallicSmoothness != null)
        {
            mat.SetTexture("_MetallicGlossMap", metallicSmoothness);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", smoothnessScale);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        else
        {
            mat.SetTexture("_MetallicGlossMap", null);
            mat.SetFloat("_Metallic", metallicFallback);
            mat.SetFloat("_Smoothness", smoothnessFallback);
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (occlusion != null)
        {
            mat.SetTexture("_OcclusionMap", occlusion);
            mat.SetFloat("_OcclusionStrength", 0.85f);
            mat.EnableKeyword("_OCCLUSIONMAP");
        }

        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.enableInstancing = true;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ApplyMaterialAndMeasure(
        GameObject modelInst,
        Material mat,
        out int totalVerts,
        out int totalTris,
        out Bounds combinedBounds)
    {
        totalVerts = 0;
        totalTris = 0;
        combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshRenderer mr in modelInst.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

            if (!hasBounds)
            {
                combinedBounds = mr.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(mr.bounds);
            }
        }

        foreach (MeshFilter mf in modelInst.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh != null)
            {
                totalVerts += mf.sharedMesh.vertexCount;
                totalTris += mf.sharedMesh.triangles.Length / 3;
            }
        }
    }

    private static void SetObj(SerializedObject so, string fieldName, UnityEngine.Object value)
    {
        SerializedProperty p = so.FindProperty(fieldName);
        if (p == null)
            throw new Exception($"Serialized field '{fieldName}' not found on {so.targetObject.GetType().Name}!");
        p.objectReferenceValue = value;
    }

    private static void SetVec3(SerializedObject so, string fieldName, Vector3 value)
    {
        SerializedProperty p = so.FindProperty(fieldName);
        if (p == null)
            throw new Exception($"Serialized field '{fieldName}' not found on {so.targetObject.GetType().Name}!");
        p.vector3Value = value;
    }

    private static Transform FindChildRecursive(Transform root, string nameContains)
    {
        if (root == null) return null;
        if (root.name.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) >= 0)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), nameContains);
            if (found != null) return found;
        }
        return null;
    }
}
