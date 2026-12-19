using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Full-color Persian Gulf & Strait of Hormuz world transformation builder:
/// 1. Colorizes the entire world (sunlit turquoise Persian Gulf ocean shader, bright azure sky,
///    warm daylight, colored military USV/Speedboat, yellow-black channel buoys, gold coins,
///    crimson naval mines, cyan shields, orange speed boosts, detailed colored target warship).
/// 2. Pushes flanking wooden Persian Gulf Lenj (لنج) boats, coastal capes, and outer cliffs
///    much farther out on both sides for a wide, panoramic Strait of Hormuz corridor.
/// 3. Builds iconic distant Persian Gulf islands (Qeshm, Kish, Hormuz, Larak & Hengam) plus
///    the sweeping Hormozgan/Zagros coastal mountain range and distant tankers managed by
///    PersianGulfHorizonManager with rigid heading sync and nautical parallax.
/// </summary>
public static class PersianGulfWorldBuilder
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ChunkPrefabPath = "Assets/Prefabs/Game/Chunk.prefab";
    private const string PgRoot = "Assets/PersianGulf";
    private const string PgMatFolder = "Assets/PersianGulf/Materials";
    private const string PgMeshFolder = "Assets/PersianGulf/Meshes";
    private const string LegacyMatFolder = "Assets/GreyscaleSea/Materials";
    private const string LegacyMeshFolder = "Assets/GreyscaleSea/Meshes";
    private const string ReportPath = "Temp/persian_gulf_build_report.txt";

    private const string CurvedLitShaderName = "EndlessInSea/URP Curved Sea Lit";
    private const string CurvedWaterShaderName = "EndlessInSea/URP Curved Persian Gulf Water";

    private const float SeaLevelY = -3f;
    private const float ChunkRootY = -1.3f;
    private const float ChunkWaterLocalY = SeaLevelY - ChunkRootY; // -1.7f -> world Y = -3.0f
    private const float ChunkLength = 200f;

    // Shaders
    private static Shader shaderCurvedLit;
    private static Shader shaderCurvedWater;

    // Curved World Materials (_CurvatureScale = 1)
    private static Material matWater;
    private static Material matSandstoneLight;
    private static Material matSandstoneOchre;
    private static Material matHormuzRed;
    private static Material matCoastalRockDark;
    private static Material matKishSand;
    private static Material matWhitePlaster;
    private static Material matPalmGreen;

    private static Material matLenjWoodHull;
    private static Material matLenjWoodDeck;
    private static Material matLenjTrimTeal;
    private static Material matLenjTrimRed;

    private static Material matBuoyYellow;
    private static Material matBuoyDark;
    private static Material matBuoyBeaconGlow;

    private static Material matNavalOlive;
    private static Material matNavalOliveLight;
    private static Material matNavalGunmetal;
    private static Material matNavalSteelMid;
    private static Material matNavalSteelLight;
    private static Material matWindshieldGlass;
    private static Material matWarshipWaterlineRed;

    private static Material matMineBody;
    private static Material matMineRedHazard;
    private static Material matCoinGold;
    private static Material matShieldCyan;
    private static Material matSpeedOrange;
    private static Material matShieldGlass;
    private static Material matWakeTrail;

    private static Material matFlagGreen;
    private static Material matFlagWhite;
    private static Material matFlagRed;

    // Rigid Horizon Materials (_CurvatureScale = 0 — rotated rigidly by PersianGulfHorizonManager)
    private static Material matHorizSandstoneLight;
    private static Material matHorizSandstoneOchre;
    private static Material matHorizHormuzRed;
    private static Material matHorizHormuzSaffron;
    private static Material matHorizKishSand;
    private static Material matHorizZagros;
    private static Material matHorizWhite;
    private static Material matHorizPalmGreen;
    private static Material matHorizBeaconGlow;
    private static Material matHorizTankerHull;
    private static Material matHorizTankerRed;

    // Skybox
    private static Material matSkybox;

    // Procedural Sculpted Meshes
    private static Mesh meshSeaPlane;
    private static Mesh meshCoastalRock;
    private static Mesh meshSandbarIslet;
    private static Mesh meshLenjHull;
    private static Mesh meshFrigateHull;
    private static Mesh meshQeshmMesa;
    private static Mesh meshHormuzPeaks;
    private static Mesh meshKishPlateau;
    private static Mesh meshZagrosRange;

    // Prefabs
    private static GameObject obstaclePrefab;
    private static GameObject shieldPrefab;
    private static GameObject speedPrefab;
    private static GameObject coinPrefab;
    private static GameObject missilePrefab;
    private static GameObject turretPrefab;

    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Build Persian Gulf & Strait of Hormuz World")]
    public static void BuildPersianGulfWorld()
    {
        report = new StringBuilder();
        Log("Starting Persian Gulf & Strait of Hormuz Full-Color World Build...");

        try
        {
            EnsureFolders();
            LoadShaders();
            BuildAllMaterials();
            BuildAllProceduralMeshes();
            ColorizeGamePrefabs();
            RebuildChunkPrefabPersianGulf();
            RebuildGameScenePersianGulf();

            SeaWorldCurvatureController.ClearGlobalShaderValues();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("SUCCESS: Persian Gulf & Strait of Hormuz full-color world built cleanly!");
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
        Debug.Log("[PersianGulf] " + msg);
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "PersianGulf");
        CreateFolderIfMissing(PgRoot, "Materials");
        CreateFolderIfMissing(PgRoot, "Meshes");
        CreateFolderIfMissing("Assets", "GreyscaleSea");
        CreateFolderIfMissing("Assets/GreyscaleSea", "Materials");
        CreateFolderIfMissing("Assets/GreyscaleSea", "Meshes");
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        string full = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static void LoadShaders()
    {
        shaderCurvedLit = Shader.Find(CurvedLitShaderName);
        shaderCurvedWater = Shader.Find(CurvedWaterShaderName);

        if (shaderCurvedLit == null)
            throw new Exception($"Shader '{CurvedLitShaderName}' not found or failed to compile!");
        if (shaderCurvedWater == null)
            throw new Exception($"Shader '{CurvedWaterShaderName}' not found or failed to compile!");
    }

    // =========================================================================
    // 1. Curated Persian Gulf & Strait of Hormuz Color Materials
    // =========================================================================

    private static void BuildAllMaterials()
    {
        // Animated Turquoise Persian Gulf Ocean Water (delegated to PersianGulfWaterUpgrader for 512px normal + foam!)
        PersianGulfWaterUpgrader.ApplyToWaterMaterial();
        matWater = AssetDatabase.LoadAssetAtPath<Material>($"{LegacyMatFolder}/SeaSurface_Gray.mat");

        // Bright Sunlit Persian Gulf Daytime Skybox
        Shader skyShader = Shader.Find("Skybox/Procedural");
        matSkybox = LoadOrCreateMat($"{LegacyMatFolder}/GreyscaleSkybox.mat", skyShader);
        if (matSkybox.HasProperty("_SunSize")) matSkybox.SetFloat("_SunSize", 0.042f);
        if (matSkybox.HasProperty("_SunSizeConvergence")) matSkybox.SetFloat("_SunSizeConvergence", 7.2f);
        if (matSkybox.HasProperty("_AtmosphereThickness")) matSkybox.SetFloat("_AtmosphereThickness", 0.68f);
        if (matSkybox.HasProperty("_SkyTint")) matSkybox.SetColor("_SkyTint", new Color(0.26f, 0.56f, 0.88f, 1f));
        if (matSkybox.HasProperty("_GroundColor")) matSkybox.SetColor("_GroundColor", new Color(0.56f, 0.78f, 0.90f, 1f));
        if (matSkybox.HasProperty("_Exposure")) matSkybox.SetFloat("_Exposure", 1.24f);
        EditorUtility.SetDirty(matSkybox);

        // Curved Terrain & Architecture
        matSandstoneLight  = MakeCurvedLit($"{PgMatFolder}/PG_SandstoneLight.mat",  Hex("#D8B480"), 0.02f, 0.14f, Color.black, 1f);
        matSandstoneOchre  = MakeCurvedLit($"{PgMatFolder}/PG_SandstoneOchre.mat",  Hex("#BA8552"), 0.02f, 0.12f, Color.black, 1f);
        matHormuzRed       = MakeCurvedLit($"{PgMatFolder}/PG_HormuzRedRock.mat",   Hex("#B04835"), 0.03f, 0.15f, Color.black, 1f);
        matCoastalRockDark = MakeCurvedLit($"{PgMatFolder}/PG_CoastalRockDark.mat", Hex("#6E5442"), 0.04f, 0.12f, Color.black, 1f);
        matKishSand        = MakeCurvedLit($"{PgMatFolder}/PG_KishCoralSand.mat",   Hex("#EBD8B2"), 0.01f, 0.16f, Color.black, 1f);
        matWhitePlaster    = MakeCurvedLit($"{PgMatFolder}/PG_WhitePlaster.mat",    Hex("#F0F2EE"), 0.04f, 0.28f, Color.black, 1f);
        matPalmGreen       = MakeCurvedLit($"{PgMatFolder}/PG_PalmGreen.mat",       Hex("#3C7A35"), 0.02f, 0.18f, Color.black, 1f);

        // Traditional Wooden Persian Gulf Lenj (لنج) Materials
        matLenjWoodHull = MakeCurvedLit($"{PgMatFolder}/PG_LenjWoodHull.mat", Hex("#7A4522"), 0.05f, 0.34f, Color.black, 1f);
        matLenjWoodDeck = MakeCurvedLit($"{PgMatFolder}/PG_LenjWoodDeck.mat", Hex("#B88C5A"), 0.02f, 0.22f, Color.black, 1f);
        matLenjTrimTeal = MakeCurvedLit($"{PgMatFolder}/PG_LenjTrimTeal.mat", Hex("#147D8C"), 0.10f, 0.45f, Color.black, 1f);
        matLenjTrimRed  = MakeCurvedLit($"{PgMatFolder}/PG_LenjTrimRed.mat",  Hex("#A62C26"), 0.10f, 0.40f, Color.black, 1f);

        // Channel Buoys (vivid maritime yellow & dark navy base + amber glow beacon, matching reference)
        matBuoyYellow     = MakeCurvedLit($"{PgMatFolder}/PG_BuoyYellow.mat",     Hex("#F2B807"), 0.12f, 0.54f, Color.black, 1f);
        matBuoyDark       = MakeCurvedLit($"{PgMatFolder}/PG_BuoyDark.mat",       Hex("#1C242D"), 0.24f, 0.40f, Color.black, 1f);
        matBuoyBeaconGlow = MakeCurvedLit($"{PgMatFolder}/PG_BuoyBeaconGlow.mat", Hex("#FFC42E"), 0.05f, 0.72f, new Color(1.0f, 0.58f, 0.08f, 1f) * 0.95f, 1f);

        // Naval Combat Vessels & Warships
        matNavalOlive          = MakeCurvedLit($"{PgMatFolder}/PG_NavalOlive.mat",          Hex("#3F4C39"), 0.28f, 0.44f, Color.black, 1f);
        matNavalOliveLight     = MakeCurvedLit($"{PgMatFolder}/PG_NavalOliveLight.mat",     Hex("#5C6A54"), 0.24f, 0.46f, Color.black, 1f);
        matNavalGunmetal       = MakeCurvedLit($"{PgMatFolder}/PG_NavalGunmetal.mat",       Hex("#242B32"), 0.45f, 0.50f, Color.black, 1f);
        matNavalSteelMid       = MakeCurvedLit($"{PgMatFolder}/PG_NavalSteelMid.mat",       Hex("#5D6B78"), 0.36f, 0.46f, Color.black, 1f);
        matNavalSteelLight     = MakeCurvedLit($"{PgMatFolder}/PG_NavalSteelLight.mat",     Hex("#8C9AA6"), 0.30f, 0.50f, Color.black, 1f);
        matWindshieldGlass     = MakeCurvedLit($"{PgMatFolder}/PG_WindshieldGlass.mat",     Hex("#123654"), 0.15f, 0.88f, new Color(0.04f, 0.16f, 0.28f, 1f), 1f);
        matWarshipWaterlineRed = MakeCurvedLit($"{PgMatFolder}/PG_WarshipWaterlineRed.mat", Hex("#8E2523"), 0.15f, 0.36f, Color.black, 1f);

        // Obstacles & Pickups (crisp color coding over turquoise sea)
        matMineBody      = MakeCurvedLit($"{PgMatFolder}/PG_MineBody.mat",      Hex("#1E2329"), 0.45f, 0.38f, Color.black, 1f);
        matMineRedHazard = MakeCurvedLit($"{PgMatFolder}/PG_MineRedHazard.mat", Hex("#DF2B2B"), 0.18f, 0.52f, new Color(0.45f, 0.04f, 0.04f, 1f), 1f);
        matCoinGold      = MakeCurvedLit($"{PgMatFolder}/PG_CoinGold.mat",      Hex("#F7C631"), 0.78f, 0.82f, new Color(0.32f, 0.22f, 0.02f, 1f), 1f);
        // Vivid glowing Emerald-Green Shield material (pops unmistakably against turquoise Persian Gulf water!)
        matShieldCyan    = MakeCurvedLit($"{PgMatFolder}/PG_ShieldCyan.mat",    Hex("#18F29A"), 0.12f, 0.85f, new Color(0.06f, 0.88f, 0.48f, 1f), 1f);
        matSpeedOrange   = MakeCurvedLit($"{PgMatFolder}/PG_SpeedOrange.mat",   Hex("#FF6E1A"), 0.18f, 0.68f, new Color(0.62f, 0.22f, 0.02f, 1f), 1f);

        // Tri-color Naval Flag Materials
        matFlagGreen = MakeCurvedLit($"{PgMatFolder}/PG_FlagGreen.mat", Hex("#239F40"), 0.02f, 0.25f, Color.black, 1f);
        matFlagWhite = MakeCurvedLit($"{PgMatFolder}/PG_FlagWhite.mat", Hex("#F7F8FA"), 0.02f, 0.25f, Color.black, 1f);
        matFlagRed   = MakeCurvedLit($"{PgMatFolder}/PG_FlagRed.mat",   Hex("#DA0000"), 0.02f, 0.25f, Color.black, 1f);

        // Upgrade legacy shared materials so nothing stays flat greyscale
        MakeCurvedLit($"{LegacyMatFolder}/HullDark_Gray.mat",    Hex("#2A343D"), 0.34f, 0.46f, Color.black, 1f);
        MakeCurvedLit($"{LegacyMatFolder}/HullMid_Gray.mat",     Hex("#5C6B78"), 0.30f, 0.48f, Color.black, 1f);
        MakeCurvedLit($"{LegacyMatFolder}/HullLight_Gray.mat",   Hex("#97A5B0"), 0.24f, 0.52f, Color.black, 1f);
        MakeCurvedLit($"{LegacyMatFolder}/AccentBright_Gray.mat", Hex("#F7C631"), 0.45f, 0.72f, new Color(0.25f, 0.16f, 0.02f, 1f), 1f);
        MakeCurvedLit($"{LegacyMatFolder}/HazardBlack_Gray.mat", Hex("#1F252B"), 0.40f, 0.36f, Color.black, 1f);

        // Translucent Tactical Cyan-Emerald Shield Bubble (crisp rim, clear view of vessel inside!)
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        matShieldGlass = LoadOrCreateMat($"{LegacyMatFolder}/ShieldGlass_Gray.mat", urpLit);
        matShieldGlass.SetColor("_BaseColor", new Color(0.18f, 0.85f, 1.0f, 0.18f));
        if (matShieldGlass.HasProperty("_EmissionColor"))
        {
            matShieldGlass.EnableKeyword("_EMISSION");
            matShieldGlass.SetColor("_EmissionColor", new Color(0.08f, 0.52f, 0.68f, 1f));
        }
        if (matShieldGlass.HasProperty("_Surface")) matShieldGlass.SetFloat("_Surface", 1f);
        if (matShieldGlass.HasProperty("_Blend")) matShieldGlass.SetFloat("_Blend", 0f);
        if (matShieldGlass.HasProperty("_SrcBlend")) matShieldGlass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (matShieldGlass.HasProperty("_DstBlend")) matShieldGlass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (matShieldGlass.HasProperty("_ZWrite")) matShieldGlass.SetInt("_ZWrite", 0);
        matShieldGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        matShieldGlass.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(matShieldGlass);

        // Crisp Seafoam-White Wake Trail
        matWakeTrail = LoadOrCreateMat($"{LegacyMatFolder}/WakeTrail_Gray.mat", Shader.Find("Sprites/Default"));
        if (matWakeTrail.HasProperty("_Color")) matWakeTrail.SetColor("_Color", new Color(0.95f, 0.99f, 1.0f, 0.88f));
        EditorUtility.SetDirty(matWakeTrail);

        // Rigid Horizon Materials (_CurvatureScale = 0.0 -> Qeshm, Kish, Hormuz, Larak, Zagros!)
        matHorizSandstoneLight = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_SandstoneLight.mat", Hex("#D8B787"), 0.02f, 0.12f, Color.black, 0f);
        matHorizSandstoneOchre = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_SandstoneOchre.mat", Hex("#BC8856"), 0.02f, 0.12f, Color.black, 0f);
        matHorizHormuzRed      = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_HormuzRed.mat",      Hex("#B34734"), 0.03f, 0.14f, Color.black, 0f);
        matHorizHormuzSaffron  = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_HormuzSaffron.mat",  Hex("#D49540"), 0.02f, 0.14f, Color.black, 0f);
        matHorizKishSand       = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_KishCoralSand.mat",  Hex("#EEDBB7"), 0.01f, 0.16f, Color.black, 0f);
        matHorizZagros         = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_ZagrosRange.mat",    Hex("#9E8C7A"), 0.01f, 0.08f, Color.black, 0f);
        matHorizWhite          = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_WhiteCity.mat",      Hex("#F3F5F2"), 0.04f, 0.28f, Color.black, 0f);
        matHorizPalmGreen      = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_PalmGreen.mat",      Hex("#3A7B35"), 0.02f, 0.18f, Color.black, 0f);
        matHorizBeaconGlow     = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_BeaconGlow.mat",     Hex("#FFC93C"), 0.05f, 0.72f, new Color(1.0f, 0.65f, 0.12f, 1f) * 1.1f, 0f);
        matHorizTankerHull     = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_TankerHull.mat",     Hex("#2D3A46"), 0.25f, 0.38f, Color.black, 0f);
        matHorizTankerRed      = MakeCurvedLit($"{PgMatFolder}/PG_Horiz_TankerRed.mat",      Hex("#8F2624"), 0.15f, 0.35f, Color.black, 0f);

        Log("Built curated Persian Gulf color palette, animated ocean water, skybox, and rigid horizon materials.");
    }

    private static Material MakeCurvedLit(string path, Color baseColor, float metallic, float smoothness, Color emission, float curvatureScale)
    {
        Material mat = LoadOrCreateMat(path, shaderCurvedLit);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetColor("_EmissionColor", emission);
        mat.SetFloat("_CurvatureScale", curvatureScale);
        mat.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material LoadOrCreateMat(string path, Shader shader)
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
        return mat;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }

    // =========================================================================
    // 2. Sculpted Low-Poly Persian Gulf Meshes (Islands, Mesas, Lenj, Frigate)
    // =========================================================================

    private static void BuildAllProceduralMeshes()
    {
        // Reuse existing subdivided SeaPlane_Curvable or regenerate cleanly
        meshSeaPlane = AssetDatabase.LoadAssetAtPath<Mesh>($"{LegacyMeshFolder}/SeaPlane_Curvable.asset");
        if (meshSeaPlane == null)
            meshSeaPlane = CreateSubdividedSeaPlane($"{LegacyMeshFolder}/SeaPlane_Curvable.asset", 24, 48);

        // 1. Sculpted Coastal Sandstone Rock Ridge (subdivided along Z for smooth curve bending!)
        meshCoastalRock = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_CoastalRock.asset",
            "PG_Mesh_CoastalRock",
            segX: 10, segZ: 20, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.25f,
            heightFunc: (nx, nz) =>
            {
                float edgeX = 1f - nx * nx;
                float edgeZ = 1f - nz * nz;
                float falloff = Mathf.Clamp01(edgeX * edgeZ);
                float ridge = Mathf.Pow(falloff, 0.55f);
                float crag = 0.72f
                    + 0.22f * Mathf.Sin(nz * 5.2f + nx * 2.1f)
                    + 0.14f * Mathf.Cos(nx * 6.4f - nz * 3.8f);
                // Stepped sandstone mesa terrace feel
                float h = ridge * crag;
                return Mathf.Clamp01(h > 0.65f ? 0.65f + (h - 0.65f) * 0.65f : h);
            }
        );

        // 1b. Smooth Rounded Persian Gulf Sandbar Islet (clean oval reef for central fork — zero stretched spikes!)
        meshSandbarIslet = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_SandbarIslet.asset",
            "PG_Mesh_SandbarIslet",
            segX: 14, segZ: 22, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.25f,
            heightFunc: (nx, nz) =>
            {
                float r2 = nx * nx + nz * nz;
                if (r2 >= 1f) return 0f;
                float smoothDome = Mathf.Pow(1f - r2, 0.72f);
                float subtleWave = 0.90f + 0.10f * Mathf.Cos(nz * 4.0f + nx * 2.5f);
                return Mathf.Clamp01(smoothDome * subtleWave);
            }
        );

        // 2. Qeshm Island — Long Terraced Sandstone Mesas & Canyon Tablelands
        meshQeshmMesa = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_QeshmMesa.asset",
            "PG_Mesh_QeshmMesa",
            segX: 16, segZ: 28, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.18f,
            heightFunc: (nx, nz) =>
            {
                float envX = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(nx), 2.1f));
                float envZ = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(nz), 2.6f));
                float baseMass = Mathf.Pow(envX * envZ, 0.5f);
                // Three distinct Qeshm table-mountain plateaus along the island length
                float p1 = Mathf.Exp(-Mathf.Pow((nz + 0.52f) / 0.26f, 2f)) * 0.92f;
                float p2 = Mathf.Exp(-Mathf.Pow((nz - 0.02f) / 0.34f, 2f)) * 1.00f;
                float p3 = Mathf.Exp(-Mathf.Pow((nz - 0.56f) / 0.24f, 2f)) * 0.78f;
                float spine = Mathf.Max(0.28f, Mathf.Max(p1, Mathf.Max(p2, p3)));
                float rough = 0.88f + 0.12f * Mathf.Sin(nz * 11f + nx * 5f);
                float h = baseMass * spine * rough;
                // Flat-topped mesa terrace clipping
                if (h > 0.62f) h = 0.62f + (h - 0.62f) * 0.35f;
                return Mathf.Clamp01(h);
            }
        );

        // 3. Hormuz Island — Dramatic Conical Volcanic Salt-Dome Peaks & Sharp Spurs
        meshHormuzPeaks = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_HormuzPeaks.asset",
            "PG_Mesh_HormuzPeaks",
            segX: 18, segZ: 18, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.18f,
            heightFunc: (nx, nz) =>
            {
                float r2 = nx * nx + nz * nz;
                if (r2 >= 1f) return 0f;
                float islandMask = Mathf.Pow(1f - r2, 0.65f);
                // Twin iconic jagged red-oxide salt-dome peaks
                float peakA = Mathf.Exp(-((nx + 0.14f) * (nx + 0.14f) + (nz + 0.12f) * (nz + 0.12f)) / 0.16f) * 1.05f;
                float peakB = Mathf.Exp(-((nx - 0.24f) * (nx - 0.24f) + (nz - 0.20f) * (nz - 0.20f)) / 0.13f) * 0.82f;
                float peakC = Mathf.Exp(-((nx - 0.08f) * (nx - 0.08f) + (nz + 0.38f) * (nz + 0.38f)) / 0.09f) * 0.62f;
                float spurs = 0.22f + 0.12f * Mathf.Sin(Mathf.Atan2(nz, nx) * 5f + r2 * 4f);
                return Mathf.Clamp01(islandMask * Mathf.Max(spurs, Mathf.Max(peakA, Mathf.Max(peakB, peakC))));
            }
        );

        // 4. Kish Island — Low Golden Coral-Sand Flat Resort Plateau
        meshKishPlateau = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_KishPlateau.asset",
            "PG_Mesh_KishPlateau",
            segX: 14, segZ: 20, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.22f,
            heightFunc: (nx, nz) =>
            {
                float r = Mathf.Sqrt(nx * nx * 1.1f + nz * nz * 0.95f);
                if (r >= 1f) return 0f;
                float plateau = Mathf.SmoothStep(1f, 0.42f, r);
                float gentleRoll = 0.82f + 0.18f * Mathf.Cos(nz * 3.1f + nx * 2.2f);
                return Mathf.Clamp01(plateau * gentleRoll);
            }
        );

        // 5. Sweeping Strait of Hormuz / Hormozgan Coastal Mountain Range
        meshZagrosRange = CreateTerrainIslandMesh(
            $"{PgMeshFolder}/PG_Mesh_ZagrosRange.asset",
            "PG_Mesh_ZagrosRange",
            segX: 34, segZ: 10, width: 1f, length: 1f, maxHeight: 1f, skirtY: -0.15f,
            heightFunc: (nx, nz) =>
            {
                float envX = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(nx), 2.8f));
                float envZ = Mathf.Clamp01(1f - nz * nz);
                float peaks = 0.42f
                    + 0.34f * Mathf.Abs(Mathf.Sin(nx * 4.7f + 0.6f))
                    + 0.22f * Mathf.Abs(Mathf.Cos(nx * 9.3f - 0.4f))
                    + 0.14f * Mathf.Sin(nx * 16.5f + nz * 3f);
                return Mathf.Clamp01(Mathf.Pow(envX * envZ, 0.5f) * peaks);
            }
        );

        // 6. Sculpted Traditional Persian Gulf Wooden Lenj (لنج) Hull Mesh
        meshLenjHull = CreateLenjHullMesh($"{PgMeshFolder}/PG_Mesh_LenjHull.asset");

        // 7. Sleek Modern Naval Frigate / Warship Hull Mesh
        meshFrigateHull = CreateFrigateHullMesh($"{PgMeshFolder}/PG_Mesh_FrigateHull.asset");

        Log("Generated 7 sculpted procedural Persian Gulf meshes (Qeshm, Hormuz, Kish, Zagros, CoastalRock, Lenj, Frigate).");
    }

    private static Mesh CreateTerrainIslandMesh(
        string path,
        string meshName,
        int segX,
        int segZ,
        float width,
        float length,
        float maxHeight,
        float skirtY,
        Func<float, float, float> heightFunc)
    {
        int vx = segX + 1;
        int vz = segZ + 1;
        Vector3[,] grid = new Vector3[vx, vz];

        for (int iz = 0; iz < vz; iz++)
        {
            float tz = iz / (float)segZ;
            float nz = tz * 2f - 1f;
            float pz = nz * (length * 0.5f);

            for (int ix = 0; ix < vx; ix++)
            {
                float tx = ix / (float)segX;
                float nx = tx * 2f - 1f;
                float px = nx * (width * 0.5f);

                bool onBorder = (ix == 0 || ix == segX || iz == 0 || iz == segZ);
                float h = onBorder ? skirtY : Mathf.Lerp(skirtY, maxHeight, heightFunc(nx, nz));
                grid[ix, iz] = new Vector3(px, h, pz);
            }
        }

        // Flat-shaded triangles for crisp sunlit sandstone/mesa facets!
        List<Vector3> verts = new List<Vector3>(segX * segZ * 6);
        List<Vector3> norms = new List<Vector3>(segX * segZ * 6);
        List<Vector2> uvs = new List<Vector2>(segX * segZ * 6);
        List<int> tris = new List<int>(segX * segZ * 6);

        void AddTri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            norms.Add(n); norms.Add(n); norms.Add(n);
            uvs.Add(new Vector2(a.x + 0.5f, a.z + 0.5f));
            uvs.Add(new Vector2(b.x + 0.5f, b.z + 0.5f));
            uvs.Add(new Vector2(c.x + 0.5f, c.z + 0.5f));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        for (int iz = 0; iz < segZ; iz++)
        {
            for (int ix = 0; ix < segX; ix++)
            {
                Vector3 bl = grid[ix, iz];
                Vector3 br = grid[ix + 1, iz];
                Vector3 tl = grid[ix, iz + 1];
                Vector3 tr = grid[ix + 1, iz + 1];

                AddTri(bl, tl, tr);
                AddTri(bl, tr, br);
            }
        }

        Mesh mesh = new Mesh { name = meshName };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, maxHeight * 0.4f, 0f), new Vector3(width * 2.5f, maxHeight * 2.5f, length * 2.0f));
        return SaveMeshAsset(mesh, path);
    }

    /// <summary>
    /// Sculpted traditional Persian Gulf wooden Lenj (لنج) hull with high flared curved prow,
    /// wide wooden midsection, and clean stern transom (~14m long x 4.4m beam when scale=1).
    /// </summary>
    private static Mesh CreateLenjHullMesh(string path)
    {
        // Cross-section stations along Z from stern (-6.5m) to proud curved prow (+7.8m)
        float[] zs =     { -6.5f, -5.2f, -2.5f,  0.5f,  3.5f,  5.8f,  7.8f };
        float[] halfW =  {  1.25f, 1.85f, 2.25f, 2.30f, 1.80f, 0.85f, 0.10f };
        float[] gunwY =  {  2.25f, 2.05f, 1.85f, 1.92f, 2.25f, 2.85f, 3.65f };
        float[] keelY =  { -0.45f,-0.65f,-0.75f,-0.75f,-0.60f, 0.10f, 1.45f };

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) norms.Add(n);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        for (int i = 0; i < zs.Length - 1; i++)
        {
            float z0 = zs[i], z1 = zs[i + 1];
            float w0 = halfW[i], w1 = halfW[i + 1];
            float y0 = gunwY[i], y1 = gunwY[i + 1];
            float k0 = keelY[i], k1 = keelY[i + 1];
            float c0 = w0 * 0.62f, c1 = w1 * 0.62f;
            float cy0 = Mathf.Lerp(k0, y0, 0.35f), cy1 = Mathf.Lerp(k1, y1, 0.35f);

            // Starboard (+X) upper & lower hull strakes
            AddQuad(new Vector3(c0, cy0, z0), new Vector3(w0, y0, z0), new Vector3(w1, y1, z1), new Vector3(c1, cy1, z1));
            AddQuad(new Vector3(0f, k0, z0),  new Vector3(c0, cy0, z0), new Vector3(c1, cy1, z1), new Vector3(0f, k1, z1));

            // Port (-X) upper & lower hull strakes
            AddQuad(new Vector3(-w0, y0, z0), new Vector3(-c0, cy0, z0), new Vector3(-c1, cy1, z1), new Vector3(-w1, y1, z1));
            AddQuad(new Vector3(-c0, cy0, z0), new Vector3(0f, k0, z0),  new Vector3(0f, k1, z1),  new Vector3(-c1, cy1, z1));

            // Wooden top deck
            AddQuad(new Vector3(-w0, y0, z0), new Vector3(-w1, y1, z1), new Vector3(w1, y1, z1), new Vector3(w0, y0, z0));
        }

        // Stern transom cap
        AddQuad(
            new Vector3(-halfW[0], gunwY[0], zs[0]),
            new Vector3(halfW[0], gunwY[0], zs[0]),
            new Vector3(halfW[0] * 0.62f, Mathf.Lerp(keelY[0], gunwY[0], 0.35f), zs[0]),
            new Vector3(-halfW[0] * 0.62f, Mathf.Lerp(keelY[0], gunwY[0], 0.35f), zs[0])
        );

        Mesh mesh = new Mesh { name = "PG_Mesh_LenjHull" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return SaveMeshAsset(mesh, path);
    }

    /// <summary>
    /// Sleek modern naval frigate/warship hull (unit-normalized length ~1, width ~1, height ~1).
    /// </summary>
    private static Mesh CreateFrigateHullMesh(string path)
    {
        float[] zs =    { -0.50f, -0.32f, 0.12f, 0.36f, 0.50f };
        float[] halfW = {  0.40f,  0.50f, 0.50f, 0.24f, 0.02f };
        float[] topY =  {  0.86f,  0.88f, 0.92f, 1.00f, 1.06f };
        float[] botY =  { -0.18f, -0.22f,-0.22f,-0.15f, 0.10f };

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) norms.Add(n);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        for (int i = 0; i < zs.Length - 1; i++)
        {
            float z0 = zs[i], z1 = zs[i + 1];
            float w0 = halfW[i], w1 = halfW[i + 1];
            float bw0 = w0 * 0.72f, bw1 = w1 * 0.72f;
            float t0 = topY[i], t1 = topY[i + 1];
            float b0 = botY[i], b1 = botY[i + 1];

            // Starboard (+X)
            AddQuad(new Vector3(bw0, b0, z0), new Vector3(w0, t0, z0), new Vector3(w1, t1, z1), new Vector3(bw1, b1, z1));
            // Port (-X)
            AddQuad(new Vector3(-w0, t0, z0), new Vector3(-bw0, b0, z0), new Vector3(-bw1, b1, z1), new Vector3(-w1, t1, z1));
            // Deck
            AddQuad(new Vector3(-w0, t0, z0), new Vector3(-w1, t1, z1), new Vector3(w1, t1, z1), new Vector3(w0, t0, z0));
        }

        // Stern transom
        AddQuad(
            new Vector3(-halfW[0], topY[0], zs[0]),
            new Vector3(halfW[0], topY[0], zs[0]),
            new Vector3(halfW[0] * 0.72f, botY[0], zs[0]),
            new Vector3(-halfW[0] * 0.72f, botY[0], zs[0])
        );

        Mesh mesh = new Mesh { name = "PG_Mesh_FrigateHull" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return SaveMeshAsset(mesh, path);
    }

    private static Mesh CreateSubdividedSeaPlane(string path, int segX, int segZ)
    {
        Mesh mesh = new Mesh { name = "SeaPlane_Curvable" };
        int vx = segX + 1, vz = segZ + 1;
        Vector3[] verts = new Vector3[vx * vz];
        Vector3[] norms = new Vector3[vx * vz];
        Vector2[] uvs = new Vector2[vx * vz];
        int[] tris = new int[segX * segZ * 6];

        int vi = 0;
        for (int z = 0; z < vz; z++)
        {
            float tz = z / (float)segZ;
            for (int x = 0; x < vx; x++)
            {
                float tx = x / (float)segX;
                verts[vi] = new Vector3(Mathf.Lerp(-5f, 5f, tx), 0f, Mathf.Lerp(-5f, 5f, tz));
                norms[vi] = Vector3.up;
                uvs[vi] = new Vector2(tx, tz);
                vi++;
            }
        }
        int ti = 0;
        for (int z = 0; z < segZ; z++)
        {
            for (int x = 0; x < segX; x++)
            {
                int bl = z * vx + x, br = bl + 1, tl = bl + vx, tr = tl + 1;
                tris[ti++] = bl; tris[ti++] = tl; tris[ti++] = tr;
                tris[ti++] = bl; tris[ti++] = tr; tris[ti++] = br;
            }
        }
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(40f, 10f, 20f));
        return SaveMeshAsset(mesh, path);
    }

    private static Mesh SaveMeshAsset(Mesh mesh, string path)
    {
        if (File.Exists(path))
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    // =========================================================================
    // 3. Colorize All Gameplay Prefabs (Obstacle, Shield, Speed, Coin, Missile, Patriot)
    // =========================================================================

    private static void ColorizeGamePrefabs()
    {
        obstaclePrefab = RecolorPrefab("Assets/Prefabs/Game/Obstacle.prefab", r =>
        {
            string n = r.gameObject.name;
            if (n.Contains("MineBody")) r.sharedMaterial = matMineBody;
            else if (n.Contains("WarningBand") || n.Contains("Core")) r.sharedMaterial = matMineRedHazard;
            else r.sharedMaterial = matNavalSteelMid;
        });

        coinPrefab = RecolorPrefab("Assets/Prefabs/Game/Coin.prefab", r =>
        {
            r.sharedMaterial = matCoinGold;
        });

        // Upgrade Shield.prefab into an unmistakable glowing Emerald-Green & White Naval Shield Beacon!
        string shieldPath = "Assets/Prefabs/Game/Shield.prefab";
        GameObject shieldRoot = PrefabUtility.LoadPrefabContents(shieldPath);
        try
        {
            SphereCollider sc = shieldRoot.GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.radius = 1.65f;
                sc.center = new Vector3(0f, 0.75f, 0f);
            }

            Transform boxTr = shieldRoot.transform.Find("Box");
            if (boxTr != null)
            {
                for (int i = boxTr.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(boxTr.GetChild(i).gameObject);

                CreatePrimitive(PrimitiveType.Cylinder, "BuoyBase", boxTr, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(2.25f, 0.24f, 2.25f), matNavalGunmetal);
                CreatePrimitive(PrimitiveType.Cylinder, "BuoyWhiteTrim", boxTr, new Vector3(0f, 0.38f, 0f), Vector3.zero, new Vector3(1.85f, 0.12f, 1.85f), matWhitePlaster);
            }

            Transform innerTr = shieldRoot.transform.Find("Inner");
            if (innerTr != null)
            {
                for (int i = innerTr.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(innerTr.GetChild(i).gameObject);

                // Bold rotating Emerald Energy Diamond + White Armored Cross Emblem (100% distinct from mines & speed gates!)
                CreatePrimitive(PrimitiveType.Sphere, "ShieldOrb", innerTr, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(1.45f, 1.45f, 1.45f), matShieldCyan);
                CreatePrimitive(PrimitiveType.Cube, "ShieldArmorRingA", innerTr, new Vector3(0f, 1.15f, 0f), new Vector3(0f, 45f, 45f), new Vector3(1.55f, 0.26f, 1.55f), matWhitePlaster);
                CreatePrimitive(PrimitiveType.Cube, "ShieldArmorRingB", innerTr, new Vector3(0f, 1.15f, 0f), new Vector3(0f, 45f, -45f), new Vector3(1.55f, 0.26f, 1.55f), matWhitePlaster);
            }

            PrefabUtility.SaveAsPrefabAsset(shieldRoot, shieldPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shieldRoot);
        }
        shieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(shieldPath);

        // Upgrade Speed.prefab into an unmistakable glowing double-chevron Persian Gulf Turbo Gate!
        string speedPath = "Assets/Prefabs/Game/Speed.prefab";
        GameObject speedRoot = PrefabUtility.LoadPrefabContents(speedPath);
        try
        {
            BoxCollider sc = speedRoot.GetComponent<BoxCollider>();
            if (sc != null)
            {
                sc.size = new Vector3(2.8f, 2.0f, 2.6f);
                sc.center = new Vector3(0f, 0.65f, 0f);
            }

            Transform boxTr = speedRoot.transform.Find("Box");
            if (boxTr != null)
            {
                for (int i = boxTr.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(boxTr.GetChild(i).gameObject);

                CreatePrimitive(PrimitiveType.Cube, "PontoonL", boxTr, new Vector3(-1.05f, 0.18f, 0f), Vector3.zero, new Vector3(0.38f, 0.34f, 2.3f), matNavalGunmetal);
                CreatePrimitive(PrimitiveType.Cube, "PontoonR", boxTr, new Vector3(1.05f, 0.18f, 0f), Vector3.zero, new Vector3(0.38f, 0.34f, 2.3f), matNavalGunmetal);
                CreatePrimitive(PrimitiveType.Cube, "PontoonStripeL", boxTr, new Vector3(-1.05f, 0.38f, 0f), Vector3.zero, new Vector3(0.26f, 0.08f, 2.0f), matBuoyYellow);
                CreatePrimitive(PrimitiveType.Cube, "PontoonStripeR", boxTr, new Vector3(1.05f, 0.38f, 0f), Vector3.zero, new Vector3(0.26f, 0.08f, 2.0f), matBuoyYellow);
            }

            Transform innerTr = speedRoot.transform.Find("Inner");
            if (innerTr != null)
            {
                for (int i = innerTr.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(innerTr.GetChild(i).gameObject);

                // Double glowing forward turbo chevrons (>>) clearly visible from 80m+ away!
                CreatePrimitive(PrimitiveType.Cube, "ChevronRearL", innerTr, new Vector3(-0.36f, 0.82f, -0.45f), new Vector3(0f, 36f, 0f), new Vector3(0.26f, 0.52f, 1.25f), matSpeedOrange);
                CreatePrimitive(PrimitiveType.Cube, "ChevronRearR", innerTr, new Vector3(0.36f, 0.82f, -0.45f), new Vector3(0f, -36f, 0f), new Vector3(0.26f, 0.52f, 1.25f), matSpeedOrange);
                CreatePrimitive(PrimitiveType.Cube, "ChevronFrontL", innerTr, new Vector3(-0.36f, 0.92f, 0.55f), new Vector3(0f, 36f, 0f), new Vector3(0.26f, 0.52f, 1.25f), matBuoyBeaconGlow);
                CreatePrimitive(PrimitiveType.Cube, "ChevronFrontR", innerTr, new Vector3(0.36f, 0.92f, 0.55f), new Vector3(0f, -36f, 0f), new Vector3(0.26f, 0.52f, 1.25f), matBuoyBeaconGlow);
            }

            PrefabUtility.SaveAsPrefabAsset(speedRoot, speedPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(speedRoot);
        }
        speedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(speedPath);

        missilePrefab = RecolorPrefab("Assets/Prefabs/Game/Missile.prefab", r =>
        {
            string n = r.gameObject.name;
            if (n.Contains("Body")) r.sharedMaterial = matWhitePlaster;
            else if (n.Contains("Nose")) r.sharedMaterial = matMineRedHazard;
            else r.sharedMaterial = matNavalGunmetal;
        });

        // Recolor Patriot Sea Turret and widen radar collider slightly for wider turret placement
        string turretPath = "Assets/Prefabs/Game/Patriot.prefab";
        GameObject turretRoot = PrefabUtility.LoadPrefabContents(turretPath);
        try
        {
            foreach (Renderer r in turretRoot.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.Contains("FloatingPlatform")) r.sharedMaterial = matNavalGunmetal;
                else if (n.Contains("TurretHousing")) r.sharedMaterial = matNavalOlive;
                else if (n.Contains("LauncherTube")) r.sharedMaterial = matNavalSteelLight;
                else if (n.Contains("Body")) r.sharedMaterial = matWhitePlaster;
                else if (n.Contains("Nose")) r.sharedMaterial = matMineRedHazard;
                else r.sharedMaterial = matNavalSteelMid;
            }
            BoxCollider radarCol = turretRoot.GetComponentInChildren<BoxCollider>(true);
            if (radarCol != null)
            {
                radarCol.size = new Vector3(36f, 8f, 28f);
            }
            PrefabUtility.SaveAsPrefabAsset(turretRoot, turretPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(turretRoot);
        }
        turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(turretPath);

        Log("Colorized Obstacle, Coin, Shield, Speed, Missile, and Patriot sea defense prefabs.");
    }

    private static GameObject RecolorPrefab(string path, Action<Renderer> assigner)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                assigner(r);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // =========================================================================
    // 4. Rebuild Chunk.prefab (Full-Color Strait of Hormuz + Wider Flanking Lenj Boats!)
    // =========================================================================

    private static void RebuildChunkPrefabPersianGulf()
    {
        GameObject root = new GameObject("Chunk");
        root.transform.position = new Vector3(0f, ChunkRootY, 0f);

        WorldChunk worldChunk = root.AddComponent<WorldChunk>();
        ChunkContent fallbackContent = root.AddComponent<ChunkContent>();

        GameObject envRoot = new GameObject("Enviroment");
        envRoot.transform.SetParent(root.transform, false);
        envRoot.transform.localPosition = new Vector3(0f, ChunkWaterLocalY, 0f);

        GameObject varCurveRight = BuildCurvedStraitVariant("Sea_Curve_Right", envRoot.transform, curveSign: +1f);
        GameObject varCurveLeft = BuildCurvedStraitVariant("Sea_Curve_Left", envRoot.transform, curveSign: -1f);
        GameObject varForkRiskRight = BuildIslandForkVariant("Sea_Fork_RiskRight", envRoot.transform, riskSign: +1f);
        GameObject varForkRiskLeft = BuildIslandForkVariant("Sea_Fork_RiskLeft", envRoot.transform, riskSign: -1f);

        varCurveLeft.SetActive(false);
        varForkRiskRight.SetActive(false);
        varForkRiskLeft.SetActive(false);

        GameObject finalBay = BuildFinalOpenBay(envRoot.transform, out Transform finalTargetTransform);
        finalBay.SetActive(false);

        List<GameObject> allVariants = new List<GameObject>
        {
            varCurveRight,
            varCurveLeft,
            varForkRiskRight,
            varForkRiskLeft
        };

        SerializedObject wso = new SerializedObject(worldChunk);
        wso.FindProperty("length").floatValue = ChunkLength;
        wso.FindProperty("content").objectReferenceValue = fallbackContent;
        AssignObjectArray(wso.FindProperty("seaVariants"), allVariants);
        AssignObjectArray(wso.FindProperty("dirtVariants"), allVariants);
        AssignObjectArray(wso.FindProperty("desertVariants"), allVariants);
        wso.FindProperty("finalGround").objectReferenceValue = finalBay;
        wso.FindProperty("finalTarget").objectReferenceValue = finalTargetTransform;
        wso.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, ChunkPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Log("Rebuilt Chunk.prefab with full-color Strait of Hormuz variants, distant flanking Lenj boats, and sculpted cliffs.");
    }

    private static GameObject BuildCurvedStraitVariant(string name, Transform parent, float curveSign)
    {
        GameObject variant = new GameObject(name);
        variant.transform.SetParent(parent, false);
        ChunkContent content = variant.AddComponent<ChunkContent>();

        CreateWaterPlane(variant.transform);

        Func<float, float> curveCenterX = (z) =>
        {
            float t = Mathf.Clamp01((z + 95f) / 190f);
            float bell = Mathf.Sin(Mathf.PI * t);
            return curveSign * 4.4f * Mathf.Pow(bell, 1.35f);
        };

        // Clean, spacious Yellow-Black Persian Gulf Buoys (5 crisp pairs per 200m chunk — zero clutter!)
        const int buoyRows = 5;
        for (int i = 0; i < buoyRows; i++)
        {
            float z = Mathf.Lerp(-80f, 80f, i / (float)(buoyRows - 1));
            float t = Mathf.Clamp01((z + 95f) / 190f);
            float cx = curveCenterX(z);
            float halfW = Mathf.Lerp(12.5f, 10.6f, Mathf.Sin(Mathf.PI * t));
            CreatePersianGulfBuoy(variant.transform, $"Buoy_L_{i:00}", new Vector3(cx - halfW, 0f, z), highlighted: false);
            CreatePersianGulfBuoy(variant.transform, $"Buoy_R_{i:00}", new Vector3(cx + halfW, 0f, z), highlighted: false);
        }

        // Open Persian Gulf sea: NO bulky chunk hills crowding the horizon!
        // Single wooden Persian Gulf Lenj cruising peacefully in 100% open turquoise water far outside the lane
        float innerSign = -curveSign;
        BuildPersianGulfLenj(variant.transform, "OpenSeaLenj", new Vector3(curveSign * 66f, 0f, -16f), yawDeg: 8f * curveSign, tealTrim: curveSign > 0f, scale: 1.05f);

        // Distant Naval Frigate cruising in 100% open water on the opposite far flank (zero overlap with islands!)
        BuildDistantFrigate(variant.transform, "DistantPatrolFrigate", new Vector3(innerSign * 116f, 0f, 42f), yawDeg: 184f + curveSign * 5f, scale: 1.12f);

        // Flanking Sea Defense Turret cleanly outside the channel
        AttachDefenseTurret(variant, new Vector3(curveSign * 17.5f, 0f, 24f));

        // Gameplay Items cleanly aligned along the curved sea corridor
        List<GameObject> obstacles = new List<GameObject>();
        List<GameObject> coins = new List<GameObject>();
        List<GameObject> shields = new List<GameObject>();
        List<GameObject> speeds = new List<GameObject>();

        Transform obsRoot = CreateGroup("Obstacles", variant.transform);
        // Full-corridor mine distribution including LEFT & RIGHT outer edges (±8.4..9.6m) so players cannot hug borders!
        float[] mineXs =
        {
            -9.2f,  1.6f,  8.8f, -4.6f,
             5.2f, -8.8f,  0.4f,  9.3f,
            -5.8f,  4.4f, -9.4f,  2.2f,
             8.6f, -2.8f,  6.2f, -8.4f
        };
        for (int i = 0; i < mineXs.Length; i++)
        {
            float z = Mathf.Lerp(-84f, 84f, i / (float)(mineXs.Length - 1));
            // Keep explicit edge mines pinned near corridor borders while gently biasing inner mines with the curve
            bool isEdgeGuard = Mathf.Abs(mineXs[i]) >= 8.0f;
            float x = isEdgeGuard
                ? mineXs[i]
                : Mathf.Clamp(curveCenterX(z) * 0.45f + mineXs[i], -9.5f, 9.5f);
            obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, $"Mine_{i:00}", new Vector3(x, 0f, z)));
        }

        Transform coinRoot = CreateGroup("Coins", variant.transform);
        for (int i = 0; i < 14; i++)
        {
            float z = Mathf.Lerp(-76f, 76f, i / 13f);
            float x = Mathf.Clamp(curveCenterX(z) + curveSign * 1.4f, -9.0f, 9.0f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_{i:00}", new Vector3(x, 0f, z)));
        }

        Transform shieldRoot = CreateGroup("Shields", variant.transform);
        float[] shieldZs = { -52f, 0f, 52f };
        for (int i = 0; i < shieldZs.Length; i++)
        {
            float z = shieldZs[i];
            float x = Mathf.Clamp(curveCenterX(z) + (i % 2 == 0 ? -3.2f : 3.2f), -9.0f, 9.0f);
            shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, $"Shield_{i:00}", new Vector3(x, 0f, z)));
        }

        Transform speedRoot = CreateGroup("SpeedUp", variant.transform);
        float[] speedZs = { -52f, 4f, 56f };
        for (int i = 0; i < speedZs.Length; i++)
        {
            float z = speedZs[i];
            float x = Mathf.Clamp(curveCenterX(z) + (i == 1 ? -curveSign * 2.2f : curveSign * 2.4f), -8.8f, 8.8f);
            speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, $"Speed_{i:00}", new Vector3(x, 0f, z)));
        }

        WireChunkContent(content, obstacles, coins, shields, speeds);
        return variant;
    }

    private static GameObject BuildIslandForkVariant(string name, Transform parent, float riskSign)
    {
        float safeSign = -riskSign;

        GameObject variant = new GameObject(name);
        variant.transform.SetParent(parent, false);
        ChunkContent content = variant.AddComponent<ChunkContent>();

        CreateWaterPlane(variant.transform);

        // Clean, uncluttered outer channel buoys (5 pairs, 40m apart — ZERO overlapping splitter/gate buoy clutter!)
        float[] buoyZs = { -80f, -40f, 0f, 40f, 80f };
        float[] halfWs = { 12.5f, 13.8f, 14.2f, 13.8f, 12.5f };
        for (int i = 0; i < buoyZs.Length; i++)
        {
            CreatePersianGulfBuoy(variant.transform, $"OuterL_{i:00}", new Vector3(-halfWs[i], 0f, buoyZs[i]), highlighted: false);
            CreatePersianGulfBuoy(variant.transform, $"OuterR_{i:00}", new Vector3(halfWs[i], 0f, buoyZs[i]), highlighted: false);
        }

        // Compact, smoothly rounded Persian Gulf Coral Sandbar & Grounded Lighthouse Islet
        BuildCentralForkIslandPersianGulf(variant.transform);

        // Single wooden Lenj far out in 100% open water (zero hills/rocks anywhere near!)
        BuildPersianGulfLenj(variant.transform, "OpenSeaLenj_Fork", new Vector3(safeSign * 72f, 0f, 10f), yawDeg: -10f * safeSign, tealTrim: safeSign > 0f, scale: 1.04f);

        // Flanking Defense Turret cleanly outside the outer buoys
        AttachDefenseTurret(variant, new Vector3(riskSign * 18.0f, 0f, 22f));

        // Clean, well-spaced, visually readable Risk vs Safe lane layout (clear pre-fork decision zone!)
        List<GameObject> obstacles = new List<GameObject>();
        List<GameObject> coins = new List<GameObject>();
        List<GameObject> shields = new List<GameObject>();
        List<GameObject> speeds = new List<GameObject>();

        Transform obsRoot = CreateGroup("Obstacles", variant.transform);
        // Post-fork exit mines covering edges + mid so players stay alert after exiting the island fork
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PostL", new Vector3(-8.4f, 0f, 70f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PostC", new Vector3(0.6f, 0f, 78f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PostR", new Vector3(8.4f, 0f, 86f)));

        // SAFE channel: 100% CLEAR & FREE of mines (reward for reading the fork cleanly!)

        // RISK/REWARD channel: 6 cleanly staggered mines (including outer edge) guarding the power-up lane!
        float[] riskMineZs = { -20f, -8f, 4f, 16f, 28f, 42f };
        float[] riskMineXs = { 4.8f, 9.4f, 5.4f, 9.2f, 4.9f, 8.8f };
        for (int i = 0; i < riskMineZs.Length; i++)
            obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, $"Mine_Risk_{i:00}", new Vector3(riskSign * riskMineXs[i], 0f, riskMineZs[i])));

        // Crisp golden coin line clearly advertising the Risk/Reward channel (zero visual chaos!)
        Transform coinRoot = CreateGroup("Coins", variant.transform);
        for (int i = 0; i < 8; i++)
        {
            float z = Mathf.Lerp(-26f, 44f, i / 7f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_Risk_{i:00}", new Vector3(riskSign * 7.2f, 0f, z)));
        }
        for (int i = 0; i < 3; i++)
        {
            float z = Mathf.Lerp(-12f, 30f, i / 2f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_Safe_{i:00}", new Vector3(safeSign * 7.2f, 0f, z)));
        }

        // Shields & Speed Boosts reward taking the Risk/Reward branch (ChunkContent enforces max 1 total per chunk!)
        Transform shieldRoot = CreateGroup("Shields", variant.transform);
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Risk_0", new Vector3(riskSign * 7.2f, 0f, -14f)));
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Risk_1", new Vector3(riskSign * 7.2f, 0f, 22f)));

        Transform speedRoot = CreateGroup("SpeedUp", variant.transform);
        speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, "Speed_Risk_0", new Vector3(riskSign * 7.2f, 0f, -4f)));
        speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, "Speed_Risk_1", new Vector3(riskSign * 7.2f, 0f, 34f)));

        WireChunkContent(content, obstacles, coins, shields, speeds);
        return variant;
    }

    private static void BuildCentralForkIslandPersianGulf(Transform parent)
    {
        GameObject island = new GameObject("CentralForkIsland");
        island.transform.SetParent(parent, false);
        island.transform.localPosition = new Vector3(0f, 0f, 6f);

        // Smooth rounded golden coral sandbar islet (48m long x 5.2m wide — clean natural proportions!)
        CreateMeshObj("IslandShoalSand", island.transform, meshSandbarIslet, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(5.2f, 1.8f, 48f), matKishSand);
        CreateMeshObj("IslandRockMound", island.transform, meshSandbarIslet, new Vector3(0f, 0f, 1f), Vector3.zero, new Vector3(3.8f, 3.8f, 30f), matSandstoneOchre);

        // Solidly grounded White & Red-Banded Persian Gulf Lighthouse (base anchored down at y=0!)
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseBase", island.transform, new Vector3(0f, 2.4f, -8f), Vector3.zero, new Vector3(1.85f, 2.4f, 1.85f), matSandstoneLight);
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseTowerLower", island.transform, new Vector3(0f, 5.8f, -8f), Vector3.zero, new Vector3(1.36f, 1.8f, 1.36f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseRedStripe", island.transform, new Vector3(0f, 7.6f, -8f), Vector3.zero, new Vector3(1.28f, 0.72f, 1.28f), matMineRedHazard);
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseTowerUpper", island.transform, new Vector3(0f, 9.0f, -8f), Vector3.zero, new Vector3(1.20f, 0.80f, 1.20f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseGallery", island.transform, new Vector3(0f, 9.9f, -8f), Vector3.zero, new Vector3(1.70f, 0.26f, 1.70f), matBuoyDark);
        CreatePrimitive(PrimitiveType.Sphere, "LighthouseBeacon", island.transform, new Vector3(0f, 10.9f, -8f), Vector3.zero, new Vector3(1.25f, 1.25f, 1.25f), matBuoyBeaconGlow);

        // Bow hazard trigger + forgiving coastline deflectors matching compact 48m sandbar
        GameObject bowHazard = new GameObject("IslandBowHazard");
        bowHazard.transform.SetParent(island.transform, false);
        bowHazard.transform.localPosition = new Vector3(0f, 1.2f, -24.5f);
        BoxCollider bowCol = bowHazard.AddComponent<BoxCollider>();
        bowCol.isTrigger = true;
        bowCol.size = new Vector3(2.6f, 3.5f, 3.6f);
        bowHazard.AddComponent<Obstacle>();

        CreateSideDeflector(island.transform, "CoastDeflector_L", new Vector3(-2.7f, 1.2f, 0f), new Vector3(1.4f, 4f, 48f), pushDir: -1f, impulse: 13f);
        CreateSideDeflector(island.transform, "CoastDeflector_R", new Vector3(2.7f, 1.2f, 0f), new Vector3(1.4f, 4f, 48f), pushDir: +1f, impulse: 13f);
    }

    private static GameObject BuildFinalOpenBay(Transform parent, out Transform finalTargetTransform)
    {
        GameObject finalRoot = new GameObject("Finall Ground");
        finalRoot.transform.SetParent(parent, false);

        CreateWaterPlane(finalRoot.transform);

        CreatePersianGulfBuoy(finalRoot.transform, "BayEntry_L", new Vector3(-13.5f, 0f, -72f), highlighted: true);
        CreatePersianGulfBuoy(finalRoot.transform, "BayEntry_R", new Vector3(13.5f, 0f, -72f), highlighted: true);
        CreatePersianGulfBuoy(finalRoot.transform, "BayApproach_L", new Vector3(-18.0f, 0f, -20f), highlighted: true);
        CreatePersianGulfBuoy(finalRoot.transform, "BayApproach_R", new Vector3(18.0f, 0f, -20f), highlighted: true);

        // Vast open Strait of Hormuz waters around the Enemy Carrier Target (zero bulky close cliffs)

        // Full-Color Enemy Naval Cruiser / Carrier Target (Player steers manually to ram!)
        GameObject targetShip = new GameObject("FinalNavalTarget");
        targetShip.transform.SetParent(finalRoot.transform, false);
        targetShip.transform.localPosition = new Vector3(0f, 0f, 48f);
        BoxCollider targetCol = targetShip.AddComponent<BoxCollider>();
        targetCol.isTrigger = true;
        targetCol.size = new Vector3(13.8f, 7f, 28f);
        targetCol.center = new Vector3(0f, 2.5f, 0f);
        targetShip.AddComponent<FinallTarget>();

        // Miss-detection trigger behind the Target Warship in case player steers past without striking
        GameObject missedObj = new GameObject("FinalTargetMissedTrigger");
        missedObj.transform.SetParent(finalRoot.transform, false);
        missedObj.transform.localPosition = new Vector3(0f, 1.5f, 70f);
        BoxCollider missedCol = missedObj.AddComponent<BoxCollider>();
        missedCol.isTrigger = true;
        missedCol.size = new Vector3(64f, 10f, 8f);
        missedObj.AddComponent<FinalTargetMissedTrigger>();

        // Sculpted Warship Hull with Red Anti-Fouling Waterline & Steel Superstructure
        CreateMeshObj("CarrierLowerRedHull", targetShip.transform, meshFrigateHull, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(14.8f, 1.8f, 32f), matWarshipWaterlineRed);
        CreateMeshObj("CarrierUpperHull", targetShip.transform, meshFrigateHull, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(15.4f, 2.9f, 33.5f), matNavalSteelMid);
        CreatePrimitive(PrimitiveType.Cube, "FlightDeck", targetShip.transform, new Vector3(0f, 4.15f, -1f), Vector3.zero, new Vector3(16.2f, 0.55f, 30f), matNavalGunmetal);
        CreatePrimitive(PrimitiveType.Cube, "DeckStripe", targetShip.transform, new Vector3(0f, 4.46f, -1f), Vector3.zero, new Vector3(0.75f, 0.06f, 26f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cube, "BridgeTower", targetShip.transform, new Vector3(4.8f, 7.4f, 3f), Vector3.zero, new Vector3(4.2f, 6.2f, 9.2f), matNavalSteelLight);
        CreatePrimitive(PrimitiveType.Cube, "BridgeWindows", targetShip.transform, new Vector3(4.8f, 8.9f, -1.65f), Vector3.zero, new Vector3(3.4f, 0.9f, 0.35f), matWindshieldGlass);
        CreatePrimitive(PrimitiveType.Cylinder, "RadarMast", targetShip.transform, new Vector3(4.8f, 12.2f, 3f), Vector3.zero, new Vector3(0.55f, 2.4f, 0.55f), matNavalGunmetal);
        CreatePrimitive(PrimitiveType.Cube, "RadarBar", targetShip.transform, new Vector3(4.8f, 13.8f, 3f), Vector3.zero, new Vector3(3.6f, 0.35f, 0.45f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cube, "TargetStrikeZone", targetShip.transform, new Vector3(0f, 4.8f, -13.5f), Vector3.zero, new Vector3(4.6f, 1.5f, 1.5f), matMineRedHazard);

        // Final Ground Trigger
        GameObject triggerObj = new GameObject("FinalGroundTrigger");
        triggerObj.transform.SetParent(finalRoot.transform, false);
        triggerObj.transform.localPosition = new Vector3(0f, 1.2f, -48f);
        BoxCollider trigCol = triggerObj.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(38f, 8f, 8f);

        FinalGroundTrigger fgt = triggerObj.AddComponent<FinalGroundTrigger>();
        SerializedObject fgso = new SerializedObject(fgt);
        fgso.FindProperty("finalTarget").objectReferenceValue = targetShip.transform;
        fgso.ApplyModifiedPropertiesWithoutUndo();

        finalTargetTransform = targetShip.transform;
        return finalRoot;
    }

    // =========================================================================
    // 5. Rebuild GameScene: Daylight, Colored Player Vessels, Start Chunk,
    //    and Iconic Distant Persian Gulf Islands (Qeshm, Kish, Hormuz, Larak)
    // =========================================================================

    private static void RebuildGameScenePersianGulf()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 5a. Sunlit Persian Gulf Atmosphere, Skybox, Fog & Daylight
        RenderSettings.skybox = matSkybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.81f, 0.92f, 1f);
        RenderSettings.fogStartDistance = 260f;
        RenderSettings.fogEndDistance = 1850f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.45f, 0.72f, 0.92f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.68f, 0.84f, 0.92f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.11f, 0.37f, 0.49f, 1f);

        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                l.color = new Color(1.0f, 0.96f, 0.88f, 1f);
                l.intensity = 1.55f;
                l.transform.rotation = Quaternion.Euler(36f, -26f, 0f);
                RenderSettings.sun = l;
                break;
            }
        }

        // 5b. Raise Camera Far Clip & CameraDistanceCulling to 2800m so infinite ocean & Qeshm/Hormuz/Kish stretch cleanly to horizon!
        Camera mainCam = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            mainCam.farClipPlane = 2800f;
            MonoBehaviour[] comps = mainCam.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour c in comps)
            {
                if (c != null && c.GetType().Name == "CameraDistanceCulling")
                {
                    SerializedObject cdso = new SerializedObject(c);
                    SerializedProperty rd = cdso.FindProperty("renderDistance");
                    if (rd != null)
                    {
                        rd.floatValue = 2800f;
                        cdso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        // 5c. Configure GameManager, DifficultyManager (coins OFF, Shield + Speed Boost BOTH ON!) & Non-Stacking Ability Controllers
        GameManager gmScene = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (gmScene != null)
        {
            SerializedObject gmso = new SerializedObject(gmScene);
            gmso.FindProperty("gameDuration").floatValue = 75f;
            SerializedProperty pDist = gmso.FindProperty("targetCourseWorldDistance");
            if (pDist != null) pDist.floatValue = 856f;
            gmso.ApplyModifiedPropertiesWithoutUndo();
        }

        DifficultyManager dm = UnityEngine.Object.FindFirstObjectByType<DifficultyManager>();
        if (dm != null)
        {
            SerializedObject dmso = new SerializedObject(dm);
            SerializedProperty pCoins = dmso.FindProperty("enableCoins");
            if (pCoins != null) pCoins.boolValue = false;
            SerializedProperty pShieldOn = dmso.FindProperty("startWithShield");
            if (pShieldOn != null) pShieldOn.boolValue = true;
            SerializedProperty pSpeedOn = dmso.FindProperty("startWithSpeedPowerUp");
            if (pSpeedOn != null) pSpeedOn.boolValue = true;
            SerializedProperty pSpeedScore = dmso.FindProperty("speedPowerUpEnableScore");
            if (pSpeedScore != null) pSpeedScore.intValue = 0;
            dmso.FindProperty("easyStartObstacles").intValue = 5;
            dmso.FindProperty("easyMaxObstacles").intValue = 8;
            dmso.FindProperty("normalStartObstacles").intValue = 8;
            dmso.FindProperty("normalMaxObstacles").intValue = 12;
            dmso.FindProperty("hardStartObstacles").intValue = 12;
            dmso.FindProperty("hardMaxObstacles").intValue = 16;
            dmso.FindProperty("easyBaseSpeed").floatValue = 11.2f;
            dmso.FindProperty("easyMaxSpeed").floatValue = 12.6f;
            dmso.FindProperty("normalBaseSpeed").floatValue = 11.8f;
            dmso.FindProperty("normalMaxSpeed").floatValue = 13.4f;
            dmso.FindProperty("hardBaseSpeed").floatValue = 12.6f;
            dmso.FindProperty("hardMaxSpeed").floatValue = 14.4f;
            dmso.ApplyModifiedPropertiesWithoutUndo();
        }

        // 5c-2. Sync visible sweeping S-curve parameters on SeaWorldCurvatureController
        SeaWorldCurvatureController curveCtrl = UnityEngine.Object.FindFirstObjectByType<SeaWorldCurvatureController>();
        if (curveCtrl != null)
        {
            SerializedObject cvso = new SerializedObject(curveCtrl);
            cvso.FindProperty("curveAmplitude").floatValue = 34f;
            cvso.FindProperty("curveStartS").floatValue = 14f;
            cvso.FindProperty("curveLength").floatValue = 740f;
            cvso.FindProperty("halfCycles").floatValue = 3.0f;
            cvso.ApplyModifiedPropertiesWithoutUndo();
        }

        SpeedPowerUpController spc = UnityEngine.Object.FindFirstObjectByType<SpeedPowerUpController>();
        if (spc != null)
        {
            SerializedObject sso = new SerializedObject(spc);
            sso.FindProperty("duration").floatValue = 6f;
            SerializedProperty pMax = sso.FindProperty("maxDuration");
            if (pMax != null) pMax.floatValue = 15f;
            sso.FindProperty("speedMultiplier").floatValue = 1.90f;
            sso.FindProperty("bonusScore").intValue = 0;
            sso.FindProperty("speedTransitionDuration").floatValue = 0.35f;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        ShieldController shc = UnityEngine.Object.FindFirstObjectByType<ShieldController>();
        if (shc != null)
        {
            SerializedObject shso = new SerializedObject(shc);
            shso.FindProperty("shieldDuration").floatValue = 6f;
            SerializedProperty pMax = shso.FindProperty("maxDuration");
            if (pMax != null) pMax.floatValue = 15f;
            shso.ApplyModifiedPropertiesWithoutUndo();
        }

        // 5d. Colorize Player Speedboat & USV (keeping exact transform/hierarchy/script refs!)
        ColorizePlayerVessels(scene);

        // 5d. Rebuild Start Chunk ("Chunk Satrt") in Persian Gulf colors with distant Lenj boats
        RebuildStartChunkPersianGulf(scene);

        // 5e. Sync Chunk 0, Chunk 0 (1), Chunk 0 (2) prefab instances
        string[] chunkNames = { "Chunk 0", "Chunk 0 (1)", "Chunk 0 (2)" };
        float[] chunkZs = { 50f, 250f, 450f };
        for (int i = 0; i < chunkNames.Length; i++)
        {
            GameObject c = FindInScene(scene, chunkNames[i]);
            if (c != null)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(c))
                    PrefabUtility.RevertPrefabInstance(c, InteractionMode.AutomatedAction);
                c.transform.position = new Vector3(0f, ChunkRootY, chunkZs[i]);
            }
        }

        // 5f. Build Iconic Distant Persian Gulf Islands (Qeshm, Kish, Hormuz, Larak & Zagros)
        BuildPersianGulfHorizonPanorama(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Updated GameScene.unity with Persian Gulf daylight, colored vessels, wider Lenj boats, and distant Qeshm/Kish/Hormuz/Larak panorama.");
    }

    private static void ColorizePlayerVessels(Scene scene)
    {
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        if (pc == null) return;
        Transform player = pc.transform;

        // 1. Speedboat (قایق تندرو) — Tactical Military Olive-Green & Gunmetal + Stern Pennant Flag
        Transform boat = player.Find("Speedboat_Greyscale");
        if (boat != null)
        {
            foreach (Renderer r in boat.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.Contains("ChineKeel") || n.Contains("CockpitWell") || n.Contains("OutboardL") || n.Contains("OutboardR"))
                    r.sharedMaterial = matNavalGunmetal;
                else if (n.Contains("MainHull") || n.Contains("PlaningBow"))
                    r.sharedMaterial = matNavalOlive;
                else if (n.Contains("BowPeak") || n.Contains("Arch"))
                    r.sharedMaterial = matNavalOliveLight;
                else if (n.Contains("RacingStripe"))
                    r.sharedMaterial = matBuoyYellow;
                else if (n.Contains("Windshield"))
                    r.sharedMaterial = matWindshieldGlass;
                else if (n.Contains("Seat"))
                    r.sharedMaterial = matNavalSteelMid;
                else if (n.Contains("OutboardCap"))
                    r.sharedMaterial = matMineRedHazard;
            }

            // Add tri-color naval pennant flag on the speedboat arch (just like reference image!)
            Transform oldFlag = boat.Find("NavalPennantFlag");
            if (oldFlag != null) UnityEngine.Object.DestroyImmediate(oldFlag.gameObject);
            BuildNavalFlag(boat, new Vector3(0f, 1.20f, -1.08f), poleHeight: 0.95f, flagW: 0.62f, flagH: 0.36f);

            UpdateWakeGradient(boat);
        }

        // 2. USV (شهپاد) — Stealth Naval Slate/Olive Wave-Piercing Hull + Glowing Amber EO Dome
        Transform usv = player.Find("USV_Shahpad_Greyscale");
        if (usv != null)
        {
            foreach (Renderer r in usv.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.Contains("LowerHull") || n.Contains("Sponson") || n.Contains("BowTip") || n.Contains("Waterjet"))
                    r.sharedMaterial = matNavalGunmetal;
                else if (n.Contains("StealthDeck") || n.Contains("BowWedge"))
                    r.sharedMaterial = matNavalOlive;
                else if (n.Contains("SensorPod"))
                    r.sharedMaterial = matNavalSteelLight;
                else if (n.Contains("ElectroOpticalDome"))
                    r.sharedMaterial = matBuoyBeaconGlow;
                else if (n.Contains("DeckStripe"))
                    r.sharedMaterial = matMineRedHazard;
                else if (n.Contains("CommsAntenna"))
                    r.sharedMaterial = matWhitePlaster;
            }

            UpdateWakeGradient(usv);
        }

        // 3. Shield Dome
        Transform shieldIf = player.Find("Shield Interface");
        if (shieldIf != null)
        {
            foreach (Renderer r in shieldIf.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = matShieldGlass;
        }
    }

    private static void UpdateWakeGradient(Transform vesselRoot)
    {
        foreach (TrailRenderer tr in vesselRoot.GetComponentsInChildren<TrailRenderer>(true))
        {
            tr.sharedMaterial = matWakeTrail;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.96f, 0.99f, 1.0f), 0f), new GradientColorKey(new Color(0.55f, 0.88f, 0.96f), 1f) },
                new[] { new GradientAlphaKey(0.86f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            tr.colorGradient = g;
        }
    }

    private static void RebuildStartChunkPersianGulf(Scene scene)
    {
        GameObject startChunk = FindInScene(scene, "Chunk Satrt");
        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (startChunk == null) return;

        Transform env = startChunk.transform.Find("Enviroment");
        if (env == null) return;

        for (int i = env.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(env.GetChild(i).gameObject);

        GameObject startSea = new GameObject("Sea_Start_Env");
        startSea.transform.SetParent(env, false);
        CreateWaterPlane(startSea.transform);

        // Clean, spacious Yellow-Black Persian Gulf Buoys framing the launch strait (5 pairs, 40m apart)
        for (int i = 0; i < 5; i++)
        {
            float z = Mathf.Lerp(-80f, 80f, i / 4f);
            CreatePersianGulfBuoy(startSea.transform, $"StartBuoy_L_{i}", new Vector3(-12.5f, 0f, z), highlighted: false);
            CreatePersianGulfBuoy(startSea.transform, $"StartBuoy_R_{i}", new Vector3(12.5f, 0f, z), highlighted: false);
        }

        // Open Persian Gulf sea: wooden Lenj boats & distant frigate sailing cleanly in 100% open water (ZERO hills!)
        BuildPersianGulfLenj(startSea.transform, "StartLenj_L", new Vector3(-64f, 0f, 24f), yawDeg: 10f, tealTrim: true, scale: 1.05f);
        BuildPersianGulfLenj(startSea.transform, "StartLenj_R", new Vector3(70f, 0f, -14f), yawDeg: -14f, tealTrim: false, scale: 1.0f);
        BuildDistantFrigate(startSea.transform, "StartFrigate_R", new Vector3(114f, 0f, 72f), yawDeg: 190f, scale: 1.12f);

        StartChunkEnvironment sce = startChunk.GetComponent<StartChunkEnvironment>();
        if (sce != null)
        {
            SerializedObject sso = new SerializedObject(sce);
            sso.FindProperty("seaEnvironment").objectReferenceValue = startSea;
            sso.FindProperty("gameManager").objectReferenceValue = gm;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void BuildPersianGulfHorizonPanorama(Scene scene)
    {
        // Remove previous horizon root if rebuilding
        GameObject existing = FindInScene(scene, "PersianGulf_HorizonWorld");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        float playerZ = pc != null ? pc.transform.position.z : -174.4f;

        GameObject horizonRoot = new GameObject("PersianGulf_HorizonWorld");
        horizonRoot.transform.position = new Vector3(0f, SeaLevelY, playerZ);
        PersianGulfHorizonManager mgr = horizonRoot.AddComponent<PersianGulfHorizonManager>();

        GameObject islandsDrift = new GameObject("Islands_Drift");
        islandsDrift.transform.SetParent(horizonRoot.transform, false);

        GameObject farBackdrop = new GameObject("Far_Backdrop");
        farBackdrop.transform.SetParent(horizonRoot.transform, false);

        // ---------------------------------------------------------------------
        // 1. جزیره قشم (Qeshm Island) — Realistic LOW, WIDE flat-topped sandstone mesa on far Port-Left
        //    (All landmarks solidly anchored down to y=0 — zero floating towers!)
        // ---------------------------------------------------------------------
        GameObject qeshm = new GameObject("Island_Qeshm");
        qeshm.transform.SetParent(islandsDrift.transform, false);
        qeshm.transform.localPosition = new Vector3(-305f, 0f, 305f);

        CreateMeshObj("Qeshm_MainMesa", qeshm.transform, meshQeshmMesa, Vector3.zero, new Vector3(0f, 8f, 0f), new Vector3(145f, 17f, 295f), matHorizSandstoneLight);
        CreateMeshObj("Qeshm_CanyonRidge", qeshm.transform, meshQeshmMesa, new Vector3(-24f, 0f, -18f), new Vector3(0f, -4f, 0f), new Vector3(100f, 22f, 200f), matHorizSandstoneOchre);
        // Coastal white harbor buildings anchored cleanly along the shoreline
        for (int i = 0; i < 5; i++)
        {
            float bz = -50f + i * 24f;
            float h = 4.8f + (i % 3) * 2.2f;
            CreatePrimitive(PrimitiveType.Cube, $"QeshmPortBldg_{i}", qeshm.transform, new Vector3(44f, h * 0.5f, bz), Vector3.zero, new Vector3(7f, h, 9f), matHorizWhite);
        }
        // Solidly grounded Qeshm comms/lighthouse tower (spans from y=0 straight up through mesa!)
        CreatePrimitive(PrimitiveType.Cylinder, "QeshmRadarTower", qeshm.transform, new Vector3(12f, 11.5f, -24f), Vector3.zero, new Vector3(2.0f, 11.5f, 2.0f), matHorizWhite);
        CreatePrimitive(PrimitiveType.Sphere, "QeshmTowerBeacon", qeshm.transform, new Vector3(12f, 23.6f, -24f), Vector3.zero, new Vector3(2.2f, 2.2f, 2.2f), matHorizBeaconGlow);

        // ---------------------------------------------------------------------
        // 2. جزیره هرمز (Hormuz Island) — Iconic LOW-MEDIUM Red-Ochre & Saffron Volcanic Island on far Starboard-Right
        // ---------------------------------------------------------------------
        GameObject hormuz = new GameObject("Island_Hormuz");
        hormuz.transform.SetParent(islandsDrift.transform, false);
        hormuz.transform.localPosition = new Vector3(280f, 0f, 250f);

        CreateMeshObj("Hormuz_RedVolcanicPeaks", hormuz.transform, meshHormuzPeaks, Vector3.zero, new Vector3(0f, -15f, 0f), new Vector3(135f, 21f, 145f), matHorizHormuzRed);
        CreateMeshObj("Hormuz_SaffronSpur", hormuz.transform, meshHormuzPeaks, new Vector3(-30f, 0f, 26f), new Vector3(0f, 28f, 0f), new Vector3(92f, 13f, 96f), matHorizHormuzSaffron);
        // Historic Red Fort (قلعه هرمز) & Grounded White Lighthouse (both anchored cleanly at y=0!)
        CreatePrimitive(PrimitiveType.Cube, "HormuzFortWalls", hormuz.transform, new Vector3(-42f, 4.0f, -28f), new Vector3(0f, 18f, 0f), new Vector3(16f, 8.0f, 16f), matHorizSandstoneOchre);
        CreatePrimitive(PrimitiveType.Cylinder, "HormuzLighthouse", hormuz.transform, new Vector3(-46f, 9.5f, -22f), Vector3.zero, new Vector3(2.1f, 9.5f, 2.1f), matHorizWhite);
        CreatePrimitive(PrimitiveType.Sphere, "HormuzBeacon", hormuz.transform, new Vector3(-46f, 19.6f, -22f), Vector3.zero, new Vector3(2.2f, 2.2f, 2.2f), matHorizBeaconGlow);

        // ---------------------------------------------------------------------
        // 3. جزیره کیش (Kish Island) — Flat Golden Coral-Sand Island, Grounded White Skyline & Palm Oasis
        // ---------------------------------------------------------------------
        GameObject kish = new GameObject("Island_Kish");
        kish.transform.SetParent(islandsDrift.transform, false);
        kish.transform.localPosition = new Vector3(-265f, 0f, 520f);

        CreateMeshObj("Kish_CoralPlateau", kish.transform, meshKishPlateau, Vector3.zero, new Vector3(0f, 18f, 0f), new Vector3(155f, 7.5f, 215f), matHorizKishSand);
        float[] towerHeights = { 13f, 18f, 15f, 21f, 12f, 16f };
        for (int i = 0; i < towerHeights.Length; i++)
        {
            float tz = -50f + i * 20f;
            float h = towerHeights[i];
            // Grounded cleanly from y=0 into the coral plateau!
            CreatePrimitive(PrimitiveType.Cube, $"KishSkyline_{i}", kish.transform, new Vector3(32f - (i % 2) * 14f, h * 0.5f, tz), Vector3.zero, new Vector3(8.0f, h, 8.0f), matHorizWhite);
        }
        for (int i = 0; i < 5; i++)
        {
            float pz = -44f + i * 22f;
            CreatePrimitive(PrimitiveType.Sphere, $"KishPalmCluster_{i}", kish.transform, new Vector3(44f, 4.2f, pz), Vector3.zero, new Vector3(12f, 5.5f, 14f), matHorizPalmGreen);
        }
        CreatePrimitive(PrimitiveType.Cylinder, "KishLighthouse", kish.transform, new Vector3(52f, 10.5f, -64f), Vector3.zero, new Vector3(2.2f, 10.5f, 2.2f), matHorizWhite);
        CreatePrimitive(PrimitiveType.Sphere, "KishLighthouseGlow", kish.transform, new Vector3(52f, 21.6f, -64f), Vector3.zero, new Vector3(2.4f, 2.4f, 2.4f), matHorizBeaconGlow);

        // ---------------------------------------------------------------------
        // 4. جزیره لارک (Larak Island) — Low Golden-Ochre Island far Starboard-Forward
        // ---------------------------------------------------------------------
        GameObject larak = new GameObject("Island_Larak_Hengam");
        larak.transform.SetParent(islandsDrift.transform, false);
        larak.transform.localPosition = new Vector3(315f, 0f, 495f);

        CreateMeshObj("Larak_MainIsland", larak.transform, meshHormuzPeaks, Vector3.zero, new Vector3(0f, 35f, 0f), new Vector3(120f, 14f, 130f), matHorizSandstoneOchre);

        // ---------------------------------------------------------------------
        // 5. Distant Supertankers in the Open Strait of Hormuz Shipping Lane (>110m clear of all islands!)
        // ---------------------------------------------------------------------
        BuildDistantTanker(islandsDrift.transform, "Hormuz_Supertanker_E", new Vector3(145f, 0f, 395f), yawDeg: 78f);
        BuildDistantTanker(islandsDrift.transform, "Hormuz_Supertanker_W", new Vector3(-140f, 0f, 465f), yawDeg: -82f);

        // ---------------------------------------------------------------------
        // 6. Subtle Low Misty Hormozgan Coastline on Far Right-Horizon ONLY
        //    (Leaves ~75% of the forward horizon WIDE OPEN TURQUOISE PERSIAN GULF!)
        // ---------------------------------------------------------------------
        CreateMeshObj("Hormozgan_FarCoast", farBackdrop.transform, meshZagrosRange, new Vector3(420f, 0f, 645f), new Vector3(0f, -22f, 0f), new Vector3(380f, 24f, 115f), matHorizZagros);

        // Wire PersianGulfHorizonManager references
        SerializedObject hso = new SerializedObject(mgr);
        hso.FindProperty("player").objectReferenceValue = pc != null ? pc.transform : null;
        hso.FindProperty("islandsDriftGroup").objectReferenceValue = islandsDrift.transform;
        hso.FindProperty("farBackdropGroup").objectReferenceValue = farBackdrop.transform;
        hso.FindProperty("islandParallaxFactor").floatValue = 0.22f;
        hso.FindProperty("backdropParallaxFactor").floatValue = 0.04f;
        hso.FindProperty("headingRotationScale").floatValue = 1.0f;
        hso.ApplyModifiedPropertiesWithoutUndo();

        Log("Built persistent Persian Gulf Horizon Panorama: Qeshm, Kish, Hormuz, Larak/Hengam, Zagros mountain range & distant supertankers.");
    }

    // =========================================================================
    // Prop & Landmark Builders (Buoys, Lenj, Watchtower, Frigate, Supertanker, Flag)
    // =========================================================================

    private static void CreateWaterPlane(Transform parent)
    {
        GameObject water = new GameObject("WaterSurface");
        water.transform.SetParent(parent, false);
        water.transform.localPosition = Vector3.zero;
        water.transform.localScale = new Vector3(110f, 1f, ChunkLength / 10f); // 1100m x 200m!
        water.AddComponent<MeshFilter>().sharedMesh = meshSeaPlane;
        water.AddComponent<MeshRenderer>().sharedMaterial = matWater;
        water.AddComponent<SeaSurfaceScroller>();
    }

    private static void CreatePersianGulfBuoy(Transform parent, string name, Vector3 localPos, bool highlighted)
    {
        GameObject buoy = new GameObject(name);
        buoy.transform.SetParent(parent, false);
        buoy.transform.localPosition = localPos;

        float s = highlighted ? 1.32f : 1.0f;
        CreatePrimitive(PrimitiveType.Cylinder, "DarkFloatBase", buoy.transform, new Vector3(0f, 0.24f * s, 0f), Vector3.zero, new Vector3(1.32f * s, 0.26f * s, 1.32f * s), matBuoyDark);
        CreatePrimitive(PrimitiveType.Cylinder, "YellowBody", buoy.transform, new Vector3(0f, 0.88f * s, 0f), Vector3.zero, new Vector3(1.05f * s, 0.56f * s, 1.05f * s), matBuoyYellow);
        CreatePrimitive(PrimitiveType.Cylinder, "DarkTrimRing", buoy.transform, new Vector3(0f, 1.48f * s, 0f), Vector3.zero, new Vector3(0.82f * s, 0.14f * s, 0.82f * s), matBuoyDark);
        CreatePrimitive(PrimitiveType.Cylinder, "Mast", buoy.transform, new Vector3(0f, 1.92f * s, 0f), Vector3.zero, new Vector3(0.18f * s, 0.42f * s, 0.18f * s), matBuoyDark);
        CreatePrimitive(PrimitiveType.Sphere, "AmberBeacon", buoy.transform, new Vector3(0f, 2.42f * s, 0f), Vector3.zero, new Vector3(0.46f * s, 0.46f * s, 0.46f * s), matBuoyBeaconGlow);
    }

    /// <summary>
    /// Traditional wooden Persian Gulf Lenj (لنج) with curved flared bow, painted teal/crimson sheer,
    /// white wooden wheelhouse cabin, and tall wooden mast.
    /// </summary>
    private static void BuildPersianGulfLenj(Transform parent, string name, Vector3 localPos, float yawDeg, bool tealTrim, float scale)
    {
        GameObject lenj = new GameObject(name);
        lenj.transform.SetParent(parent, false);
        lenj.transform.localPosition = localPos;
        lenj.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        lenj.transform.localScale = Vector3.one * scale;

        CreateMeshObj("LenjHullWood", lenj.transform, meshLenjHull, Vector3.zero, Vector3.zero, Vector3.one, matLenjWoodHull);
        // Painted traditional southern Iranian sheer stripe along hull sides
        Material trimMat = tealTrim ? matLenjTrimTeal : matLenjTrimRed;
        CreatePrimitive(PrimitiveType.Cube, "TrimStripeL", lenj.transform, new Vector3(-2.16f, 1.72f, -0.5f), Vector3.zero, new Vector3(0.16f, 0.36f, 8.2f), trimMat);
        CreatePrimitive(PrimitiveType.Cube, "TrimStripeR", lenj.transform, new Vector3(2.16f, 1.72f, -0.5f), Vector3.zero, new Vector3(0.16f, 0.36f, 8.2f), trimMat);
        // Sun-bleached wooden deck + classic white aft wheelhouse cabin + awning roof
        CreatePrimitive(PrimitiveType.Cube, "WoodenDeck", lenj.transform, new Vector3(0f, 1.98f, -0.8f), Vector3.zero, new Vector3(3.6f, 0.18f, 9.2f), matLenjWoodDeck);
        CreatePrimitive(PrimitiveType.Cube, "Wheelhouse", lenj.transform, new Vector3(0f, 3.05f, -3.2f), Vector3.zero, new Vector3(2.7f, 2.0f, 3.4f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cube, "CabinWindows", lenj.transform, new Vector3(0f, 3.35f, -1.46f), Vector3.zero, new Vector3(2.2f, 0.55f, 0.16f), matWindshieldGlass);
        CreatePrimitive(PrimitiveType.Cube, "CabinRoof", lenj.transform, new Vector3(0f, 4.15f, -3.1f), Vector3.zero, new Vector3(3.05f, 0.22f, 3.9f), trimMat);
        // Traditional raked wooden mast & cargo boom
        CreatePrimitive(PrimitiveType.Cylinder, "WoodenMast", lenj.transform, new Vector3(0f, 6.2f, 1.2f), new Vector3(-6f, 0f, 0f), new Vector3(0.24f, 4.4f, 0.24f), matLenjWoodDeck);
        CreatePrimitive(PrimitiveType.Cylinder, "SparBoom", lenj.transform, new Vector3(0f, 7.6f, 0.4f), new Vector3(58f, 0f, 0f), new Vector3(0.14f, 3.2f, 0.14f), matLenjWoodDeck);
    }

    private static void BuildCoastalWatchtower(Transform parent, Vector3 localPos, float scale)
    {
        GameObject tower = new GameObject("CoastalWatchtower");
        tower.transform.SetParent(parent, false);
        tower.transform.localPosition = localPos;
        tower.transform.localScale = Vector3.one * scale;

        CreatePrimitive(PrimitiveType.Cube, "FortBase", tower.transform, new Vector3(0f, 1.2f, 0f), Vector3.zero, new Vector3(4.2f, 2.6f, 4.2f), matSandstoneLight);
        CreatePrimitive(PrimitiveType.Cube, "TowerShaft", tower.transform, new Vector3(0f, 4.0f, 0f), Vector3.zero, new Vector3(2.5f, 3.4f, 2.5f), matWhitePlaster);
        CreatePrimitive(PrimitiveType.Cube, "ObservationDeck", tower.transform, new Vector3(0f, 6.1f, 0f), Vector3.zero, new Vector3(3.1f, 0.85f, 3.1f), matWindshieldGlass);
        CreatePrimitive(PrimitiveType.Cube, "RoofCap", tower.transform, new Vector3(0f, 6.75f, 0f), Vector3.zero, new Vector3(3.3f, 0.35f, 3.3f), matSandstoneOchre);

        BuildNavalFlag(tower.transform, new Vector3(1.1f, 6.9f, 0f), poleHeight: 3.2f, flagW: 1.9f, flagH: 1.05f);
    }

    private static void BuildNavalFlag(Transform parent, Vector3 localPos, float poleHeight, float flagW, float flagH)
    {
        GameObject flagRoot = new GameObject("NavalPennantFlag");
        flagRoot.transform.SetParent(parent, false);
        flagRoot.transform.localPosition = localPos;

        CreatePrimitive(PrimitiveType.Cylinder, "FlagPole", flagRoot.transform, new Vector3(0f, poleHeight * 0.5f, 0f), Vector3.zero, new Vector3(0.06f, poleHeight * 0.5f, 0.06f), matWhitePlaster);
        float bandH = flagH / 3f;
        float topY = poleHeight - bandH * 0.5f;
        CreatePrimitive(PrimitiveType.Cube, "BandGreen", flagRoot.transform, new Vector3(0f, topY, -flagW * 0.5f), Vector3.zero, new Vector3(0.04f, bandH, flagW), matFlagGreen);
        CreatePrimitive(PrimitiveType.Cube, "BandWhite", flagRoot.transform, new Vector3(0f, topY - bandH, -flagW * 0.5f), Vector3.zero, new Vector3(0.04f, bandH, flagW), matFlagWhite);
        CreatePrimitive(PrimitiveType.Cube, "BandRed", flagRoot.transform, new Vector3(0f, topY - bandH * 2f, -flagW * 0.5f), Vector3.zero, new Vector3(0.04f, bandH, flagW), matFlagRed);
    }

    private static void BuildDistantFrigate(Transform parent, string name, Vector3 localPos, float yawDeg, float scale)
    {
        GameObject ship = new GameObject(name);
        ship.transform.SetParent(parent, false);
        ship.transform.localPosition = localPos;
        ship.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        ship.transform.localScale = Vector3.one * scale;

        CreateMeshObj("FrigateWaterline", ship.transform, meshFrigateHull, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(6.8f, 1.3f, 34f), matWarshipWaterlineRed);
        CreateMeshObj("FrigateHull", ship.transform, meshFrigateHull, new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(7.0f, 2.5f, 35f), matNavalSteelMid);
        CreatePrimitive(PrimitiveType.Cube, "SuperstructureMain", ship.transform, new Vector3(0f, 4.6f, 2f), Vector3.zero, new Vector3(4.8f, 3.2f, 13f), matNavalSteelLight);
        CreatePrimitive(PrimitiveType.Cube, "BridgeGlass", ship.transform, new Vector3(0f, 5.4f, 8.6f), Vector3.zero, new Vector3(3.8f, 0.7f, 0.3f), matWindshieldGlass);
        CreatePrimitive(PrimitiveType.Cube, "RadarMast", ship.transform, new Vector3(0f, 8.2f, 3.5f), Vector3.zero, new Vector3(1.1f, 4.4f, 1.4f), matNavalSteelMid);
        CreatePrimitive(PrimitiveType.Cylinder, "Funnel", ship.transform, new Vector3(0f, 6.9f, -2.5f), Vector3.zero, new Vector3(1.5f, 1.8f, 2.0f), matNavalGunmetal);
        CreatePrimitive(PrimitiveType.Cube, "BowTurret", ship.transform, new Vector3(0f, 3.8f, 11.5f), Vector3.zero, new Vector3(1.8f, 1.1f, 2.0f), matNavalSteelLight);
    }

    private static void BuildDistantTanker(Transform parent, string name, Vector3 localPos, float yawDeg)
    {
        GameObject tanker = new GameObject(name);
        tanker.transform.SetParent(parent, false);
        tanker.transform.localPosition = localPos;
        tanker.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

        CreatePrimitive(PrimitiveType.Cube, "TankerLowerRed", tanker.transform, new Vector3(0f, 1.2f, 0f), Vector3.zero, new Vector3(13f, 2.8f, 68f), matHorizTankerRed);
        CreatePrimitive(PrimitiveType.Cube, "TankerUpperHull", tanker.transform, new Vector3(0f, 4.2f, 0f), Vector3.zero, new Vector3(13.4f, 3.4f, 70f), matHorizTankerHull);
        CreatePrimitive(PrimitiveType.Cube, "TankerBridge", tanker.transform, new Vector3(0f, 10.5f, -24f), Vector3.zero, new Vector3(10.5f, 9.5f, 10f), matHorizWhite);
        CreatePrimitive(PrimitiveType.Cylinder, "TankerFunnel", tanker.transform, new Vector3(0f, 16.5f, -26f), Vector3.zero, new Vector3(2.8f, 3.2f, 3.6f), matHorizTankerRed);
    }

    // =========================================================================
    // Shared Helpers
    // =========================================================================

    private static void CreateSideDeflector(Transform parent, string name, Vector3 localPos, Vector3 size, float pushDir, float impulse)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        BoxCollider col = obj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = size;

        SeaIslandDeflector defl = obj.AddComponent<SeaIslandDeflector>();
        SerializedObject so = new SerializedObject(defl);
        so.FindProperty("pushDirection").floatValue = pushDir;
        so.FindProperty("deflectImpulse").floatValue = impulse;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AttachDefenseTurret(GameObject variant, Vector3 localPos)
    {
        if (turretPrefab == null) return;
        GroundDefenceHolder holder = variant.AddComponent<GroundDefenceHolder>();
        GameObject turretInst = (GameObject)PrefabUtility.InstantiatePrefab(turretPrefab, variant.transform);
        turretInst.name = "SeaDefenseTurret";
        turretInst.transform.localPosition = localPos;

        Radar r = turretInst.GetComponentInChildren<Radar>(true);
        Missile m = turretInst.GetComponentInChildren<Missile>(true);

        SerializedObject hso = new SerializedObject(holder);
        SerializedProperty rProp = hso.FindProperty("radars");
        rProp.arraySize = r != null ? 1 : 0;
        if (r != null) rProp.GetArrayElementAtIndex(0).objectReferenceValue = r;

        SerializedProperty mProp = hso.FindProperty("missiles");
        mProp.arraySize = m != null ? 1 : 0;
        if (m != null) mProp.GetArrayElementAtIndex(0).objectReferenceValue = m;
        hso.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject SpawnVariantItem(GameObject prefab, Transform parent, string name, Vector3 localPos)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = name;
        inst.transform.localPosition = localPos;
        inst.SetActive(false);
        return inst;
    }

    private static void WireChunkContent(ChunkContent content, List<GameObject> obs, List<GameObject> coins, List<GameObject> shields, List<GameObject> speeds)
    {
        SerializedObject so = new SerializedObject(content);
        AssignObjectArray(so.FindProperty("obstacles"), obs);
        AssignObjectArray(so.FindProperty("coins"), coins);
        AssignObjectArray(so.FindProperty("shields"), shields);
        AssignObjectArray(so.FindProperty("speedPowerUps"), speeds);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateMeshObj(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localRotation = Quaternion.Euler(euler);
        obj.transform.localScale = scale;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localRotation = Quaternion.Euler(euler);
        obj.transform.localScale = scale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return obj;
    }

    private static void AssignObjectArray(SerializedProperty prop, List<GameObject> items)
    {
        if (prop == null) return;
        prop.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static GameObject FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found != null) return found.gameObject;
        }
        return null;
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
}
