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
///   - Shahed-136 3D flight model + PBR URP/Lit material + Shahed136_Player.prefab (with health & auto-regen)
///   - Authentic Blue Shield Balloon (Balloon_Blue + shield_Box) -> AerialBalloon_Shield.prefab
///   - Authentic Red Bomb Balloon (Balloon_Red + Bomb_Box) -> AerialBalloon_Bomb.prefab
///   - Authentic Boost Carrier (Drone_Carier + Boost_Box) -> AerialCarrier_Boost.prefab
///   - Hunyuan 3D V3.6 + Blender optimized US Navy Anti-Air Destroyer + calibrated weapon mounts -> US_AA_Warship.prefab
///   - Final Oil Tanker Target (OilTanker_HorizonProp.prefab) wired into ShahedStageManager in GameScene.unity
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

    // Sky Balloons + Hanging Boxes (from 3D Shahed project)
    private const string BalloonsDir = "Assets/AerialStage/Balloons";
    private const string BalloonBlueFbx = BalloonsDir + "/Balloon_Blue_low.fbx";
    private const string BalloonBlueAlb = BalloonsDir + "/Balloon_Blue_Albedo.png";
    private const string BalloonBlueNrm = BalloonsDir + "/Balloon_Blue_Normal.png";
    private const string BalloonBlueMatPath = BalloonsDir + "/Balloon_Blue_Mat.mat";
    private const string ShieldBalloonPrefabPath = BalloonsDir + "/AerialBalloon_Shield.prefab";

    private const string BalloonRedFbx = BalloonsDir + "/Balloon_Red_low.fbx";
    private const string BalloonRedAlb = BalloonsDir + "/Balloon_Red_Albedo.png";
    private const string BalloonRedNrm = BalloonsDir + "/Balloon_Red_Normal.png";
    private const string BalloonRedMatPath = BalloonsDir + "/Balloon_Red_Mat.mat";
    private const string BombBalloonPrefabPath = BalloonsDir + "/AerialBalloon_Bomb.prefab";

    // Pickups & Hanging Boxes
    private const string PickupsDir = "Assets/AerialStage/Pickups";
    private const string ShieldBoxFbx = PickupsDir + "/shield_Box/shield_Box_low.fbx";
    private const string ShieldBoxAlb = PickupsDir + "/shield_Box/shield_Box_Albedo.png";
    private const string ShieldBoxNrm = PickupsDir + "/shield_Box/shield_Box_Normal.png";
    private const string ShieldBoxMS = PickupsDir + "/shield_Box/shield_Box_MetallicSmoothness.png";
    private const string ShieldBoxMatPath = PickupsDir + "/shield_Box/ShieldBox_Mat.mat";

    private const string BombBoxFbx = PickupsDir + "/Bomb_Box/Bomb_Box_low.fbx";
    private const string BombBoxAlb = PickupsDir + "/Bomb_Box/Bomb_Box_Albedo.png";
    private const string BombBoxNrm = PickupsDir + "/Bomb_Box/Bomb_Box_Normal.png";
    private const string BombBoxMS = PickupsDir + "/Bomb_Box/Bomb_Box_MetallicSmoothness.png";
    private const string BombBoxMatPath = PickupsDir + "/Bomb_Box/BombBox_Mat.mat";

    private const string BoostBoxFbx = PickupsDir + "/Boost_Box/Boost_Box_low.fbx";
    private const string BoostBoxAlb = PickupsDir + "/Boost_Box/Boost_Box_Albedo.png";
    private const string BoostBoxNrm = PickupsDir + "/Boost_Box/Boost_Box_Normal.png";
    private const string BoostBoxMS = PickupsDir + "/Boost_Box/Boost_Box_MetallicSmoothness.png";
    private const string BoostBoxMatPath = PickupsDir + "/Boost_Box/BoostBox_Mat.mat";

    private const string CarrierFbx = PickupsDir + "/Drone_Carier/Drone_Carier_low.fbx";
    private const string CarrierAlb = PickupsDir + "/Drone_Carier/Drone_Carier_Albedo.png";
    private const string CarrierNrm = PickupsDir + "/Drone_Carier/Drone_Carier_Normal.png";
    private const string CarrierMatPath = PickupsDir + "/Drone_Carier/DroneCarrier_Mat.mat";
    private const string BoostCarrierPrefabPath = PickupsDir + "/AerialCarrier_Boost.prefab";

    // Hunyuan 3D V3.6 American Anti-Air Destroyer
    private const string WarshipDir = "Assets/AerialStage/US_AA_Warship";
    private const string WarshipFbx = WarshipDir + "/US_AA_Destroyer.fbx";
    private const string WarshipAlb = WarshipDir + "/US_AA_Destroyer_Albedo.png";
    private const string WarshipNrm = WarshipDir + "/US_AA_Destroyer_Normal.png";
    private const string WarshipMS = WarshipDir + "/US_AA_Destroyer_MetallicSmoothness.png";
    private const string WarshipMatPath = WarshipDir + "/US_AA_Destroyer_Mat.mat";
    private const string WarshipPrefabPath = WarshipDir + "/US_AA_Warship.prefab";

    // Final Oil Tanker Target & Audio
    private const string FinalOilTankerPrefabPath = "Assets/PersianGulf/Props3D/OilTanker/OilTanker_HorizonProp.prefab";
    private const string ShahedEngineClipPath = "Assets/AerialStage/Audio/ShahedEngineLoop.wav";
    private const string AaMissileClipPath = "Assets/Sounds/SFX/Explosion/Missile Launch.mp3";

    [MenuItem("Tools/Endless In Sea/Install Stage 2 Aerial Combat (Shahed + Balloons + US AA Warship + Oil Tanker)")]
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

            // 1. Shahed-136 3D Player Drone (with health & auto-regen defaults)
            GameObject shahedPrefab = InstallShahed136(urpLit, sb);

            // 2. Authentic Blue Shield Balloon (Balloon_Blue + hanging shield_Box) — upright, snug clamp fit!
            GameObject shieldBalloonPrefab = InstallCompositeAerialAssembly(
                prefabName: "AerialBalloon_Shield",
                prefabPath: ShieldBalloonPrefabPath,
                topFbxPath: BalloonBlueFbx, topAlbPath: BalloonBlueAlb, topNrmPath: BalloonBlueNrm, topMsPath: null, topMatPath: BalloonBlueMatPath,
                topTargetWidth: 3.35f,
                boxFbxPath: ShieldBoxFbx, boxAlbPath: ShieldBoxAlb, boxNrmPath: ShieldBoxNrm, boxMsPath: ShieldBoxMS, boxMatPath: ShieldBoxMatPath,
                boxTargetWidth: 1.65f,
                verticalGap: 0.34f,
                isHazardBalloon: false,
                ensureTopTallAlongY: true,
                urpLit: urpLit,
                sb: sb);

            // 3. Authentic Red Bomb Balloon (Balloon_Red + hanging Bomb_Box) — upright, snug clamp fit!
            GameObject bombBalloonPrefab = InstallCompositeAerialAssembly(
                prefabName: "AerialBalloon_Bomb",
                prefabPath: BombBalloonPrefabPath,
                topFbxPath: BalloonRedFbx, topAlbPath: BalloonRedAlb, topNrmPath: BalloonRedNrm, topMsPath: null, topMatPath: BalloonRedMatPath,
                topTargetWidth: 3.35f,
                boxFbxPath: BombBoxFbx, boxAlbPath: BombBoxAlb, boxNrmPath: BombBoxNrm, boxMsPath: BombBoxMS, boxMatPath: BombBoxMatPath,
                boxTargetWidth: 1.65f,
                verticalGap: 0.34f,
                isHazardBalloon: true,
                ensureTopTallAlongY: true,
                urpLit: urpLit,
                sb: sb);

            // 4. Authentic Speed Boost Carrier (Drone_Carier + hanging Boost_Box) — flush under drone belly!
            GameObject boostCarrierPrefab = InstallCompositeAerialAssembly(
                prefabName: "AerialCarrier_Boost",
                prefabPath: BoostCarrierPrefabPath,
                topFbxPath: CarrierFbx, topAlbPath: CarrierAlb, topNrmPath: CarrierNrm, topMsPath: null, topMatPath: CarrierMatPath,
                topTargetWidth: 3.20f,
                boxFbxPath: BoostBoxFbx, boxAlbPath: BoostBoxAlb, boxNrmPath: BoostBoxNrm, boxMsPath: BoostBoxMS, boxMatPath: BoostBoxMatPath,
                boxTargetWidth: 1.65f,
                verticalGap: 0.44f,
                isHazardBalloon: false,
                ensureTopTallAlongY: false,
                urpLit: urpLit,
                sb: sb);

            // 5. Hunyuan 3D American Anti-Air Warship
            GameObject warshipPrefab = InstallAmericanAAWarship(urpLit, sb);

            // 6. Wire everything cleanly into GameScene.unity (including Final Oil Tanker Target & balanced tuning!)
            WireIntoGameScene(shahedPrefab, shieldBalloonPrefab, bombBalloonPrefab, boostCarrierPrefab, warshipPrefab, sb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine("SUCCESS: Stage 2 (Shahed-136 + Shield/Bomb Balloons + Boost Carrier + US AA Warship + Final Oil Tanker) installed!");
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

        ShahedDroneController ctrl = root.AddComponent<ShahedDroneController>();
        Transform prop = FindChildRecursive(modelInst.transform, "Shahed136_Propeller")
                      ?? FindChildRecursive(modelInst.transform, "prop");
        AudioClip engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ShahedEngineClipPath);

        SerializedObject so = new SerializedObject(ctrl);
        SetObj(so, "propellerTransform", prop);
        SetObj(so, "engineLoopClip", engineClip);
        SetFloat(so, "maxHealth", 100f);
        SetFloat(so, "regenDelaySeconds", 2.4f);
        SetFloat(so, "regenRatePerSecond", 18f);
        SetFloat(so, "hitInvulnerabilitySeconds", 0.72f);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ShahedPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        ConfigureModelImporter(ShahedFbx, readable: false, weldVertices: false);

        sb.AppendLine($"Shahed136_Player: GPUVerts={verts}, Tris={tris}, BoundsSize={bounds.size}, Propeller={(prop != null ? prop.name : "NONE")}");
        return saved;
    }

    private static GameObject InstallCompositeAerialAssembly(
        string prefabName,
        string prefabPath,
        string topFbxPath, string topAlbPath, string topNrmPath, string topMsPath, string topMatPath,
        float topTargetWidth,
        string boxFbxPath, string boxAlbPath, string boxNrmPath, string boxMsPath, string boxMatPath,
        float boxTargetWidth,
        float verticalGap,
        bool isHazardBalloon,
        bool ensureTopTallAlongY,
        Shader urpLit,
        StringBuilder sb)
    {
        ConfigureModelImporter(topFbxPath, readable: true, weldVertices: false);
        ConfigureTextureImporter(topAlbPath, isNormal: false, isSrgb: true, webglMaxSize: 512);
        if (!string.IsNullOrEmpty(topNrmPath) && File.Exists(topNrmPath))
            ConfigureTextureImporter(topNrmPath, isNormal: true, isSrgb: false, webglMaxSize: 512);
        if (!string.IsNullOrEmpty(topMsPath) && File.Exists(topMsPath))
            ConfigureTextureImporter(topMsPath, isNormal: false, isSrgb: false, webglMaxSize: 512);

        ConfigureModelImporter(boxFbxPath, readable: true, weldVertices: false);
        ConfigureTextureImporter(boxAlbPath, isNormal: false, isSrgb: true, webglMaxSize: 512);
        if (!string.IsNullOrEmpty(boxNrmPath) && File.Exists(boxNrmPath))
            ConfigureTextureImporter(boxNrmPath, isNormal: true, isSrgb: false, webglMaxSize: 512);
        if (!string.IsNullOrEmpty(boxMsPath) && File.Exists(boxMsPath))
            ConfigureTextureImporter(boxMsPath, isNormal: false, isSrgb: false, webglMaxSize: 512);

        Material topMat = CreateOrUpdateUrpMaterial(
            topMatPath, urpLit,
            AssetDatabase.LoadAssetAtPath<Texture2D>(topAlbPath),
            !string.IsNullOrEmpty(topNrmPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(topNrmPath) : null,
            !string.IsNullOrEmpty(topMsPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(topMsPath) : null,
            null, smoothnessScale: 0.62f, metallicFallback: 0.08f, smoothnessFallback: 0.52f);

        Material boxMat = CreateOrUpdateUrpMaterial(
            boxMatPath, urpLit,
            AssetDatabase.LoadAssetAtPath<Texture2D>(boxAlbPath),
            !string.IsNullOrEmpty(boxNrmPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(boxNrmPath) : null,
            !string.IsNullOrEmpty(boxMsPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(boxMsPath) : null,
            null, smoothnessScale: 0.78f, metallicFallback: 0.25f, smoothnessFallback: 0.55f);

        GameObject topFbx = AssetDatabase.LoadAssetAtPath<GameObject>(topFbxPath);
        GameObject boxFbx = AssetDatabase.LoadAssetAtPath<GameObject>(boxFbxPath);
        if (topFbx == null) throw new Exception($"Top FBX not found at {topFbxPath}");
        if (boxFbx == null) throw new Exception($"Box FBX not found at {boxFbxPath}");

        GameObject root = new GameObject(prefabName);
        GameObject assembly = new GameObject("VisualAssembly");
        assembly.transform.SetParent(root.transform, false);

        // Preserve native FBX root rotation inside a clean pivot (NEVER stomp Blender -90 deg X upright conversion!)
        GameObject topPivot = new GameObject("CarrierTopPivot");
        topPivot.transform.SetParent(assembly.transform, false);
        GameObject topInst = (GameObject)PrefabUtility.InstantiatePrefab(topFbx);
        topInst.name = "CarrierTop";
        topInst.transform.SetParent(topPivot.transform, false);
        topInst.transform.localPosition = Vector3.zero;
        topInst.transform.localScale = Vector3.one;
        // NOTE: Keep topInst.transform.localRotation untouched so FBX Z-up -> Y-up stays upright!

        ApplyMaterialAndMeasure(topPivot, topMat, out int tv, out int tt, out Bounds topB);

        // Safety check: if a tall sky balloon ever came in lying horizontally along Z or X, stand it upright cleanly!
        if (ensureTopTallAlongY && topB.size.z > topB.size.y * 1.25f)
        {
            topPivot.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ApplyMaterialAndMeasure(topPivot, topMat, out tv, out tt, out topB);
        }
        else if (ensureTopTallAlongY && topB.size.x > topB.size.y * 1.25f)
        {
            topPivot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            ApplyMaterialAndMeasure(topPivot, topMat, out tv, out tt, out topB);
        }

        float topMaxXZ = Mathf.Max(0.001f, Mathf.Max(topB.size.x, topB.size.z));
        float topScale = topTargetWidth / topMaxXZ;
        topPivot.transform.localScale = Vector3.one * topScale;
        topPivot.transform.localPosition = new Vector3(-topB.center.x * topScale, -topB.min.y * topScale, -topB.center.z * topScale);
        float topHeight = topB.size.y * topScale;

        // Instantiate & normalize hanging Shield / Bomb / Boost Box inside its own neutral pivot
        GameObject boxPivot = new GameObject("PayloadBoxPivot");
        boxPivot.transform.SetParent(assembly.transform, false);
        GameObject boxInst = (GameObject)PrefabUtility.InstantiatePrefab(boxFbx);
        boxInst.name = "PayloadBox";
        boxInst.transform.SetParent(boxPivot.transform, false);
        boxInst.transform.localPosition = Vector3.zero;
        boxInst.transform.localScale = Vector3.one;

        ApplyMaterialAndMeasure(boxPivot, boxMat, out int bv, out int bt, out Bounds boxB);

        float boxMaxXZ = Mathf.Max(0.001f, Mathf.Max(boxB.size.x, boxB.size.z));
        float boxScale = boxTargetWidth / boxMaxXZ;
        boxPivot.transform.localScale = Vector3.one * boxScale;
        float boxHeight = boxB.size.y * boxScale;
        boxPivot.transform.localPosition = new Vector3(
            -boxB.center.x * boxScale,
            verticalGap - boxB.max.y * boxScale,
            -boxB.center.z * boxScale);

        // Center the full upright Balloon + Box assembly cleanly around root local origin (0, 0, 0)
        float totalMinY = verticalGap - boxHeight;
        float totalMaxY = topHeight;
        float midY = (totalMinY + totalMaxY) * 0.5f;
        assembly.transform.localPosition = new Vector3(0f, -midY, 0f);

        if (isHazardBalloon)
            root.AddComponent<AerialBalloonObstacle>();
        else
            root.AddComponent<AerialStagePickup>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        ConfigureModelImporter(topFbxPath, readable: false, weldVertices: false);
        ConfigureModelImporter(boxFbxPath, readable: false, weldVertices: false);

        Debug.Log($"[AerialStageInstaller] {prefabName}: Tris={tt + bt}, TopRawSize={topB.size}, TopH={topHeight:F2}m, BoxH={boxHeight:F2}m, TotalH={totalMaxY - totalMinY:F2}m");
        sb.AppendLine($"{prefabName}: Tris={tt + bt}, TopRawSize={topB.size}, TopH={topHeight:F2}m, BoxH={boxHeight:F2}m, TotalH={totalMaxY - totalMinY:F2}m");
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

        AmericanAAWarshipController ctrl = root.AddComponent<AmericanAAWarshipController>();

        float minZ = bounds.min.z;
        float maxZ = bounds.max.z;
        float lenZ = Mathf.Max(1f, maxZ - minZ);
        float maxY = Mathf.Max(2f, bounds.max.y);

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

        sb.AppendLine($"US_AA_Warship: GPUVerts={verts}, Tris={tris}, Size={bounds.size}");
        return saved;
    }

    private static void WireIntoGameScene(
        GameObject shahedPrefab,
        GameObject shieldBalloonPrefab,
        GameObject bombBalloonPrefab,
        GameObject boostCarrierPrefab,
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

        GameObject oilTankerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FinalOilTankerPrefabPath);
        AudioClip engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ShahedEngineClipPath);
        AudioClip missileClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AaMissileClipPath);

        SerializedObject so = new SerializedObject(mgr);
        SetObj(so, "shahedPrefab", shahedPrefab);
        SetObj(so, "balloonBluePrefab", shieldBalloonPrefab);
        SetObj(so, "balloonRedPrefab", bombBalloonPrefab);
        SetObj(so, "americanWarshipPrefab", warshipPrefab);
        SetObj(so, "finalOilTankerPrefab", oilTankerPrefab);
        SetObj(so, "shieldPickupPrefab", shieldBalloonPrefab);
        SetObj(so, "speedPickupPrefab", boostCarrierPrefab);
        SetObj(so, "shahedEngineClip", engineClip);
        SetObj(so, "aaMissileLaunchClip", missileClip);

        // Push rebalanced Stage 2 pacing & damage tuning into GameScene.unity cleanly!
        SetFloat(so, "stageDurationSeconds", 75f);
        SetFloat(so, "courseLengthMeters", 900f);
        SetFloat(so, "baseAirSpeed", 19.5f);
        SetFloat(so, "boostAirSpeedMultiplier", 1.55f);
        SetFloat(so, "chaseBoostFov", 73f);
        SetFloat(so, "ciwsFlakDamage", 18f);
        SetFloat(so, "aaMissileDamage", 32f);
        SetFloat(so, "balloonCollisionDamage", 28f);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        sb.AppendLine(
            $"GameScene.unity wired ShahedStageManager: shahed={(shahedPrefab != null)}, " +
            $"shieldBalloon={(shieldBalloonPrefab != null)}, bombBalloon={(bombBalloonPrefab != null)}, " +
            $"boostCarrier={(boostCarrierPrefab != null)}, warship={(warshipPrefab != null)}, " +
            $"oilTanker={(oilTankerPrefab != null)}, engineClip={(engineClip != null)}, aaClip={(missileClip != null)}");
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

        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetFloat("_Surface", 0f);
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
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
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

    private static void SetFloat(SerializedObject so, string fieldName, float value)
    {
        SerializedProperty p = so.FindProperty(fieldName);
        if (p == null)
            throw new Exception($"Serialized field '{fieldName}' not found on {so.targetObject.GetType().Name}!");
        p.floatValue = value;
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
