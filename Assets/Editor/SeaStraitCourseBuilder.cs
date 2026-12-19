using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Upgrades Endless In Sea into a wide maritime strait with:
/// - Sweeping Left & Right curved channels (S-curve feel with coastal capes & guide buoys)
/// - Tactile Island Fork chunks (Safe wide channel vs Risk/Reward channel with Shields, Boosts & Coin ribbons)
/// - Forgiving CV-friendly island side deflection (SeaIslandDeflector)
/// - Wider playable sea corridor (xLimit = 10.5m) & elevated forward-looking sea camera
/// Preserves existing Sea_Canvas UI and USV/Speedboat vessel models untouched.
/// </summary>
public static class SeaStraitCourseBuilder
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ChunkPrefabPath = "Assets/Prefabs/Game/Chunk.prefab";
    private const string MatFolder = "Assets/GreyscaleSea/Materials";
    private const string ReportPath = "Temp/sea_strait_build_report.txt";

    private const float SeaLevelY = -3f;
    private const float ChunkRootY = -1.3f;
    private const float ChunkWaterLocalY = SeaLevelY - ChunkRootY; // -1.7f -> world Y = -3.0f
    private const float ChunkLength = 200f;

    private static Material matSeaSurface;
    private static Material matHullDark;
    private static Material matHullMid;
    private static Material matHullLight;
    private static Material matAccentBright;
    private static Material matHazardBlack;

    private static GameObject obstaclePrefab;
    private static GameObject shieldPrefab;
    private static GameObject speedPrefab;
    private static GameObject coinPrefab;
    private static GameObject turretPrefab;

    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Build Curved & Forked Sea Strait Course")]
    public static void BuildCourse()
    {
        report = new StringBuilder();
        Log("Starting Curved & Forked Sea Strait Course Build...");

        try
        {
            LoadAssets();
            RebuildChunkPrefabWithStraitVariants();
            UpdateGameSceneForWideStrait();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("SUCCESS: Wide curved & forked Sea Strait course built cleanly!");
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
        Debug.Log("[SeaStraitCourse] " + msg);
    }

    private static void LoadAssets()
    {
        matSeaSurface = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/SeaSurface_Gray.mat");
        matHullDark = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/HullDark_Gray.mat");
        matHullMid = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/HullMid_Gray.mat");
        matHullLight = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/HullLight_Gray.mat");
        matAccentBright = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/AccentBright_Gray.mat");
        matHazardBlack = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/HazardBlack_Gray.mat");

        obstaclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Game/Obstacle.prefab");
        shieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Game/Shield.prefab");
        speedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Game/Speed.prefab");
        coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Game/Coin.prefab");
        turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Game/Patriot.prefab");

        if (matSeaSurface == null || obstaclePrefab == null)
            throw new Exception("Missing base greyscale materials or game prefabs. Run SeaConversionBuilder first.");
    }

    // =========================================================================
    // 1. Rebuild Chunk.prefab with 4 Seamless Sea Strait Variants + Open Bay Finale
    // =========================================================================

    private static void RebuildChunkPrefabWithStraitVariants()
    {
        GameObject root = new GameObject("Chunk");
        root.transform.position = new Vector3(0f, ChunkRootY, 0f);

        WorldChunk worldChunk = root.AddComponent<WorldChunk>();
        ChunkContent fallbackContent = root.AddComponent<ChunkContent>();

        GameObject envRoot = new GameObject("Enviroment");
        envRoot.transform.SetParent(root.transform, false);
        envRoot.transform.localPosition = new Vector3(0f, ChunkWaterLocalY, 0f);

        // 4 Seamless Strait Variants (all enter/exit cleanly at x=0, ±11.5m buoys)
        GameObject varCurveRight = BuildCurvedStraitVariant("Sea_Curve_Right", envRoot.transform, curveSign: +1f);
        GameObject varCurveLeft = BuildCurvedStraitVariant("Sea_Curve_Left", envRoot.transform, curveSign: -1f);
        GameObject varForkRiskRight = BuildIslandForkVariant("Sea_Fork_RiskRight", envRoot.transform, riskSign: +1f);
        GameObject varForkRiskLeft = BuildIslandForkVariant("Sea_Fork_RiskLeft", envRoot.transform, riskSign: -1f);

        varCurveLeft.SetActive(false);
        varForkRiskRight.SetActive(false);
        varForkRiskLeft.SetActive(false);

        // Grand Open Bay Finale with Enemy Naval Carrier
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
        Log("Rebuilt Chunk.prefab with 4 variants: CurveRight, CurveLeft, Fork_RiskRight, Fork_RiskLeft + Open Bay Finale.");
    }

    // -------------------------------------------------------------------------
    // Variant Type A: Sweeping Curved Sea Strait (Gentle S-Curve around Coastal Cape)
    // -------------------------------------------------------------------------

    private static GameObject BuildCurvedStraitVariant(string name, Transform parent, float curveSign)
    {
        GameObject variant = new GameObject(name);
        variant.transform.SetParent(parent, false);
        ChunkContent content = variant.AddComponent<ChunkContent>();

        CreateWaterPlane(variant.transform, width: 280f, length: ChunkLength);

        // Smooth bell curve peaking at ±4.4m in the middle, seamlessly returning to 0 at z=±95
        Func<float, float> curveCenterX = (z) =>
        {
            float t = Mathf.Clamp01((z + 95f) / 190f);
            float bell = Mathf.Sin(Mathf.PI * t);
            return curveSign * 4.4f * Mathf.Pow(bell, 1.35f);
        };

        // Channel marker buoys along BOTH curved edges (half-width tapers gently from 11.5m to 8.4m)
        const int buoyRows = 10;
        for (int i = 0; i < buoyRows; i++)
        {
            float z = Mathf.Lerp(-92f, 92f, i / (float)(buoyRows - 1));
            float t = Mathf.Clamp01((z + 95f) / 190f);
            float cx = curveCenterX(z);
            float halfW = Mathf.Lerp(11.5f, 8.6f, Mathf.Sin(Mathf.PI * t));
            CreateChannelBuoy(variant.transform, $"Buoy_L_{i:00}", new Vector3(cx - halfW, 0f, z), highlighted: false);
            CreateChannelBuoy(variant.transform, $"Buoy_R_{i:00}", new Vector3(cx + halfW, 0f, z), highlighted: false);
        }

        // Coastal Rocky Cape hugging the INSIDE of the curve (gives authentic strait-carving feel!)
        float innerSign = -curveSign;
        GameObject cape = new GameObject("CoastalCape");
        cape.transform.SetParent(variant.transform, false);
        cape.transform.localPosition = new Vector3(innerSign * 14.5f, 0f, 0f);
        CreatePrimitive(PrimitiveType.Cube, "CapeBase", cape.transform, new Vector3(0f, 1.8f, 0f), new Vector3(0f, curveSign * 8f, 0f), new Vector3(14f, 4.2f, 86f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "CapeRidge", cape.transform, new Vector3(innerSign * 3.5f, 5.2f, -6f), new Vector3(0f, -curveSign * 10f, 0f), new Vector3(11f, 7.5f, 58f), matHullMid);
        CreatePrimitive(PrimitiveType.Cylinder, "CapeTower", cape.transform, new Vector3(-innerSign * 3.2f, 6.5f, -14f), Vector3.zero, new Vector3(1.6f, 3.8f, 1.6f), matHullLight);
        CreatePrimitive(PrimitiveType.Sphere, "CapeBeacon", cape.transform, new Vector3(-innerSign * 3.2f, 10.6f, -14f), Vector3.zero, new Vector3(1.2f, 1.2f, 1.2f), matAccentBright);

        // Soft side deflector on the waterside edge of the cape so CV jitter slides cleanly past
        GameObject capeDefl = new GameObject("CapeDeflector");
        capeDefl.transform.SetParent(cape.transform, false);
        capeDefl.transform.localPosition = new Vector3(-innerSign * 7.2f, 1.2f, 0f);
        BoxCollider capeCol = capeDefl.AddComponent<BoxCollider>();
        capeCol.isTrigger = true;
        capeCol.size = new Vector3(2.4f, 4f, 84f);
        SeaIslandDeflector deflComp = capeDefl.AddComponent<SeaIslandDeflector>();
        SerializedObject dso = new SerializedObject(deflComp);
        dso.FindProperty("pushDirection").floatValue = curveSign;
        dso.FindProperty("deflectImpulse").floatValue = 12f;
        dso.ApplyModifiedPropertiesWithoutUndo();

        // Distant outer rock silhouettes for horizon depth
        CreatePrimitive(PrimitiveType.Cube, "OuterCliff_1", variant.transform, new Vector3(curveSign * 44f, 5f, -24f), new Vector3(0f, -22f, 0f), new Vector3(20f, 12f, 44f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "OuterCliff_2", variant.transform, new Vector3(innerSign * 48f, 7f, 48f), new Vector3(0f, 16f, 0f), new Vector3(24f, 15f, 48f), matHullMid);

        // Flanking Sea Defense Turret on the outer curve edge
        AttachDefenseTurret(variant, new Vector3(curveSign * 15.2f, 0f, 24f));

        // --- Per-Variant Gameplay Items strictly aligned along the curved strait ---
        List<GameObject> obstacles = new List<GameObject>();
        List<GameObject> coins = new List<GameObject>();
        List<GameObject> shields = new List<GameObject>();
        List<GameObject> speeds = new List<GameObject>();

        Transform obsRoot = CreateGroup("Obstacles", variant.transform);
        float[] laneOffsets = { -5.4f, -2.2f, 1.2f, 4.8f, -3.8f, 3.0f };
        for (int i = 0; i < 16; i++)
        {
            float z = Mathf.Lerp(-84f, 84f, i / 15f);
            float x = Mathf.Clamp(curveCenterX(z) + laneOffsets[(i * 5 + 1) % laneOffsets.Length], -9.6f, 9.6f);
            obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, $"Mine_{i:00}", new Vector3(x, 0f, z)));
        }

        // Graceful curved racing line of coins following the apex of the turn!
        Transform coinRoot = CreateGroup("Coins", variant.transform);
        for (int i = 0; i < 16; i++)
        {
            float z = Mathf.Lerp(-78f, 78f, i / 15f);
            float x = Mathf.Clamp(curveCenterX(z) + curveSign * 1.4f, -9.2f, 9.2f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_{i:00}", new Vector3(x, 0f, z)));
        }

        Transform shieldRoot = CreateGroup("Shields", variant.transform);
        float[] shieldZs = { -56f, -12f, 26f, 64f };
        for (int i = 0; i < shieldZs.Length; i++)
        {
            float z = shieldZs[i];
            float x = Mathf.Clamp(curveCenterX(z) + (i % 2 == 0 ? -3.0f : 3.0f), -9.0f, 9.0f);
            shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, $"Shield_{i:00}", new Vector3(x, 0f, z)));
        }

        Transform speedRoot = CreateGroup("SpeedUp", variant.transform);
        float[] speedZs = { -38f, 6f, 52f };
        for (int i = 0; i < speedZs.Length; i++)
        {
            float z = speedZs[i];
            float x = Mathf.Clamp(curveCenterX(z) + curveSign * 2.2f, -9.0f, 9.0f);
            speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, $"Speed_{i:00}", new Vector3(x, 0f, z)));
        }

        WireChunkContent(content, obstacles, coins, shields, speeds);
        return variant;
    }

    // -------------------------------------------------------------------------
    // Variant Type B: Island Fork (Safe Wide Channel vs Risk/Reward Channel)
    // -------------------------------------------------------------------------

    private static GameObject BuildIslandForkVariant(string name, Transform parent, float riskSign)
    {
        float safeSign = -riskSign;

        GameObject variant = new GameObject(name);
        variant.transform.SetParent(parent, false);
        ChunkContent content = variant.AddComponent<ChunkContent>();

        CreateWaterPlane(variant.transform, width: 280f, length: ChunkLength);

        // Outer Strait Buoys widen gently around the island from ±11.5m to ±12.8m
        const int buoyRows = 10;
        for (int i = 0; i < buoyRows; i++)
        {
            float z = Mathf.Lerp(-92f, 92f, i / (float)(buoyRows - 1));
            float t = Mathf.Clamp01((z + 95f) / 190f);
            float halfW = Mathf.Lerp(11.5f, 12.8f, Mathf.Sin(Mathf.PI * t));
            CreateChannelBuoy(variant.transform, $"OuterL_{i:00}", new Vector3(-halfW, 0f, z), highlighted: false);
            CreateChannelBuoy(variant.transform, $"OuterR_{i:00}", new Vector3(halfW, 0f, z), highlighted: false);
        }

        // Early Split Warning Buoy ahead of the island nose (player sees fork 120m+ in advance!)
        CreateChannelBuoy(variant.transform, "ForkSplitterBuoy", new Vector3(0f, 0f, -56f), highlighted: true);

        // High-visibility twin Reward Gate Beacons marking the Risk/Reward channel entrance!
        CreateChannelBuoy(variant.transform, "RewardGate_Inner", new Vector3(riskSign * 3.8f, 0f, -44f), highlighted: true);
        CreateChannelBuoy(variant.transform, "RewardGate_Outer", new Vector3(riskSign * 10.6f, 0f, -44f), highlighted: true);

        // Central Greyscale Island / Sea Fortress splitting the strait into Left & Right channels
        BuildCentralForkIsland(variant.transform);

        // Distant flanking headland rocks
        CreatePrimitive(PrimitiveType.Cube, "BayRock_L", variant.transform, new Vector3(-44f, 6f, 10f), new Vector3(0f, 14f, 0f), new Vector3(22f, 13f, 52f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "BayRock_R", variant.transform, new Vector3(44f, 5.5f, -15f), new Vector3(0f, -18f, 0f), new Vector3(22f, 12f, 50f), matHullMid);

        // Naval Defense Turret guards the Risk/Reward outer bank!
        AttachDefenseTurret(variant, new Vector3(riskSign * 14.2f, 0f, 20f));

        // --- Per-Variant Risk/Reward Item Distribution ---
        List<GameObject> obstacles = new List<GameObject>();
        List<GameObject> coins = new List<GameObject>();
        List<GameObject> shields = new List<GameObject>();
        List<GameObject> speeds = new List<GameObject>();

        Transform obsRoot = CreateGroup("Obstacles", variant.transform);
        // 1. Pre-fork & post-fork light mines (never blocking entrance)
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PreL", new Vector3(-6.2f, 0f, -76f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PreR", new Vector3(6.2f, 0f, -72f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PostL", new Vector3(-4.5f, 0f, 72f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_PostR", new Vector3(4.5f, 0f, 78f)));

        // 2. SAFE channel: only 3 forgiving well-spaced mines in wide lane (x in safeSign * [4.2..9.6])
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_Safe_0", new Vector3(safeSign * 8.6f, 0f, -16f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_Safe_1", new Vector3(safeSign * 4.8f, 0f, 12f)));
        obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, "Mine_Safe_2", new Vector3(safeSign * 8.4f, 0f, 38f)));

        // 3. RISK/REWARD channel: 9 tighter staggered mines (rewarding skillful maneuvering!)
        float[] riskMineZs = { -32f, -20f, -8f, 4f, 14f, 24f, 34f, 44f, 56f };
        float[] riskMineXs = { 4.6f, 8.8f, 5.2f, 9.0f, 4.8f, 8.6f, 5.4f, 8.8f, 6.2f };
        for (int i = 0; i < riskMineZs.Length; i++)
        {
            obstacles.Add(SpawnVariantItem(obstaclePrefab, obsRoot, $"Mine_Risk_{i:00}", new Vector3(riskSign * riskMineXs[i], 0f, riskMineZs[i])));
        }

        // Coins: 12 rich coins in the Risk/Reward channel + 4 modest coins in the Safe channel
        Transform coinRoot = CreateGroup("Coins", variant.transform);
        for (int i = 0; i < 12; i++)
        {
            float z = Mathf.Lerp(-38f, 52f, i / 11f);
            float x = riskSign * (6.8f + Mathf.Sin(i * 0.85f) * 1.4f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_Risk_{i:00}", new Vector3(x, 0f, z)));
        }
        for (int i = 0; i < 4; i++)
        {
            float z = Mathf.Lerp(-24f, 36f, i / 3f);
            coins.Add(SpawnVariantItem(coinPrefab, coinRoot, $"Coin_Safe_{i:00}", new Vector3(safeSign * 6.8f, 0f, z)));
        }

        // Shields & Speed Boosts: predominantly rewarding the Risk/Reward channel!
        Transform shieldRoot = CreateGroup("Shields", variant.transform);
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Risk_0", new Vector3(riskSign * 6.8f, 0f, -26f)));
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Risk_1", new Vector3(riskSign * 7.0f, 0f, 20f)));
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Risk_2", new Vector3(riskSign * 6.6f, 0f, 50f)));
        shields.Add(SpawnVariantItem(shieldPrefab, shieldRoot, "Shield_Safe_0", new Vector3(safeSign * 6.8f, 0f, 2f)));

        Transform speedRoot = CreateGroup("SpeedUp", variant.transform);
        speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, "Speed_Risk_0", new Vector3(riskSign * 7.2f, 0f, -12f)));
        speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, "Speed_Risk_1", new Vector3(riskSign * 6.8f, 0f, 30f)));
        speeds.Add(SpawnVariantItem(speedPrefab, speedRoot, "Speed_Post", new Vector3(0f, 0f, 68f)));

        WireChunkContent(content, obstacles, coins, shields, speeds);
        return variant;
    }

    private static void BuildCentralForkIsland(Transform parent)
    {
        GameObject island = new GameObject("CentralForkIsland");
        island.transform.SetParent(parent, false);
        island.transform.localPosition = new Vector3(0f, 0f, 4f);

        // Stepped greyscale tapered island mass (x in [-2.3, +2.3], z in [-38, +38])
        CreatePrimitive(PrimitiveType.Cube, "IslandBase", island.transform, new Vector3(0f, 1.3f, 0f), Vector3.zero, new Vector3(4.5f, 3.0f, 66f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "IslandBowWedge", island.transform, new Vector3(0f, 1.1f, -34f), new Vector3(0f, 45f, 0f), new Vector3(3.15f, 2.6f, 3.15f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "IslandSternWedge", island.transform, new Vector3(0f, 1.1f, 34f), new Vector3(0f, 45f, 0f), new Vector3(3.15f, 2.6f, 3.15f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "IslandRidge", island.transform, new Vector3(0f, 3.4f, 2f), Vector3.zero, new Vector3(3.2f, 2.8f, 46f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "IslandPeak", island.transform, new Vector3(0f, 5.4f, -4f), new Vector3(0f, 6f, 0f), new Vector3(2.4f, 2.4f, 22f), matHullLight);

        // Tall Lighthouse / Naval Watchtower visible from far ahead!
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseTower", island.transform, new Vector3(0f, 7.2f, -20f), Vector3.zero, new Vector3(1.5f, 4.4f, 1.5f), matHullLight);
        CreatePrimitive(PrimitiveType.Cylinder, "LighthouseRing", island.transform, new Vector3(0f, 9.8f, -20f), Vector3.zero, new Vector3(1.9f, 0.35f, 1.9f), matHazardBlack);
        CreatePrimitive(PrimitiveType.Sphere, "LighthouseBeacon", island.transform, new Vector3(0f, 11.8f, -20f), Vector3.zero, new Vector3(1.45f, 1.45f, 1.45f), matAccentBright);

        // Head-on bow hazard trigger (real impact if ramming straight into island front)
        GameObject bowHazard = new GameObject("IslandBowHazard");
        bowHazard.transform.SetParent(island.transform, false);
        bowHazard.transform.localPosition = new Vector3(0f, 1.2f, -35.5f);
        BoxCollider bowCol = bowHazard.AddComponent<BoxCollider>();
        bowCol.isTrigger = true;
        bowCol.size = new Vector3(2.6f, 3.5f, 4.0f);
        bowHazard.AddComponent<Obstacle>();

        // Forgiving Left & Right Coastline Deflectors (prevents cheap CV scrape deaths)
        CreateSideDeflector(island.transform, "CoastDeflector_L", new Vector3(-2.6f, 1.2f, 2f), new Vector3(1.4f, 4f, 68f), pushDir: -1f);
        CreateSideDeflector(island.transform, "CoastDeflector_R", new Vector3(2.6f, 1.2f, 2f), new Vector3(1.4f, 4f, 68f), pushDir: +1f);
    }

    private static void CreateSideDeflector(Transform parent, string name, Vector3 localPos, Vector3 size, float pushDir)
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
        so.FindProperty("deflectImpulse").floatValue = 13f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    // Grand Finale: Wide Open Sea Bay + Enemy Warship Carrier
    // -------------------------------------------------------------------------

    private static GameObject BuildFinalOpenBay(Transform parent, out Transform finalTargetTransform)
    {
        GameObject finalRoot = new GameObject("Finall Ground");
        finalRoot.transform.SetParent(parent, false);

        CreateWaterPlane(finalRoot.transform, width: 320f, length: ChunkLength);

        // Dramatic widening bay approach buoys
        CreateChannelBuoy(finalRoot.transform, "BayEntry_L", new Vector3(-12.5f, 0f, -72f), highlighted: true);
        CreateChannelBuoy(finalRoot.transform, "BayEntry_R", new Vector3(12.5f, 0f, -72f), highlighted: true);
        CreateChannelBuoy(finalRoot.transform, "BayApproach_L", new Vector3(-16.5f, 0f, -20f), highlighted: true);
        CreateChannelBuoy(finalRoot.transform, "BayApproach_R", new Vector3(16.5f, 0f, -20f), highlighted: true);

        // Flanking distant bay headlands framing the carrier
        CreatePrimitive(PrimitiveType.Cube, "BayHeadland_L", finalRoot.transform, new Vector3(-42f, 8f, 35f), new Vector3(0f, 24f, 0f), new Vector3(24f, 18f, 70f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "BayHeadland_R", finalRoot.transform, new Vector3(42f, 8f, 35f), new Vector3(0f, -24f, 0f), new Vector3(24f, 18f, 70f), matHullDark);

        // Enemy Warship / Carrier Target
        GameObject targetShip = new GameObject("FinalNavalTarget");
        targetShip.transform.SetParent(finalRoot.transform, false);
        targetShip.transform.localPosition = new Vector3(0f, 0f, 48f);
        BoxCollider targetCol = targetShip.AddComponent<BoxCollider>();
        targetCol.isTrigger = true;
        targetCol.size = new Vector3(16f, 7f, 18f);
        targetCol.center = new Vector3(0f, 2.5f, 0f);
        targetShip.AddComponent<FinallTarget>();

        CreatePrimitive(PrimitiveType.Cube, "CarrierHull", targetShip.transform, new Vector3(0f, 1.5f, 0f), Vector3.zero, new Vector3(14f, 3.4f, 30f), matHullDark);
        CreatePrimitive(PrimitiveType.Cube, "FlightDeck", targetShip.transform, new Vector3(0f, 3.4f, 0f), Vector3.zero, new Vector3(16.5f, 0.7f, 33f), matHullMid);
        CreatePrimitive(PrimitiveType.Cube, "BridgeTower", targetShip.transform, new Vector3(4.8f, 6.8f, 3f), Vector3.zero, new Vector3(4.0f, 6.2f, 8.5f), matHullLight);
        CreatePrimitive(PrimitiveType.Cylinder, "RadarMast", targetShip.transform, new Vector3(4.8f, 11.4f, 3f), Vector3.zero, new Vector3(0.5f, 2.4f, 0.5f), matAccentBright);
        CreatePrimitive(PrimitiveType.Cube, "TargetStrikeZone", targetShip.transform, new Vector3(0f, 4.3f, -12f), Vector3.zero, new Vector3(4.2f, 1.5f, 1.5f), matAccentBright);

        // Wide Final Ground Trigger across entire sea strait
        GameObject triggerObj = new GameObject("FinalGroundTrigger");
        triggerObj.transform.SetParent(finalRoot.transform, false);
        triggerObj.transform.localPosition = new Vector3(0f, 1.2f, -48f);
        BoxCollider trigCol = triggerObj.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(36f, 8f, 8f);

        FinalGroundTrigger fgt = triggerObj.AddComponent<FinalGroundTrigger>();
        SerializedObject fgso = new SerializedObject(fgt);
        fgso.FindProperty("finalTarget").objectReferenceValue = targetShip.transform;
        fgso.ApplyModifiedPropertiesWithoutUndo();

        finalTargetTransform = targetShip.transform;
        return finalRoot;
    }

    // =========================================================================
    // 2. Update GameScene.unity (Wide Corridor, Start Buoys, Elevated Camera, Synced Chunks)
    // =========================================================================

    private static void UpdateGameSceneForWideStrait()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Update PlaneController wide corridor limits
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        if (pc != null)
        {
            SerializedObject pso = new SerializedObject(pc);
            pso.FindProperty("xLimit").floatValue = 10.5f;
            pso.FindProperty("edgeCushionWidth").floatValue = 1.25f;
            pso.ApplyModifiedPropertiesWithoutUndo();
            Log("Updated PlaneController xLimit -> 10.5m.");
        }

        // 2. Update PlaneCameraController horizontal tracking & elevated forward-looking gameplay camera
        PlaneCameraController pcc = UnityEngine.Object.FindFirstObjectByType<PlaneCameraController>();
        if (pcc != null)
        {
            SerializedObject cso = new SerializedObject(pcc);
            cso.FindProperty("horizontalFollowWeight").floatValue = 0.56f;
            cso.FindProperty("horizontalFollowSmoothness").floatValue = 6.5f;
            cso.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject camGame = FindObjectInScene(scene, "Camera Game Transform");
        if (camGame != null)
        {
            camGame.transform.position = new Vector3(0f, 2.55f, -185.6f);
            camGame.transform.rotation = Quaternion.Euler(14.5f, 0f, 0f);
            Log("Elevated Camera Game Transform for clear forward visibility of forks & curves.");
        }

        // 3. Widen Start Chunk buoys to ±11.5m so they align seamlessly with Chunk 0..2
        GameObject startChunk = FindObjectInScene(scene, "Chunk Satrt");
        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (startChunk != null)
        {
            Transform env = startChunk.transform.Find("Enviroment");
            if (env != null)
            {
                for (int i = env.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(env.GetChild(i).gameObject);

                GameObject startSea = new GameObject("Sea_Start_Env");
                startSea.transform.SetParent(env, false);
                CreateWaterPlane(startSea.transform, width: 280f, length: ChunkLength);

                for (int i = 0; i < 6; i++)
                {
                    float z = Mathf.Lerp(-85f, 85f, i / 5f);
                    CreateChannelBuoy(startSea.transform, $"StartBuoy_L_{i}", new Vector3(-11.5f, 0f, z), highlighted: false);
                    CreateChannelBuoy(startSea.transform, $"StartBuoy_R_{i}", new Vector3(11.5f, 0f, z), highlighted: false);
                }

                CreatePrimitive(PrimitiveType.Cube, "StartCliff_L", startSea.transform, new Vector3(-42f, 5f, 15f), new Vector3(0f, 15f, 0f), new Vector3(20f, 11f, 44f), matHullDark);
                CreatePrimitive(PrimitiveType.Cube, "StartCliff_R", startSea.transform, new Vector3(44f, 5.5f, -10f), new Vector3(0f, -18f, 0f), new Vector3(22f, 12f, 48f), matHullMid);

                StartChunkEnvironment sce = startChunk.GetComponent<StartChunkEnvironment>();
                if (sce != null)
                {
                    SerializedObject sso = new SerializedObject(sce);
                    sso.FindProperty("seaEnvironment").objectReferenceValue = startSea;
                    sso.FindProperty("gameManager").objectReferenceValue = gm;
                    sso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // 4. Refresh & align Chunk 0, Chunk 0 (1), Chunk 0 (2) to new Chunk.prefab
        string[] chunkNames = { "Chunk 0", "Chunk 0 (1)", "Chunk 0 (2)" };
        float[] chunkZs = { 50f, 250f, 450f };
        for (int i = 0; i < chunkNames.Length; i++)
        {
            GameObject chunkObj = FindObjectInScene(scene, chunkNames[i]);
            if (chunkObj != null)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(chunkObj))
                    PrefabUtility.RevertPrefabInstance(chunkObj, InteractionMode.AutomatedAction);
                chunkObj.transform.position = new Vector3(0f, ChunkRootY, chunkZs[i]);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Updated and saved GameScene.unity for wide curved & forked sea strait.");
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static void CreateWaterPlane(Transform parent, float width, float length)
    {
        GameObject water = CreatePrimitive(
            PrimitiveType.Plane,
            "WaterSurface",
            parent,
            Vector3.zero,
            Vector3.zero,
            new Vector3(width / 10f, 1f, length / 10f),
            matSeaSurface
        );
        water.AddComponent<SeaSurfaceScroller>();
    }

    private static void CreateChannelBuoy(Transform parent, string name, Vector3 localPos, bool highlighted)
    {
        GameObject buoy = new GameObject(name);
        buoy.transform.SetParent(parent, false);
        buoy.transform.localPosition = localPos;

        float scale = highlighted ? 1.35f : 1.0f;
        CreatePrimitive(PrimitiveType.Cylinder, "Base", buoy.transform, new Vector3(0f, 0.28f * scale, 0f), Vector3.zero, new Vector3(1.05f * scale, 0.36f * scale, 1.05f * scale), highlighted ? matHullMid : matHullDark);
        CreatePrimitive(PrimitiveType.Cylinder, "Pole", buoy.transform, new Vector3(0f, 1.25f * scale, 0f), Vector3.zero, new Vector3(0.22f * scale, 0.95f * scale, 0.22f * scale), highlighted ? matAccentBright : matHullLight);
        CreatePrimitive(PrimitiveType.Sphere, "Beacon", buoy.transform, new Vector3(0f, 2.3f * scale, 0f), Vector3.zero, new Vector3(0.45f * scale, 0.45f * scale, 0.45f * scale), matAccentBright);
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

    private static GameObject FindObjectInScene(Scene scene, string name)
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
