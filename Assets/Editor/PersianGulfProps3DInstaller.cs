using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Imports, configures for WebGL, builds Curved-Sea PBR materials/prefabs, applies realistic
/// varied maritime scales across all world ships, gameplay props, islands, and player vessels,
/// upgrades all land/island materials with seamless PBR textures + boulders/palms/fortress,
/// rotates the FinalNavalTarget Aircraft Carrier to a dramatic broadside side-angle, and installs
/// bright sunlit HDRI Skybox + Trilight/Custom Cubemap lighting & ACES post-process.
/// </summary>
public static class PersianGulfProps3DInstaller
{
    private const string PropsRoot = "Assets/PersianGulf/Props3D";
    private const string TerrainTexRoot = "Assets/PersianGulf/TerrainTextures";
    private const string PgMatFolder = "Assets/PersianGulf/Materials";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ChunkPrefabPath = "Assets/Prefabs/Game/Chunk.prefab";
    private const string CurvedLitShaderName = "EndlessInSea/URP Curved Sea Lit";
    private const string HdriSkyAssetPath = "Assets/Enviroment/Skybox/kloppenheim_06_puresky_4k.hdr";
    private const string RealisticSkyMatPath = "Assets/PersianGulf/Materials/PG_RealisticSky_HDRI.mat";
    private const string PostProfilePath = "Assets/PersianGulf/PG_PostProcessProfile.asset";

    private struct PropSpec
    {
        public string Name;
        public int WebGLTexSize;
        public bool HasEmission;
        public float EmissionBoost;
        public float NormalScale;
        public bool AlsoBuildHorizonVariant;
    }

    private static readonly PropSpec[] AllProps =
    {
        new PropSpec { Name = "OilTanker",        WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "CargoShip",        WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "AircraftCarrier",  WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "PatrolDestroyer",  WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "FishingBoatA",     WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "FishingBoatB",     WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "SeaMine",          WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.1f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "Lighthouse",       WebGLTexSize = 512,  HasEmission = false, EmissionBoost = 0f,    NormalScale = 0.8f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "SeaTurret",        WebGLTexSize = 512,  HasEmission = true,  EmissionBoost = 1.5f,  NormalScale = 1.0f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "SeaMissile",       WebGLTexSize = 512,  HasEmission = true,  EmissionBoost = 2.0f,  NormalScale = 0.9f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "PlayerRocket",     WebGLTexSize = 1024, HasEmission = true,  EmissionBoost = 2.6f,  NormalScale = 0.85f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "ShieldBuoyBase",   WebGLTexSize = 512,  HasEmission = true,  EmissionBoost = 1.4f,  NormalScale = 0.9f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "ShieldBuoyCore",   WebGLTexSize = 512,  HasEmission = true,  EmissionBoost = 1.6f,  NormalScale = 0.7f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "SpeedGateBase",    WebGLTexSize = 512,  HasEmission = true,  EmissionBoost = 1.3f,  NormalScale = 0.9f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "SpeedGateCore",    WebGLTexSize = 1024, HasEmission = true,  EmissionBoost = 1.65f, NormalScale = 0.70f, AlsoBuildHorizonVariant = false },
        new PropSpec { Name = "CoastalBoulders",  WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.15f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "DatePalm",         WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.00f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "ForkIsland",       WebGLTexSize = 1024, HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.15f, AlsoBuildHorizonVariant = true  },
        new PropSpec { Name = "HormuzFortress",   WebGLTexSize = 512,  HasEmission = false, EmissionBoost = 0f,    NormalScale = 1.0f, AlsoBuildHorizonVariant = true  },
    };

    private static readonly string[] TerrainTextureSets =
    {
        "PG_CoralSand",
        "PG_SandstoneCliff",
        "PG_HormuzRedRock",
        "PG_ZagrosMountain",
        "PG_CoastalFacade"
    };

    private static readonly float[] MineScalePattern =
    {
        0.86f, 1.08f, 0.94f, 1.16f,
        0.90f, 1.12f, 0.84f, 1.04f,
        1.14f, 0.88f, 1.02f, 1.18f,
        0.92f, 1.06f, 0.86f, 1.10f
    };

    private static Shader curvedLitShader;
    private static Cubemap skyCube;
    private static readonly Dictionary<string, GameObject> curvedPrefabs = new Dictionary<string, GameObject>();
    private static readonly Dictionary<string, GameObject> horizonPrefabs = new Dictionary<string, GameObject>();

    [MenuItem("Tools/Endless In Sea/Install 3D World & Gameplay Props")]
    public static void InstallAll()
    {
        Debug.Log("[Props3D] === Starting Bright Daylight Realism, Textured Islands, Broadside Target & 17 WebGL Props ===");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        curvedLitShader = Shader.Find(CurvedLitShaderName);
        if (curvedLitShader == null)
            throw new Exception($"Shader '{CurvedLitShaderName}' not found or failed to compile!");

        curvedPrefabs.Clear();
        horizonPrefabs.Clear();

        // 1. Configure HDRI Skybox cubemap, FBX props & seamless PBR terrain textures
        Material realisticSkyMat = ConfigureRealisticHdriSkybox();
        ConfigureAllImporters();
        ConfigureTerrainTextures();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 2. Build Curved-Sea PBR Materials (with direct _SkyCube binding!) & Modular Prefabs
        BuildAllMaterialsAndPrefabs();
        UpgradeAllTerrainAndIslandMaterials();

        // 3. Upgrade Gameplay Prefabs
        UpgradeObstaclePrefab();
        UpgradeShieldPrefab();
        UpgradeSpeedPrefab();
        UpgradeMissilePrefab();
        UpgradePatriotPrefab();

        // 4. Upgrade Chunk.prefab (Textured Fork Island + Boulders + Palms + Broadside Aircraft Carrier!)
        UpgradeChunkPrefab();

        // 5. Upgrade GameScene.unity (Horizon Ships, Textured Islands + Fortress + Palms, Bright Daylight & ACES)
        UpgradeGameScene(realisticSkyMat);

        SeaWorldCurvatureController.ClearGlobalShaderValues();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        LogVerificationAudit();

        Debug.Log("[Props3D] === SUCCESS: Bright daylight, textured islands, broadside carrier & all 17 props installed! ===");
    }

    // =========================================================================
    // 1. Importer Configuration (HDRI Cubemap, 17 Props, 5 Seamless PBR Terrain Sets)
    // =========================================================================

    private static void ConfigureAllImporters()
    {
        foreach (PropSpec spec in AllProps)
        {
            string dir = $"{PropsRoot}/{spec.Name}";
            string fbxPath = $"{dir}/{spec.Name}.fbx";
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null)
                throw new Exception($"Missing FBX model at '{fbxPath}'!");

            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.isReadable = (spec.Name == "ForkIsland");
            mi.meshCompression = ModelImporterMeshCompression.Low;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.generateSecondaryUV = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.SaveAndReimport();

            ConfigureTexture($"{dir}/{spec.Name}_Albedo.png", isNormal: false, isSRGB: true, hasAlpha: false, maxWebGL: spec.WebGLTexSize, useCrunch: true, wrap: TextureWrapMode.Clamp);
            ConfigureTexture($"{dir}/{spec.Name}_Normal.png", isNormal: true, isSRGB: false, hasAlpha: false, maxWebGL: spec.WebGLTexSize, useCrunch: false, wrap: TextureWrapMode.Clamp);
            ConfigureTexture($"{dir}/{spec.Name}_MetallicSmoothness.png", isNormal: false, isSRGB: false, hasAlpha: true, maxWebGL: Math.Min(spec.WebGLTexSize, 512), useCrunch: true, wrap: TextureWrapMode.Clamp);
            if (spec.HasEmission)
                ConfigureTexture($"{dir}/{spec.Name}_Emission.png", isNormal: false, isSRGB: true, hasAlpha: false, maxWebGL: Math.Min(spec.WebGLTexSize, 512), useCrunch: true, wrap: TextureWrapMode.Clamp);
        }
    }

    private static void ConfigureTerrainTextures()
    {
        foreach (string set in TerrainTextureSets)
        {
            ConfigureTexture($"{TerrainTexRoot}/{set}_Albedo.png", isNormal: false, isSRGB: true, hasAlpha: false, maxWebGL: 512, useCrunch: true, wrap: TextureWrapMode.Repeat);
            ConfigureTexture($"{TerrainTexRoot}/{set}_Normal.png", isNormal: true, isSRGB: false, hasAlpha: false, maxWebGL: 512, useCrunch: false, wrap: TextureWrapMode.Repeat);
            ConfigureTexture($"{TerrainTexRoot}/{set}_MetallicSmoothness.png", isNormal: false, isSRGB: false, hasAlpha: true, maxWebGL: 512, useCrunch: true, wrap: TextureWrapMode.Repeat);
        }
    }

    private static Material ConfigureRealisticHdriSkybox()
    {
        TextureImporter ti = AssetImporter.GetAtPath(HdriSkyAssetPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Default;
            ti.textureShape = TextureImporterShape.TextureCube;
            ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.isReadable = false;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;

            TextureImporterPlatformSettings webgl = ti.GetPlatformTextureSettings("WebGL");
            webgl.overridden = true;
            webgl.maxTextureSize = 1024;
            webgl.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SetPlatformTextureSettings(webgl);
            ti.SaveAndReimport();
        }

        skyCube = AssetDatabase.LoadAssetAtPath<Cubemap>(HdriSkyAssetPath);
        Shader skyCubeShader = Shader.Find("Skybox/Cubemap");
        if (skyCube == null || skyCubeShader == null)
        {
            Debug.LogWarning($"[Props3D] Could not load HDRI cubemap '{HdriSkyAssetPath}' or Skybox/Cubemap shader!");
            return null;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RealisticSkyMatPath);
        if (mat == null)
        {
            mat = new Material(skyCubeShader);
            AssetDatabase.CreateAsset(mat, RealisticSkyMatPath);
        }
        else
        {
            mat.shader = skyCubeShader;
        }

        mat.SetTexture("_Tex", skyCube);
        mat.SetColor("_Tint", new Color(0.58f, 0.61f, 0.65f, 1f));
        mat.SetFloat("_Exposure", 1.28f);
        mat.SetFloat("_Rotation", 158f); // Bright sunlit clouds & warm glow harmonized with afternoon sun
        EditorUtility.SetDirty(mat);
        Debug.Log($"[Props3D] Configured bright realistic HDRI Skybox '{RealisticSkyMatPath}'.");
        return mat;
    }

    private static void ConfigureTexture(string path, bool isNormal, bool isSRGB, bool hasAlpha, int maxWebGL, bool useCrunch, TextureWrapMode wrap)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogWarning($"[Props3D] Texture not found: {path}");
            return;
        }

        ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = isSRGB;
        ti.alphaSource = hasAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.alphaIsTransparency = false;
        ti.mipmapEnabled = true;
        ti.streamingMipmaps = false;
        ti.isReadable = false;
        ti.wrapMode = wrap;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 4;
        ti.maxTextureSize = maxWebGL;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;

        TextureImporterPlatformSettings webgl = ti.GetPlatformTextureSettings("WebGL");
        webgl.overridden = true;
        webgl.maxTextureSize = maxWebGL;
        webgl.textureCompression = TextureImporterCompression.CompressedHQ;
        webgl.crunchedCompression = useCrunch && !isNormal;
        webgl.compressionQuality = 85;
        ti.SetPlatformTextureSettings(webgl);

        ti.SaveAndReimport();
    }

    // =========================================================================
    // 2. Curved-Sea PBR Materials, Seamless Terrain Materials & Modular Prefabs
    // =========================================================================

    private static void BuildAllMaterialsAndPrefabs()
    {
        foreach (PropSpec spec in AllProps)
        {
            string dir = $"{PropsRoot}/{spec.Name}";
            Material curvedMat = CreateOrUpdatePropMaterial(spec, dir, $"{dir}/{spec.Name}_Curved.mat", curvatureScale: 1.0f);
            curvedPrefabs[spec.Name] = BuildPropPrefab(spec.Name, $"{dir}/{spec.Name}.fbx", curvedMat, $"{dir}/{spec.Name}_Prop.prefab");

            if (spec.AlsoBuildHorizonVariant)
            {
                Material horizMat = CreateOrUpdatePropMaterial(spec, dir, $"{dir}/{spec.Name}_Horizon.mat", curvatureScale: 0.0f);
                horizonPrefabs[spec.Name] = BuildPropPrefab(spec.Name + "_Horizon", $"{dir}/{spec.Name}.fbx", horizMat, $"{dir}/{spec.Name}_HorizonProp.prefab");
            }
        }

        // Also mirror PlayerRocket into Assets/Resources/PlayerRocket_Strike.prefab for zero-config runtime loading!
        if (curvedPrefabs.ContainsKey("PlayerRocket"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            string resPrefabPath = "Assets/Resources/PlayerRocket_Strike.prefab";
            string dir = $"{PropsRoot}/PlayerRocket";
            Material rMat = AssetDatabase.LoadAssetAtPath<Material>($"{dir}/PlayerRocket_Curved.mat");
            BuildPropPrefab("PlayerRocket_Strike", $"{dir}/PlayerRocket.fbx", rMat, resPrefabPath);
            Debug.Log($"[Props3D] Built runtime rocket prefab '{resPrefabPath}' ready for Resources.Load!");
        }
    }

    private static void UpgradeAllTerrainAndIslandMaterials()
    {
        // Close-up curved terrain materials (CentralForkIsland sandbar & cliffs)
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_KishCoralSand.mat",   "PG_CoralSand",      new Color(1.00f, 0.97f, 0.90f, 1f), new Vector2(3f, 14f), 0.75f, 1f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_SandstoneOchre.mat",  "PG_SandstoneCliff", new Color(1.00f, 0.94f, 0.86f, 1f), new Vector2(3f, 10f), 1.10f, 1f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_SandstoneLight.mat",  "PG_SandstoneCliff", new Color(1.00f, 0.98f, 0.94f, 1f), new Vector2(4f, 4f),  0.90f, 1f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_HormuzRedRock.mat",   "PG_HormuzRedRock",  new Color(1.00f, 0.92f, 0.88f, 1f), new Vector2(5f, 5f),  1.15f, 1f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_CoastalRockDark.mat", "PG_ZagrosMountain", new Color(0.88f, 0.84f, 0.80f, 1f), new Vector2(4f, 4f),  1.05f, 1f);

        // Distant rigid horizon island materials (Qeshm, Hormuz, Kish, Larak, Zagros & coastal skyline buildings!)
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_SandstoneLight.mat", "PG_SandstoneCliff", new Color(1.00f, 0.98f, 0.94f, 1f), new Vector2(6f, 11f), 1.15f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_SandstoneOchre.mat", "PG_SandstoneCliff", new Color(0.98f, 0.86f, 0.74f, 1f), new Vector2(5f, 9f),  1.20f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_HormuzRed.mat",      "PG_HormuzRedRock",  new Color(1.00f, 0.88f, 0.84f, 1f), new Vector2(6f, 6f),  1.25f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_HormuzSaffron.mat",  "PG_SandstoneCliff", new Color(1.00f, 0.90f, 0.68f, 1f), new Vector2(5f, 5f),  1.10f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_KishCoralSand.mat",  "PG_CoralSand",      new Color(1.00f, 0.98f, 0.92f, 1f), new Vector2(7f, 9f),  0.75f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_ZagrosRange.mat",    "PG_ZagrosMountain", new Color(0.96f, 0.94f, 0.92f, 1f), new Vector2(12f, 5f), 1.15f, 0f);
        ApplyTerrainPbrToMat($"{PgMatFolder}/PG_Horiz_WhiteCity.mat",      "PG_CoastalFacade",  new Color(1.00f, 1.00f, 0.98f, 1f), new Vector2(1f, 2f),  0.85f, 0f);

        Debug.Log("[Props3D] Upgraded all 12 Persian Gulf island & architectural materials with seamless PBR Albedo + Normal + MS maps.");
    }

    private static void ApplyTerrainPbrToMat(string matPath, string texSet, Color tint, Vector2 tiling, float bumpScale, float curvatureScale)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) return;

        mat.shader = curvedLitShader;
        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TerrainTexRoot}/{texSet}_Albedo.png");
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TerrainTexRoot}/{texSet}_Normal.png");
        Texture2D ms  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TerrainTexRoot}/{texSet}_MetallicSmoothness.png");

        mat.SetColor("_BaseColor", tint);
        mat.SetTexture("_BaseMap", alb);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetFloat("_CurvatureScale", curvatureScale);

        if (nrm != null)
        {
            mat.SetTexture("_BumpMap", nrm);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (ms != null)
        {
            mat.SetTexture("_MetallicGlossMap", ms);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", 1.0f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (skyCube != null)
        {
            mat.SetTexture("_SkyCube", skyCube);
            mat.EnableKeyword("_SKYCUBE");
        }

        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
    }

    private static Material CreateOrUpdatePropMaterial(PropSpec spec, string dir, string matPath, float curvatureScale)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(curvedLitShader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = curvedLitShader;
        }

        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{spec.Name}_Albedo.png");
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{spec.Name}_Normal.png");
        Texture2D ms  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{spec.Name}_MetallicSmoothness.png");
        Texture2D emi = spec.HasEmission ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{spec.Name}_Emission.png") : null;

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", alb);
        mat.SetFloat("_CurvatureScale", curvatureScale);

        if (nrm != null)
        {
            mat.SetTexture("_BumpMap", nrm);
            mat.SetFloat("_BumpScale", spec.NormalScale);
            mat.EnableKeyword("_NORMALMAP");
        }
        else
        {
            mat.DisableKeyword("_NORMALMAP");
        }

        if (ms != null)
        {
            mat.SetTexture("_MetallicGlossMap", ms);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", 1.0f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        else
        {
            mat.SetFloat("_Metallic", 0.25f);
            mat.SetFloat("_Smoothness", 0.45f);
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (emi != null && spec.HasEmission)
        {
            mat.SetTexture("_EmissionMap", emi);
            mat.SetColor("_EmissionColor", new Color(spec.EmissionBoost, spec.EmissionBoost, spec.EmissionBoost, 1f));
            mat.EnableKeyword("_EMISSION");
        }
        else
        {
            mat.SetTexture("_EmissionMap", null);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }

        if (skyCube != null)
        {
            mat.SetTexture("_SkyCube", skyCube);
            mat.EnableKeyword("_SKYCUBE");
        }
        else
        {
            mat.DisableKeyword("_SKYCUBE");
        }

        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildPropPrefab(string name, string fbxPath, Material mat, string prefabPath)
    {
        Mesh mesh = LoadPrimaryMesh(fbxPath);
        if (mesh == null)
            throw new Exception($"No mesh found inside FBX '{fbxPath}'!");

        GameObject go = new GameObject(name);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        // Keep full sunlit shadows & HDRI skybox reflections on all gameplay & flank props;
        // only skip shadows on distant >400m _Horizon silhouettes where shadows are mathematically outside range.
        bool isHorizon = name.EndsWith("_Horizon", StringComparison.OrdinalIgnoreCase);
        mr.shadowCastingMode = isHorizon ? ShadowCastingMode.Off : ShadowCastingMode.On;
        mr.receiveShadows = !isHorizon;
        mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static Mesh LoadPrimaryMesh(string fbxPath)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (UnityEngine.Object a in assets)
        {
            if (a is Mesh m && !m.name.StartsWith("__preview__"))
                return m;
        }
        return null;
    }

    // =========================================================================
    // 3. Gameplay Prefabs (Obstacle, Shield, Speed, Missile, Patriot)
    // =========================================================================

    private static void UpgradeObstaclePrefab()
    {
        const string path = "Assets/Prefabs/Game/Obstacle.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform boxTr = root.transform.Find("Box");
            if (boxTr != null)
            {
                ClearChildren(boxTr);
                InstantiateClean(curvedPrefabs["SeaMine"], "SeaMine_3D", boxTr, Vector3.zero, Vector3.zero, Vector3.one);
            }

            Transform innerTr = root.transform.Find("Inner");
            if (innerTr != null)
                ClearChildren(innerTr);

            SphereCollider sc = root.GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.radius = 1.02f;
                sc.center = new Vector3(0f, 0.35f, 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeShieldPrefab()
    {
        const string path = "Assets/Prefabs/Game/Shield.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Unified Hunyuan V3.6 SeaShield Buoy sits cleanly in Inner (single GPU-instanced draw call, rotates & rises on pickup!)
            Transform boxTr = root.transform.Find("Box");
            if (boxTr != null)
                ClearChildren(boxTr);

            Transform innerTr = root.transform.Find("Inner");
            if (innerTr != null)
            {
                ClearChildren(innerTr);
                InstantiateClean(curvedPrefabs["ShieldBuoyCore"], "ShieldBuoyCore_3D", innerTr, Vector3.zero, Vector3.zero, Vector3.one);
                SelfRotate sr = innerTr.GetComponent<SelfRotate>();
                if (sr != null)
                {
                    SerializedObject so = new SerializedObject(sr);
                    SerializedProperty sp = so.FindProperty("rotationSpeed");
                    if (sp != null) sp.floatValue = 58f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            SphereCollider sc = root.GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.radius = 1.75f;
                sc.center = new Vector3(0f, 1.05f, 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeSpeedPrefab()
    {
        const string path = "Assets/Prefabs/Game/Speed.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Unified Hunyuan V3.6 SeaBoost Buoy sits cleanly in Inner (single GPU-instanced draw call, rotates gently & rises on pickup!)
            Transform boxTr = root.transform.Find("Box");
            if (boxTr != null)
                ClearChildren(boxTr);

            Transform innerTr = root.transform.Find("Inner");
            if (innerTr != null)
            {
                ClearChildren(innerTr);
                innerTr.localRotation = Quaternion.identity;
                InstantiateClean(curvedPrefabs["SpeedGateCore"], "SpeedGateCore_3D", innerTr, Vector3.zero, Vector3.zero, Vector3.one);
                // Gently rotate the vertical cobalt-blue lightning buoy so the glowing energy chamber catches the player's eye
                SelfRotate sr = innerTr.GetComponent<SelfRotate>();
                if (sr == null) sr = innerTr.gameObject.AddComponent<SelfRotate>();
                SerializedObject so = new SerializedObject(sr);
                SerializedProperty sp = so.FindProperty("rotationSpeed");
                if (sp != null) sp.floatValue = 48f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            BoxCollider bc = root.GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.size = new Vector3(2.85f, 2.35f, 2.85f);
                bc.center = new Vector3(0f, 1.0f, 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeMissilePrefab()
    {
        const string path = "Assets/Prefabs/Game/Missile.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ClearChildren(root.transform);
            InstantiateClean(curvedPrefabs["SeaMissile"], "SeaMissile_3D", root.transform, Vector3.zero, Vector3.zero, Vector3.one * 1.08f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradePatriotPrefab()
    {
        const string path = "Assets/Prefabs/Game/Patriot.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            string[] legacyVisuals = { "FloatingPlatform", "TurretHousing", "LauncherTubeL", "LauncherTubeR", "SeaTurret_3D" };
            foreach (string childName in legacyVisuals)
            {
                Transform t = root.transform.Find(childName);
                if (t != null)
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            GameObject turretVis = InstantiateClean(curvedPrefabs["SeaTurret"], "SeaTurret_3D", root.transform, Vector3.zero, Vector3.zero, Vector3.one);
            turretVis.transform.SetSiblingIndex(0);

            Transform spawnPt = root.transform.Find("MissileSpawnPoint");
            if (spawnPt != null)
                spawnPt.localPosition = new Vector3(0f, 2.05f, 1.05f);

            Transform missileTr = root.transform.Find("Missile");
            if (missileTr != null && PrefabUtility.IsPartOfPrefabInstance(missileTr.gameObject))
            {
                PrefabUtility.RevertPrefabInstance(missileTr.gameObject, InteractionMode.AutomatedAction);
                missileTr.localPosition = new Vector3(0f, 2.05f, 0.9f);
                missileTr.localRotation = Quaternion.identity;
                missileTr.gameObject.SetActive(false);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 4. Chunk.prefab (Varied Ships, Rich Fork Island & Broadside Aircraft Carrier!)
    // =========================================================================

    private static void UpgradeChunkPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ChunkPrefabPath);
        try
        {
            Transform env = root.transform.Find("Enviroment");
            if (env == null)
                throw new Exception("Chunk.prefab is missing 'Enviroment' child!");

            // 4a. Curved Strait Variants — naturally staggered, asymmetric flanking patrol vessels & coastal fishing craft
            Transform crLenj = env.Find("Sea_Curve_Right/OpenSeaLenj");
            if (crLenj != null)
            {
                crLenj.localPosition = new Vector3(-74f, 0f, -28f);
                crLenj.localRotation = Quaternion.Euler(0f, 14f, 0f);
            }
            UpgradeNamedShip(crLenj, curvedPrefabs["FishingBoatA"], "FishingBoatA_3D", Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one * 1.15f);

            Transform crFrig = env.Find("Sea_Curve_Right/DistantPatrolFrigate");
            if (crFrig != null)
            {
                crFrig.localPosition = new Vector3(128f, 0f, 54f);
                crFrig.localRotation = Quaternion.Euler(0f, 162f, 0f);
            }
            UpgradeNamedShip(crFrig, curvedPrefabs["PatrolDestroyer"], "PatrolDestroyer_3D", Vector3.zero, Vector3.zero, new Vector3(1.32f, 1.28f, 1.36f));

            Transform clLenj = env.Find("Sea_Curve_Left/OpenSeaLenj");
            if (clLenj != null)
            {
                clLenj.localPosition = new Vector3(82f, 0f, 18f);
                clLenj.localRotation = Quaternion.Euler(0f, -22f, 0f);
            }
            UpgradeNamedShip(clLenj, curvedPrefabs["FishingBoatB"], "FishingBoatB_3D", Vector3.zero, Vector3.zero, Vector3.one * 0.92f);

            Transform clFrig = env.Find("Sea_Curve_Left/DistantPatrolFrigate");
            if (clFrig != null)
            {
                clFrig.localPosition = new Vector3(-136f, 0f, 24f);
                clFrig.localRotation = Quaternion.Euler(0f, 198f, 0f);
            }
            UpgradeNamedShip(clFrig, curvedPrefabs["PatrolDestroyer"], "PatrolDestroyer_3D", Vector3.zero, Vector3.zero, new Vector3(1.16f, 1.12f, 1.20f));

            // 4b. Island Fork Variants — pure Persian Gulf coral islet + sculpted boulders + date palms (NO lighthouses!)
            Transform frLenj = env.Find("Sea_Fork_RiskRight/OpenSeaLenj_Fork");
            if (frLenj != null)
            {
                frLenj.localPosition = new Vector3(-80f, 0f, 26f);
                frLenj.localRotation = Quaternion.Euler(0f, 18f, 0f);
            }
            UpgradeNamedShip(frLenj, curvedPrefabs["FishingBoatA"], "FishingBoatA_3D", Vector3.zero, Vector3.zero, Vector3.one * 1.04f);

            Transform flLenj = env.Find("Sea_Fork_RiskLeft/OpenSeaLenj_Fork");
            if (flLenj != null)
            {
                flLenj.localPosition = new Vector3(84f, 0f, -22f);
                flLenj.localRotation = Quaternion.Euler(0f, -15f, 0f);
            }
            UpgradeNamedShip(flLenj, curvedPrefabs["FishingBoatB"], "FishingBoatB_3D", Vector3.zero, Vector3.zero, Vector3.one * 1.24f);

            UpgradeForkIslandRich(env.Find("Sea_Fork_RiskRight/CentralForkIsland"), mirror: false);
            UpgradeForkIslandRich(env.Find("Sea_Fork_RiskLeft/CentralForkIsland"), mirror: true);

            // 4c. Organic scale variation across sea mines + REMOVE ALL off-lane SeaDefenseTurrets / Patriots!
            int varIdx = 0;
            int removedTurrets = 0;
            foreach (Transform varTr in env)
            {
                Transform obsGroup = varTr.Find("Obstacles");
                if (obsGroup != null)
                {
                    for (int m = 0; m < obsGroup.childCount; m++)
                    {
                        Transform mine = obsGroup.GetChild(m);
                        float s = MineScalePattern[(m + varIdx * 5) % MineScalePattern.Length];
                        mine.localScale = Vector3.one * s;
                    }
                }

                // Permanently destroy any off-lane floating rocket turret / Patriot launcher inside every variant
                for (int c = varTr.childCount - 1; c >= 0; c--)
                {
                    Transform ch = varTr.GetChild(c);
                    if (ch.name.IndexOf("Turret", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        ch.name.IndexOf("Patriot", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                        removedTurrets++;
                    }
                }

                // Clear radars/missiles arrays on GroundDefenceHolder so zero missing-ref warnings or allocations remain
                GroundDefenceHolder gdh = varTr.GetComponent<GroundDefenceHolder>();
                if (gdh != null)
                {
                    SerializedObject gso = new SerializedObject(gdh);
                    SerializedProperty rProp = gso.FindProperty("radars");
                    if (rProp != null) rProp.ClearArray();
                    SerializedProperty mProp = gso.FindProperty("missiles");
                    if (mProp != null) mProp.ClearArray();
                    gso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(gdh);
                }

                // WebGL Performance: ocean plane doesn't cast shadows; keep light/reflection probes intact!
                Transform seaTr = varTr.Find("SeaSurface");
                if (seaTr != null)
                {
                    MeshRenderer smr = seaTr.GetComponent<MeshRenderer>();
                    if (smr != null)
                    {
                        smr.shadowCastingMode = ShadowCastingMode.Off;
                        smr.receiveShadows = false;
                        smr.lightProbeUsage = LightProbeUsage.BlendProbes;
                        smr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                        smr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                        EditorUtility.SetDirty(smr);
                    }
                }

                varIdx++;
            }
            Debug.Log($"[Props3D] Removed {removedTurrets} off-lane SeaDefenseTurret/Patriot launcher(s) from Chunk.prefab!");

            // 4d. Final Open Bay Target -> Dramatic BROADSIDE / SIDE-ANGLED ~72m Oil Tanker!
            Transform finalBay = env.Find("Finall Ground");
            Transform finalTarget = env.Find("Finall Ground/FinalNavalTarget");
            if (finalTarget != null)
            {
                ClearChildren(finalTarget);
                // Rotate FinalNavalTarget itself by 64 deg Y so BOTH the visual Oil Tanker AND its BoxCollider face obliquely broadside!
                finalTarget.localPosition = new Vector3(0f, 0f, 50f);
                finalTarget.localRotation = Quaternion.Euler(0f, 64f, 0f);
                InstantiateClean(curvedPrefabs["OilTanker"], "OilTanker_Target_3D", finalTarget, Vector3.zero, Vector3.zero, new Vector3(0.94f, 0.92f, 0.94f));

                BoxCollider bc = finalTarget.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.size = new Vector3(16.0f, 12.5f, 68.0f);
                    bc.center = new Vector3(0f, 5.2f, 0f);
                }

                FinallTarget ft = finalTarget.GetComponent<FinallTarget>();
                if (ft != null)
                {
                    SerializedObject ftSo = new SerializedObject(ft);
                    SerializedProperty fireDist = ftSo.FindProperty("standoffFireDistance");
                    if (fireDist != null) fireDist.floatValue = 120f;
                    SerializedProperty minDist = ftSo.FindProperty("minFireDistance");
                    if (minDist != null) minDist.floatValue = 16f;
                    SerializedProperty latOff = ftSo.FindProperty("maxLateralOffset");
                    if (latOff != null) latOff.floatValue = 18f;
                    ftSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(ft);
                }
            }

            if (finalBay != null)
            {
                Transform missedTr = finalBay.Find("FinalTargetMissedTrigger");
                if (missedTr != null)
                {
                    missedTr.localPosition = new Vector3(0f, 1.5f, 78f);
                    BoxCollider mbc = missedTr.GetComponent<BoxCollider>();
                    if (mbc != null) mbc.size = new Vector3(96f, 12f, 8f);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, ChunkPrefabPath);
            Debug.Log("[Props3D] Upgraded Chunk.prefab: lighthouse-free CentralForkIsland (boulders + palms) & 64-deg broadside OilTanker final target!");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeForkIslandRich(Transform island, bool mirror)
    {
        if (island == null) return;
        string[] oldParts =
        {
            "IslandShoalSand", "IslandRockMound",
            "ForkIsland_Bow_3D", "ForkIsland_Mid_3D", "ForkIsland_Main_3D", "ForkIsland_Stern_3D",
            "LighthouseBase", "LighthouseTowerLower", "LighthouseRedStripe",
            "LighthouseTowerUpper", "LighthouseGallery", "LighthouseBeacon",
            "Lighthouse_3D", "LighthouseTopBeacon",
            "IslandBoulders_Bow", "IslandBoulders_JoinL", "IslandBoulders_JoinR",
            "IslandBoulders_CoveL", "IslandBoulders_CoveR",
            "IslandBoulders_MidL", "IslandBoulders_MidR", "IslandBoulders_Ridge", "IslandBoulders_Stern",
            "IslandPalm_0", "IslandPalm_1", "IslandPalm_2", "IslandPalm_3", "IslandPalm_4", "IslandPalm_5"
        };
        foreach (string p in oldParts)
        {
            Transform t = island.Find(p);
            if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        // Sweep any stray lighthouse child just in case
        for (int i = island.childCount - 1; i >= 0; i--)
        {
            Transform ch = island.GetChild(i);
            if (ch.name.IndexOf("Lighthouse", StringComparison.OrdinalIgnoreCase) >= 0)
                UnityEngine.Object.DestroyImmediate(ch.gameObject);
        }

        // Three 100%-UNIFORM-SCALE interlocking Hunyuan V3.6 Persian Gulf outcrops (ZERO stretching, 1 GPU-instanced draw call!)
        var islandPieces = new List<Transform>
        {
            InstantiateClean(curvedPrefabs["ForkIsland"], "ForkIsland_Bow_3D",   island,
                mirror ? new Vector3(-0.08f,  0.00f,  13.1f) : new Vector3( 0.08f,  0.00f, -13.1f),
                new Vector3(0f, mirror ? 184.0f :   4.0f, 0f), Vector3.one * 0.96f).transform,
            InstantiateClean(curvedPrefabs["ForkIsland"], "ForkIsland_Mid_3D",   island,
                mirror ? new Vector3( 0.10f,  0.05f,  -0.3f) : new Vector3(-0.10f,  0.05f,   0.3f),
                new Vector3(0f, mirror ? 357.5f : 177.5f, 0f), Vector3.one * 1.08f).transform,
            InstantiateClean(curvedPrefabs["ForkIsland"], "ForkIsland_Stern_3D", island,
                mirror ? new Vector3(-0.06f, -0.02f, -13.4f) : new Vector3( 0.06f, -0.02f,  13.4f),
                new Vector3(0f, mirror ? 175.0f :  -5.0f, 0f), Vector3.one * 0.92f).transform,
        };

        // Pre-transform actual Unity-imported ForkIsland triangles into CentralForkIsland local space
        // so every palm & boulder is grounded directly onto the exact Unity mesh surface (ZERO floating ever!)
        var tris = CollectIslandTriangles(islandPieces);

        void PlaceGrounded(GameObject prefab, string objName, float x, float z, float yawDeg, float uniformScale, float footprintRadius, float sinkDepth, float fallbackY, float tiltX = 0f, float tiltZ = 0f)
        {
            float px = mirror ? -x : x;
            float pz = mirror ? -z : z;
            float yRot = mirror ? (yawDeg + 180f) : yawDeg;
            float surfY = SampleMinSurfaceY(tris, px, pz, footprintRadius, fallbackY);
            float finalY = surfY - sinkDepth;
            Debug.Log($"[Props3D] Grounded {(mirror ? "ForkL" : "ForkR")}:{objName,-22} pos=({px,6:F2}, {finalY,5:F2}, {pz,6:F2}) surfY={surfY:F2}");
            InstantiateClean(prefab, objName, island, new Vector3(px, finalY, pz), new Vector3(tiltX, yRot, tiltZ), Vector3.one * uniformScale);
        }

        // Boat-matched 100%-uniform CoastalBoulders grounded directly onto reef tips & sandy cove saddles
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_Bow",    0.05f, -21.0f,  20.0f, 0.80f, 0.45f, 0.18f,  0.02f);
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_CoveL", -1.75f,  -6.8f, 118.0f, 0.74f, 0.40f, 0.18f,  0.05f);
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_CoveR",  1.70f,  -6.2f, -52.0f, 0.70f, 0.40f, 0.18f,  0.05f);
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_MidL",  -1.85f,   7.2f, 145.0f, 0.72f, 0.40f, 0.18f,  0.05f);
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_MidR",   1.75f,   7.8f, -38.0f, 0.74f, 0.40f, 0.18f,  0.05f);
        PlaceGrounded(curvedPrefabs["CoastalBoulders"], "IslandBoulders_Stern", -0.05f,  20.4f, 195.0f, 0.78f, 0.45f, 0.18f,  0.02f);

        // Boat-proportioned slender Persian Gulf Date Palms grounded directly onto the actual Unity ForkIsland triangles!
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_0",  0.35f, -13.6f, 125.0f, 0.96f, 0.24f, 0.14f, 0.85f,  2.5f, -3.0f);
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_1", -0.55f, -11.4f,  28.0f, 0.78f, 0.22f, 0.14f, 0.75f, -3.5f,  4.0f);
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_2",  0.25f,  -0.6f, 215.0f, 1.08f, 0.26f, 0.14f, 1.15f,  2.0f,  2.5f);
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_3", -0.60f,   2.2f, 315.0f, 0.84f, 0.22f, 0.14f, 0.95f, -2.5f, -4.0f);
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_4",  0.35f,  11.8f,  68.0f, 0.94f, 0.24f, 0.14f, 0.95f,  3.0f, -2.5f);
        PlaceGrounded(curvedPrefabs["DatePalm"], "IslandPalm_5", -0.45f,  14.1f, 185.0f, 0.76f, 0.22f, 0.14f, 0.85f, -3.0f,  3.5f);
    }

    private struct IslandTri { public Vector3 a, b, c; }

    private static List<IslandTri> CollectIslandTriangles(List<Transform> pieces)
    {
        var list = new List<IslandTri>(8192);
        foreach (Transform piece in pieces)
        {
            if (piece == null) continue;
            MeshFilter mf = piece.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Mesh m = mf.sharedMesh;
            Vector3[] verts = m.vertices;
            int[] idx = m.triangles;
            Matrix4x4 mat = Matrix4x4.TRS(piece.localPosition, piece.localRotation, piece.localScale);
            for (int i = 0; i + 2 < idx.Length; i += 3)
            {
                list.Add(new IslandTri
                {
                    a = mat.MultiplyPoint3x4(verts[idx[i]]),
                    b = mat.MultiplyPoint3x4(verts[idx[i + 1]]),
                    c = mat.MultiplyPoint3x4(verts[idx[i + 2]]),
                });
            }
        }
        return list;
    }

    private static float SampleMinSurfaceY(List<IslandTri> tris, float x, float z, float radius, float fallbackY)
    {
        Vector2[] offsets =
        {
            Vector2.zero,
            new Vector2( radius, 0f),
            new Vector2(-radius, 0f),
            new Vector2(0f,  radius),
            new Vector2(0f, -radius),
        };
        float minHitY = float.PositiveInfinity;
        int hitCount = 0;
        foreach (Vector2 off in offsets)
        {
            if (TryRaycastDownY(tris, x + off.x, z + off.y, out float hitY))
            {
                if (hitY < minHitY) minHitY = hitY;
                hitCount++;
            }
        }
        return hitCount > 0 ? minHitY : fallbackY;
    }

    private static bool TryRaycastDownY(List<IslandTri> tris, float x, float z, out float bestY)
    {
        bestY = float.NegativeInfinity;
        bool hit = false;
        for (int i = 0; i < tris.Count; i++)
        {
            IslandTri t = tris[i];
            // Fast 2D XZ bounding check
            float minX = Mathf.Min(t.a.x, Mathf.Min(t.b.x, t.c.x));
            float maxX = Mathf.Max(t.a.x, Mathf.Max(t.b.x, t.c.x));
            if (x < minX || x > maxX) continue;
            float minZ = Mathf.Min(t.a.z, Mathf.Min(t.b.z, t.c.z));
            float maxZ = Mathf.Max(t.a.z, Mathf.Max(t.b.z, t.c.z));
            if (z < minZ || z > maxZ) continue;

            // Barycentric coordinates in XZ plane
            float v0x = t.c.x - t.a.x, v0z = t.c.z - t.a.z;
            float v1x = t.b.x - t.a.x, v1z = t.b.z - t.a.z;
            float v2x = x - t.a.x,     v2z = z - t.a.z;
            float denom = v0x * v1z - v0z * v1x;
            if (Mathf.Abs(denom) < 1e-7f) continue;
            float u = (v2x * v1z - v2z * v1x) / denom;
            float v = (v0x * v2z - v0z * v2x) / denom;
            if (u >= -1e-4f && v >= -1e-4f && (u + v) <= 1.0001f)
            {
                float y = t.a.y + u * (t.c.y - t.a.y) + v * (t.b.y - t.a.y);
                if (y > bestY)
                {
                    bestY = y;
                    hit = true;
                }
            }
        }
        return hit;
    }

    // =========================================================================
    // 5. GameScene.unity (Bright Daylight, Textured Islands, Fortress/Palms & Ships)
    // =========================================================================

    private static void UpgradeGameScene(Material realisticSkyMat)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 5a. Player vessel scales
        ApplyPlayerVesselScalesInScene();

        // 5b. Horizon World: Clean, Photorealistic Eroded Persian Gulf Coastlines (ZERO trees, ZERO cube buildings, ZERO lighthouses!)
        GameObject horizonRoot = FindInScene(scene, "PersianGulf_HorizonWorld");
        if (horizonRoot != null)
        {
            UpgradeRealisticHorizonCoastlines(horizonRoot.transform);
        }

        // 5c. Start Chunk ("Chunk Satrt") — distinct coastal boats (13.8m & 19.1m) + 55m patrol frigate
        GameObject startChunk = FindInScene(scene, "Chunk Satrt");
        if (startChunk != null)
        {
            Transform startEnv = startChunk.transform.Find("Enviroment/Sea_Start_Env");
            if (startEnv != null)
            {
                UpgradeNamedShip(startEnv.Find("StartLenj_L"), curvedPrefabs["FishingBoatA"], "FishingBoatA_3D", Vector3.zero, Vector3.zero, Vector3.one * 0.92f);
                UpgradeNamedShip(startEnv.Find("StartLenj_R"), curvedPrefabs["FishingBoatB"], "FishingBoatB_3D", Vector3.zero, Vector3.zero, Vector3.one * 1.32f);
                UpgradeNamedShip(startEnv.Find("StartFrigate_R"), curvedPrefabs["PatrolDestroyer"], "PatrolDestroyer_3D", Vector3.zero, Vector3.zero, new Vector3(1.35f, 1.30f, 1.38f));

                Transform startSea = startEnv.Find("SeaSurface");
                if (startSea != null)
                {
                    MeshRenderer smr = startSea.GetComponent<MeshRenderer>();
                    if (smr != null)
                    {
                        smr.shadowCastingMode = ShadowCastingMode.Off;
                        smr.receiveShadows = false;
                        smr.lightProbeUsage = LightProbeUsage.BlendProbes;
                        smr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                        smr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                        EditorUtility.SetDirty(smr);
                    }
                }
            }
        }

        // 5d. Sync Chunk 0, Chunk 0 (1), Chunk 0 (2) prefab instances
        string[] chunkNames = { "Chunk 0", "Chunk 0 (1)", "Chunk 0 (2)" };
        float[] chunkZs = { 50f, 250f, 450f };
        for (int i = 0; i < chunkNames.Length; i++)
        {
            GameObject c = FindInScene(scene, chunkNames[i]);
            if (c != null)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(c))
                    PrefabUtility.RevertPrefabInstance(c, InteractionMode.AutomatedAction);
                c.transform.position = new Vector3(0f, -1.3f, chunkZs[i]);
            }
        }

        // 5e. Apply Bright Sunlit Daylight Atmosphere, Trilight Ambient, Custom HDRI Reflections & ACES Volume
        ApplyRealisticAtmosphereAndPostProcess(scene, realisticSkyMat);

        // 5f. Sync PlaneCameraController serialized bob & boost FOV so scene never holds stale values
        PlaneCameraController camCtrl = UnityEngine.Object.FindFirstObjectByType<PlaneCameraController>();
        if (camCtrl != null)
        {
            SerializedObject so = new SerializedObject(camCtrl);
            SerializedProperty bobProp = so.FindProperty("bobAmount");
            if (bobProp != null) bobProp.floatValue = 0.04f;
            SerializedProperty fovProp = so.FindProperty("speedFOV");
            if (fovProp != null) fovProp.floatValue = 76f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(camCtrl);
        }

        // Verify zero lighthouses, zero off-lane rocket turrets, and zero horizon buildings/trees remain in GameScene.unity
        int strayLighthouses = 0;
        int strayTurrets = 0;
        int strayHorizonBuildings = 0;
        int strayHorizonTrees = 0;
        foreach (GameObject rootObj in scene.GetRootGameObjects())
        {
            bool inHorizon = rootObj.name == "PersianGulf_HorizonWorld";
            foreach (Transform tr in rootObj.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                if (tr.name.IndexOf("Lighthouse", StringComparison.OrdinalIgnoreCase) >= 0)
                    strayLighthouses++;
                if (tr.name.IndexOf("SeaDefenseTurret", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tr.name.IndexOf("SeaTurret", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tr.name.IndexOf("Patriot", StringComparison.OrdinalIgnoreCase) >= 0)
                    strayTurrets++;
                if (inHorizon)
                {
                    if (tr.name.IndexOf("Bldg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tr.name.IndexOf("Skyline", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tr.name.IndexOf("Fort", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tr.name.IndexOf("House", StringComparison.OrdinalIgnoreCase) >= 0)
                        strayHorizonBuildings++;
                    if (tr.name.IndexOf("Palm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tr.name.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0)
                        strayHorizonTrees++;
                }
            }
        }
        Debug.Log($"[Props3D] Sweep check in GameScene.unity: lighthouses={strayLighthouses}, turrets={strayTurrets}, horizonBuildings={strayHorizonBuildings}, horizonTrees={strayHorizonTrees}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Props3D] Saved GameScene.unity with bright sunlit daylight, clean realistic coastlines (zero horizon buildings/trees) & broadside OilTanker target!");
    }

    private static void UpgradeRealisticHorizonCoastlines(Transform horizonRoot)
    {
        // Configure crisp seamless rock & sand PBR textures
        string rockAlbPath = "Assets/PersianGulf/TerrainTextures/PG_RealRock_Albedo.png";
        string rockNrmPath = "Assets/PersianGulf/TerrainTextures/PG_RealRock_Normal.png";
        string sandAlbPath = "Assets/PersianGulf/TerrainTextures/PG_RealSand_Albedo.png";
        string sandNrmPath = "Assets/PersianGulf/TerrainTextures/PG_RealSand_Normal.png";

        ConfigureCoastTexture(rockAlbPath, isNormal: false, isSrgb: true);
        ConfigureCoastTexture(rockNrmPath, isNormal: true,  isSrgb: false);
        ConfigureCoastTexture(sandAlbPath, isNormal: false, isSrgb: true);
        ConfigureCoastTexture(sandNrmPath, isNormal: true,  isSrgb: false);

        Texture2D rockAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(rockAlbPath);
        Texture2D rockNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(rockNrmPath);
        Texture2D sandAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(sandAlbPath);
        Texture2D sandNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(sandNrmPath);

        Shader coastShader = Shader.Find("EndlessInSea/URP Persian Gulf Coastline");
        if (coastShader == null)
            throw new Exception("Shader 'EndlessInSea/URP Persian Gulf Coastline' not found!");

        // Import sculpted eroded coastal meshes cleanly
        Mesh meshQeshm  = LoadCoastMesh("Assets/PersianGulf/Coast3D/PG_Coast_QeshmMesa.fbx");
        Mesh meshHormuz = LoadCoastMesh("Assets/PersianGulf/Coast3D/PG_Coast_HormuzIsland.fbx");
        Mesh meshKish   = LoadCoastMesh("Assets/PersianGulf/Coast3D/PG_Coast_KishAtoll.fbx");
        Mesh meshZagros = LoadCoastMesh("Assets/PersianGulf/Coast3D/PG_Coast_ZagrosRange.fbx");

        Material matQeshm = CreateOrUpdateCoastMaterial(
            "Assets/PersianGulf/Materials/PG_CoastMat_Qeshm.mat", coastShader, rockAlb, rockNrm, sandAlb, sandNrm,
            rockTint:  new Color(0.84f, 0.77f, 0.67f, 1f),
            sandTint:  new Color(0.93f, 0.87f, 0.75f, 1f),
            crestTint: new Color(0.90f, 0.85f, 0.77f, 1f),
            hazeStrength: 0.62f, worldTile: 0.024f, bumpStrength: 1.15f, crestStart: 10f, crestEnd: 22f);

        Material matHormuz = CreateOrUpdateCoastMaterial(
            "Assets/PersianGulf/Materials/PG_CoastMat_Hormuz.mat", coastShader, rockAlb, rockNrm, sandAlb, sandNrm,
            rockTint:  new Color(0.82f, 0.64f, 0.53f, 1f),
            sandTint:  new Color(0.91f, 0.82f, 0.69f, 1f),
            crestTint: new Color(0.86f, 0.72f, 0.62f, 1f),
            hazeStrength: 0.62f, worldTile: 0.026f, bumpStrength: 1.25f, crestStart: 12f, crestEnd: 25f);

        Material matKish = CreateOrUpdateCoastMaterial(
            "Assets/PersianGulf/Materials/PG_CoastMat_Kish.mat", coastShader, rockAlb, rockNrm, sandAlb, sandNrm,
            rockTint:  new Color(0.88f, 0.83f, 0.73f, 1f),
            sandTint:  new Color(0.95f, 0.90f, 0.79f, 1f),
            crestTint: new Color(0.94f, 0.89f, 0.80f, 1f),
            hazeStrength: 0.68f, worldTile: 0.026f, bumpStrength: 0.95f, crestStart: 5f, crestEnd: 11f);

        Material matLarak = CreateOrUpdateCoastMaterial(
            "Assets/PersianGulf/Materials/PG_CoastMat_Larak.mat", coastShader, rockAlb, rockNrm, sandAlb, sandNrm,
            rockTint:  new Color(0.84f, 0.74f, 0.61f, 1f),
            sandTint:  new Color(0.92f, 0.85f, 0.73f, 1f),
            crestTint: new Color(0.89f, 0.81f, 0.70f, 1f),
            hazeStrength: 0.68f, worldTile: 0.026f, bumpStrength: 1.10f, crestStart: 8f, crestEnd: 18f);

        Material matZagros = CreateOrUpdateCoastMaterial(
            "Assets/PersianGulf/Materials/PG_CoastMat_Zagros.mat", coastShader, rockAlb, rockNrm, sandAlb, sandNrm,
            rockTint:  new Color(0.76f, 0.73f, 0.69f, 1f),
            sandTint:  new Color(0.84f, 0.80f, 0.74f, 1f),
            crestTint: new Color(0.82f, 0.80f, 0.78f, 1f),
            hazeStrength: 0.78f, worldTile: 0.018f, bumpStrength: 1.05f, crestStart: 14f, crestEnd: 32f);

        Transform drift = horizonRoot.Find("Islands_Drift");
        if (drift != null)
        {
            // Authentic, asymmetric Strait of Hormuz international shipping lanes:
            // Eastbound outbound tankers + Westbound inbound freighters staggered organically in depth,
            // lateral offset, scale, and diagonal cruising headings (NEVER parked symmetrically face-to-face!).
            PlaceOrUpgradeHorizonShip(drift, "Hormuz_Supertanker_E",  horizonPrefabs["OilTanker"], "OilTanker_3D",
                new Vector3( 182f, 0f, 325f), new Vector3(0f,  19f, 0f), new Vector3(1.18f, 1.14f, 1.22f));
            PlaceOrUpgradeHorizonShip(drift, "Hormuz_Supertanker_W",  horizonPrefabs["CargoShip"], "CargoShip_3D",
                new Vector3(-164f, 0f, 410f), new Vector3(0f, 166f, 0f), new Vector3(1.08f, 1.05f, 1.12f));
            PlaceOrUpgradeHorizonShip(drift, "Hormuz_Cargo_MidEast",  horizonPrefabs["CargoShip"], "CargoMidEast_3D",
                new Vector3( 134f, 0f, 495f), new Vector3(0f, -16f, 0f), new Vector3(0.94f, 0.92f, 0.96f));
            PlaceOrUpgradeHorizonShip(drift, "Hormuz_Tanker_Far",     horizonPrefabs["OilTanker"], "OilTankerFar_3D",
                new Vector3( 242f, 0f, 595f), new Vector3(0f,  28f, 0f), new Vector3(1.26f, 1.20f, 1.30f));
            PlaceOrUpgradeHorizonShip(drift, "Hormuz_Tanker_WestFar", horizonPrefabs["OilTanker"], "OilTankerWestFar_3D",
                new Vector3(-212f, 0f, 690f), new Vector3(0f, 152f, 0f), new Vector3(1.22f, 1.18f, 1.26f));

            // Rebuild EVERY surrounding island clean: ZERO buildings, ZERO cube skylines, ZERO fortress, ZERO trees!
            RebuildCleanCoastIsland(drift, "Island_Qeshm",        new Vector3(-325f, 0f, 315f), "Qeshm_ErodedMesa",     meshQeshm,  matQeshm,  new Vector3(0f,   8f, 0f), Vector3.one);
            RebuildCleanCoastIsland(drift, "Island_Hormuz",       new Vector3( 300f, 0f, 270f), "Hormuz_ErodedRidges",  meshHormuz, matHormuz, new Vector3(0f, -18f, 0f), Vector3.one);
            RebuildCleanCoastIsland(drift, "Island_Kish",         new Vector3(-305f, 0f, 565f), "Kish_CoralHeadland",   meshKish,   matKish,   new Vector3(0f,  16f, 0f), Vector3.one);
            RebuildCleanCoastIsland(drift, "Island_Larak_Hengam", new Vector3( 340f, 0f, 535f), "Larak_ErodedHeadland", meshHormuz, matLarak,  new Vector3(0f,  42f, 0f), new Vector3(0.82f, 0.64f, 0.85f));
        }

        Transform farBackdrop = horizonRoot.Find("Far_Backdrop");
        if (farBackdrop != null)
        {
            ClearChildren(farBackdrop);
            CreateCleanCoastMeshObj("Hormozgan_FarCoast_E", farBackdrop, meshZagros, matZagros, new Vector3( 430f, 0f, 710f), new Vector3(0f, -20f, 0f), new Vector3(1.15f, 0.95f, 1.05f));
            CreateCleanCoastMeshObj("Hormozgan_FarCoast_W", farBackdrop, meshZagros, matZagros, new Vector3(-470f, 0f, 820f), new Vector3(0f,  24f, 0f), new Vector3(1.05f, 0.78f, 1.00f));
        }

        Debug.Log("[Props3D] Rebuilt surrounding Persian Gulf horizon coastlines with eroded 3D landforms, natural shipping lanes, and ZERO horizon trees/buildings!");
    }

    private static void PlaceOrUpgradeHorizonShip(Transform drift, string shipName, GameObject prefab, string visualName, Vector3 localPos, Vector3 localEuler, Vector3 visualScale)
    {
        Transform ship = drift.Find(shipName);
        if (ship == null)
        {
            GameObject go = new GameObject(shipName);
            go.transform.SetParent(drift, false);
            ship = go.transform;
        }
        ship.localPosition = localPos;
        ship.localRotation = Quaternion.Euler(localEuler);
        ship.localScale = Vector3.one;
        UpgradeNamedShip(ship, prefab, visualName, Vector3.zero, Vector3.zero, visualScale);
    }

    private static void RebuildCleanCoastIsland(Transform drift, string islandName, Vector3 localPos, string meshObjName, Mesh mesh, Material mat, Vector3 euler, Vector3 scale)
    {
        Transform island = drift.Find(islandName);
        if (island == null)
        {
            GameObject go = new GameObject(islandName);
            go.transform.SetParent(drift, false);
            island = go.transform;
        }
        ClearChildren(island);
        island.localPosition = localPos;
        island.localRotation = Quaternion.identity;
        island.localScale = Vector3.one;
        CreateCleanCoastMeshObj(meshObjName, island, mesh, mat, Vector3.zero, euler, scale);
    }

    private static void CreateCleanCoastMeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 euler, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;

        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    private static Mesh LoadCoastMesh(string fbxPath)
    {
        ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (mi != null)
        {
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.meshCompression = ModelImporterMeshCompression.Low;
            mi.importNormals = ModelImporterNormals.Import;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.SaveAndReimport();
        }
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (asset is Mesh m) return m;
        }
        throw new Exception($"No Mesh found in coastal FBX: {fbxPath}");
    }

    private static void ConfigureCoastTexture(string texPath, bool isNormal, bool isSrgb)
    {
        TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (ti == null) throw new Exception($"Coast texture missing: {texPath}");
        ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = isSrgb;
        ti.mipmapEnabled = true;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 8;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.maxTextureSize = 1024;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        TextureImporterPlatformSettings webgl = ti.GetPlatformTextureSettings("WebGL");
        webgl.overridden = true;
        webgl.maxTextureSize = 1024;
        webgl.textureCompression = TextureImporterCompression.CompressedHQ;
        webgl.crunchedCompression = !isNormal;
        webgl.compressionQuality = isNormal ? 100 : 88;
        ti.SetPlatformTextureSettings(webgl);
        ti.SaveAndReimport();
    }

    private static Material CreateOrUpdateCoastMaterial(
        string matPath, Shader shader,
        Texture2D rockAlb, Texture2D rockNrm, Texture2D sandAlb, Texture2D sandNrm,
        Color rockTint, Color sandTint, Color crestTint,
        float hazeStrength, float worldTile, float bumpStrength, float crestStart, float crestEnd)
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
        mat.SetTexture("_RockMap", rockAlb);
        mat.SetTexture("_RockNormal", rockNrm);
        mat.SetTexture("_SandMap", sandAlb);
        mat.SetTexture("_SandNormal", sandNrm);
        mat.SetColor("_RockTint", rockTint);
        mat.SetColor("_SandTint", sandTint);
        mat.SetColor("_CrestTint", crestTint);
        mat.SetColor("_HazeColor", new Color(0.75f, 0.83f, 0.90f, 1f));
        mat.SetFloat("_WorldTileScale", worldTile);
        mat.SetFloat("_DetailTileScale", worldTile * 3.6f);
        mat.SetFloat("_BumpStrength", bumpStrength);
        mat.SetFloat("_SeaLevelY", -3.0f);
        mat.SetFloat("_WetBandHeight", 1.85f);
        mat.SetFloat("_ShoreFoamHeight", 0.50f);
        mat.SetFloat("_CliffSlopeMin", 0.64f);
        mat.SetFloat("_CliffSlopeMax", 0.87f);
        mat.SetFloat("_CrestHeightStart", crestStart);
        mat.SetFloat("_CrestHeightEnd", crestEnd);
        mat.SetFloat("_HazeStart", 180f);
        mat.SetFloat("_HazeEnd", 1250f);
        mat.SetFloat("_HazeStrength", hazeStrength);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ReplaceOrAddHorizonProps(Transform parent, string prefix, GameObject prefab, (Vector3 pos, float yaw, float scale)[] placements)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform ch = parent.GetChild(i);
            if (ch.name.StartsWith(prefix))
                UnityEngine.Object.DestroyImmediate(ch.gameObject);
        }
        for (int i = 0; i < placements.Length; i++)
        {
            var p = placements[i];
            InstantiateClean(prefab, $"{prefix}{i}", parent, p.pos, new Vector3(0f, p.yaw, 0f), Vector3.one * p.scale);
        }
    }

    private static void ApplyPlayerVesselScalesInScene()
    {
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        if (pc == null) return;
        Transform player = pc.transform;

        var map = new (string objName, VesselType type)[]
        {
            ("Vessel_Taregh", VesselType.Taregh),
            ("Vessel_Heydar110", VesselType.Heydar110),
            ("Vessel_Azarakhsh", VesselType.Azarakhsh),
            ("Vessel_Almohandes", VesselType.Almohandes),
        };

        foreach (var entry in map)
        {
            Transform tr = player.Find(entry.objName);
            if (tr == null) continue;
            SeaVesselProfile prof = SeaVesselProfile.CreateProfile(entry.type);
            tr.localScale = prof.visualScale;
            EditorUtility.SetDirty(tr);
        }

        BoxCollider col = player.GetComponent<BoxCollider>();
        if (col != null)
        {
            SeaVesselProfile defProf = SeaVesselProfile.CreateTareghProfile();
            col.size = defProf.colliderSize;
            col.center = defProf.colliderCenter;
            EditorUtility.SetDirty(col);
        }
    }

    private static void ApplyRealisticAtmosphereAndPostProcess(Scene scene, Material realisticSkyMat)
    {
        if (realisticSkyMat != null)
            RenderSettings.skybox = realisticSkyMat;

        // CRITICAL FOR HEADLESS (-nographics) + WEBGL BRIGHTNESS:
        // Use Trilight Ambient (never bakes black!) + Custom Reflection Cubemap pointing directly to kloppenheim_06_puresky_4k!
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.96f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.82f, 0.89f, 0.95f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.50f, 0.60f, 1f);

        if (skyCube != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = skyCube;
            RenderSettings.reflectionIntensity = 1.15f;
        }

        // Seamless sunlit coastal horizon mist matching kloppenheim_06_puresky_4k.hdr
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.83f, 0.90f, 1f);
        RenderSettings.fogStartDistance = 260f;
        RenderSettings.fogEndDistance = 1850f;

        // Bright golden Persian Gulf afternoon sun shining ONTO the player boat, mines, islands & broadside carrier!
        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                l.color = new Color(1.0f, 0.97f, 0.91f, 1f);
                l.intensity = 2.05f;
                l.transform.rotation = Quaternion.Euler(40f, -38f, 0f);
                RenderSettings.sun = l;
                EditorUtility.SetDirty(l);
                break;
            }
        }

        // Bind real _SkyCube directly onto the Persian Gulf Ocean Water material!
        Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat");
        if (waterMat != null)
        {
            if (waterMat.HasProperty("_SkyZenithColor"))
                waterMat.SetColor("_SkyZenithColor", new Color(0.26f, 0.54f, 0.84f, 1f));
            if (waterMat.HasProperty("_SkyHorizonColor"))
                waterMat.SetColor("_SkyHorizonColor", new Color(0.76f, 0.84f, 0.92f, 1f));
            if (waterMat.HasProperty("_SpecularStrength"))
                waterMat.SetFloat("_SpecularStrength", 2.8f);
            if (skyCube != null && waterMat.HasProperty("_SkyCube"))
            {
                waterMat.SetTexture("_SkyCube", skyCube);
                waterMat.EnableKeyword("_SKYCUBE");
            }
            EditorUtility.SetDirty(waterMat);
        }

        // Bright, crisp ACES Filmic Tonemapping + Subtle Bloom Global Volume
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);
        }

        if (!profile.TryGet<Tonemapping>(out var tone))
            tone = profile.Add<Tonemapping>(true);
        tone.active = true;
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.ACES;

        if (!profile.TryGet<Bloom>(out var bloom))
            bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1.22f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.18f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.60f;
        bloom.maxIterations.overrideState = true;
        bloom.maxIterations.value = 4;
        bloom.highQualityFiltering.overrideState = true;
        bloom.highQualityFiltering.value = false;

        if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
            colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.active = true;
        colorAdj.postExposure.overrideState = true;
        colorAdj.postExposure.value = 0.26f; // Compensates ACES midtone compression so daylight stays bright & crisp!
        colorAdj.contrast.overrideState = true;
        colorAdj.contrast.value = 6f;
        colorAdj.saturation.overrideState = true;
        colorAdj.saturation.value = 9f;

        EditorUtility.SetDirty(profile);

        GameObject volObj = FindInScene(scene, "GlobalVolume_PersianGulf");
        if (volObj == null)
            volObj = new GameObject("GlobalVolume_PersianGulf");
        Volume vol = volObj.GetComponent<Volume>();
        if (vol == null) vol = volObj.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.weight = 1f;
        vol.sharedProfile = profile;
        EditorUtility.SetDirty(vol);

        Camera mainCam = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            var uacd = mainCam.GetUniversalAdditionalCameraData();
            if (uacd != null)
            {
                uacd.renderPostProcessing = true;
                uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                EditorUtility.SetDirty(uacd);
            }
        }

        Debug.Log("[Props3D] Applied bright sunlit Trilight Ambient + Custom HDRI Cubemap reflections + ACES (+0.26 EV) Global Volume.");
    }

    private static void RemoveHorizonIslandLighthouse(Transform island, string oldTowerName, string oldBeaconName)
    {
        if (island == null) return;
        string[] names = { oldTowerName, oldBeaconName, oldTowerName + "_3D" };
        foreach (string n in names)
        {
            Transform t = island.Find(n);
            if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }
        for (int i = island.childCount - 1; i >= 0; i--)
        {
            Transform ch = island.GetChild(i);
            if (ch.name.IndexOf("Lighthouse", StringComparison.OrdinalIgnoreCase) >= 0)
                UnityEngine.Object.DestroyImmediate(ch.gameObject);
        }
    }

    // =========================================================================
    // 6. Verification Audit
    // =========================================================================

    private static void LogVerificationAudit()
    {
        Debug.Log("[Props3D] --- VERIFICATION AUDIT ---");
        int totalUniqueTris = 0;
        foreach (PropSpec spec in AllProps)
        {
            GameObject p = curvedPrefabs[spec.Name];
            MeshFilter mf = p.GetComponent<MeshFilter>();
            MeshRenderer mr = p.GetComponent<MeshRenderer>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            Material mat = mr != null ? mr.sharedMaterial : null;
            int tris = m != null ? m.triangles.Length / 3 : 0;
            totalUniqueTris += tris;
            Debug.Log($"[Props3D] {spec.Name,-16} | tris={tris,5} | skyCube={mat?.GetTexture("_SkyCube") != null} | inst={mat?.enableInstancing}");
        }
        Debug.Log($"[Props3D] Skybox={RenderSettings.skybox?.name} | Ambient={RenderSettings.ambientMode} | Refl={RenderSettings.defaultReflectionMode} (customCube={RenderSettings.customReflectionTexture != null})");
        Debug.Log($"[Props3D] Total unique triangles across all {AllProps.Length} modular props: {totalUniqueTris}");
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static void UpgradeNamedShip(Transform target, GameObject prefab, string childName, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
    {
        if (target == null || prefab == null) return;
        ClearChildren(target);
        InstantiateClean(prefab, childName, target, localPos, localEuler, localScale);
    }

    private static GameObject InstantiateClean(GameObject prefab, string name, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = name;
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = Quaternion.Euler(localEuler);
        inst.transform.localScale = localScale;
        return inst;
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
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
