using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies the Dynamic Curved World URP shader to all greyscale sea/world materials,
/// generates smoothly subdivided SeaPlane & LongIsland meshes so the ocean and islands bend
/// cleanly without faceting or frustum-cull popping, and wires SeaWorldCurvatureController into GameScene.
/// </summary>
public static class CurvedSeaWorldSetup
{
    private const string ShaderName = "EndlessInSea/URP Curved Sea Lit";
    private const string MatFolder = "Assets/GreyscaleSea/Materials";
    private const string MeshFolder = "Assets/GreyscaleSea/Meshes";
    private const string ChunkPrefabPath = "Assets/Prefabs/Game/Chunk.prefab";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ReportPath = "Temp/curved_world_report.txt";

    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Apply Curved World Sea Effect")]
    public static void Apply()
    {
        report = new StringBuilder();
        Log("Starting Curved Sea World Setup (Method 1)...");

        try
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder))
                AssetDatabase.CreateFolder("Assets/GreyscaleSea", "Meshes");

            UpgradeMaterialsToCurvedShader();
            Mesh seaMesh = CreateOrLoadSubdividedSeaPlane($"{MeshFolder}/SeaPlane_Curvable.asset", 24, 48);
            Mesh longBoxMesh = CreateOrLoadSubdividedLongBox($"{MeshFolder}/CurvableBox_Long.asset", 20);

            ApplySubdividedMeshesToChunkPrefab(seaMesh, longBoxMesh);
            SetupGameSceneCurvature(seaMesh, longBoxMesh);

            // Reset global shader floats so Edit Mode stays completely straight
            SeaWorldCurvatureController.ClearGlobalShaderValues();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("SUCCESS: Dynamic Curved Sea World applied cleanly!");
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
        Debug.Log("[CurvedSeaWorld] " + msg);
    }

    // =========================================================================
    // 1. Upgrade Greyscale World Materials to URP_CurvedSeaLit
    // =========================================================================

    private static void UpgradeMaterialsToCurvedShader()
    {
        Shader curvedShader = Shader.Find(ShaderName);
        if (curvedShader == null)
            throw new Exception($"Shader '{ShaderName}' not found or failed to compile!");

        string[] matNames =
        {
            "SeaSurface_Gray.mat",
            "HullDark_Gray.mat",
            "HullMid_Gray.mat",
            "HullLight_Gray.mat",
            "AccentBright_Gray.mat",
            "HazardBlack_Gray.mat"
        };

        int updated = 0;
        foreach (string matName in matNames)
        {
            string path = $"{MatFolder}/{matName}";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            // Capture existing properties before shader switch
            Color baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor")
                            : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.gray);
            Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            Vector2 tiling = mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one;
            Vector2 offset = mat.HasProperty("_BaseMap") ? mat.GetTextureOffset("_BaseMap") : Vector2.zero;
            float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0.15f;
            float smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.5f;

            mat.shader = curvedShader;
            if (matName == "SeaSurface_Gray.mat")
                baseColor = new Color(0.50f, 0.53f, 0.57f, 1f);
            mat.SetColor("_BaseColor", baseColor);
            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                Vector2 targetTiling = matName == "SeaSurface_Gray.mat" ? new Vector2(84f, 22f) : tiling;
                mat.SetTextureScale("_BaseMap", targetTiling);
                mat.SetTextureOffset("_BaseMap", offset);
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_CurvatureScale", 1.0f);

            EditorUtility.SetDirty(mat);
            updated++;
        }

        Log($"Upgraded {updated} greyscale materials to '{ShaderName}'.");
    }

    // =========================================================================
    // 2. Procedural Subdivided Sea Plane (10x10 drop-in replacement for Unity Plane)
    // =========================================================================

    /// <summary>
    /// Upgrades SeaPlane_Curvable.asset IN-PLACE (preserving its exact asset GUID so GameScene & Chunk.prefab
    /// immediately inherit it) to a smooth 64x48 center-concentrated mesh, eliminating coarse wave triangles.
    /// </summary>
    public static void EnsureHighResSeaPlaneMeshInPlace()
    {
        string path = $"{MeshFolder}/SeaPlane_Curvable.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        const int segX = 64;
        const int segZ = 48;
        int expectedVerts = (segX + 1) * (segZ + 1);
        if (existing != null && existing.vertexCount == expectedVerts)
            return;

        BuildSubdividedSeaPlaneData(segX, segZ, out Vector3[] verts, out Vector3[] normals, out Vector2[] uvs, out int[] tris);

        if (existing != null)
        {
            existing.Clear();
            existing.vertices = verts;
            existing.normals = normals;
            existing.uv = uvs;
            existing.triangles = tris;
            existing.bounds = new Bounds(Vector3.zero, new Vector3(40f, 10f, 20f));
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CurvedSeaWorld] Upgraded SeaPlane_Curvable.asset in-place to {segX}x{segZ} ({expectedVerts} verts) preserving GUID.");
        }
        else
        {
            CreateOrLoadSubdividedSeaPlane(path, segX, segZ);
        }
    }

    private static void BuildSubdividedSeaPlaneData(int segX, int segZ, out Vector3[] verts, out Vector3[] normals, out Vector2[] uvs, out int[] tris)
    {
        int vertsX = segX + 1;
        int vertsZ = segZ + 1;
        verts = new Vector3[vertsX * vertsZ];
        normals = new Vector3[vertsX * vertsZ];
        uvs = new Vector2[vertsX * vertsZ];
        tris = new int[segX * segZ * 6];

        // Match Unity built-in Plane footprint (-5..+5 on X and Z), concentrating X density
        // near the playable sea-lane center so waves around the boat stay silky-smooth.
        int vIdx = 0;
        for (int z = 0; z < vertsZ; z++)
        {
            float tz = z / (float)segZ;
            float pz = Mathf.Lerp(-5f, 5f, tz);
            for (int x = 0; x < vertsX; x++)
            {
                float tx = x / (float)segX;
                float sx = tx * 2f - 1f; // -1..+1
                float shapedX = Mathf.Sign(sx) * (0.20f * Mathf.Abs(sx) + 0.80f * sx * sx);
                float px = shapedX * 5f;
                verts[vIdx] = new Vector3(px, 0f, pz);
                normals[vIdx] = Vector3.up;
                uvs[vIdx] = new Vector2((shapedX + 1f) * 0.5f, tz);
                vIdx++;
            }
        }

        int tIdx = 0;
        for (int z = 0; z < segZ; z++)
        {
            for (int x = 0; x < segX; x++)
            {
                int bl = z * vertsX + x;
                int br = bl + 1;
                int tl = bl + vertsX;
                int tr = tl + 1;

                tris[tIdx++] = bl;
                tris[tIdx++] = tl;
                tris[tIdx++] = tr;

                tris[tIdx++] = bl;
                tris[tIdx++] = tr;
                tris[tIdx++] = br;
            }
        }
    }

    private static Mesh CreateOrLoadSubdividedSeaPlane(string path, int segX, int segZ)
    {
        Mesh mesh = new Mesh { name = "SeaPlane_Curvable" };
        BuildSubdividedSeaPlaneData(segX, segZ, out Vector3[] verts, out Vector3[] normals, out Vector2[] uvs, out int[] tris);

        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        // Generous bounds so wide curved ocean never frustum-culls!
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(40f, 10f, 20f));

        return SaveMeshAsset(mesh, path);
    }

    // Subdivided 1x1x1 Unit Box along Z so long islands & coastal capes bend seamlessly with the world curve
    private static Mesh CreateOrLoadSubdividedLongBox(string path, int segZ)
    {
        Mesh mesh = new Mesh { name = "CurvableBox_Long" };
        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();

        // Helper to emit a subdivided quad strip along Z
        void AddStripAlongZ(Vector3 startA, Vector3 startB, Vector3 endA, Vector3 endB, Vector3 normal)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i <= segZ; i++)
            {
                float t = i / (float)segZ;
                verts.Add(Vector3.Lerp(startA, endA, t));
                verts.Add(Vector3.Lerp(startB, endB, t));
                norms.Add(normal);
                norms.Add(normal);
                uvs.Add(new Vector2(0f, t));
                uvs.Add(new Vector2(1f, t));
            }
            for (int i = 0; i < segZ; i++)
            {
                int i0 = baseIdx + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                tris.Add(i0); tris.Add(i2); tris.Add(i3);
                tris.Add(i0); tris.Add(i3); tris.Add(i1);
            }
        }

        void AddCap(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal)
        {
            int b = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
            for (int i = 0; i < 4; i++) norms.Add(normal);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }

        // Top (+Y)
        AddStripAlongZ(new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f),
                       new Vector3(-0.5f, 0.5f, 0.5f),  new Vector3(0.5f, 0.5f, 0.5f), Vector3.up);
        // Bottom (-Y)
        AddStripAlongZ(new Vector3(0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f),
                       new Vector3(0.5f, -0.5f, 0.5f),  new Vector3(-0.5f, -0.5f, 0.5f), Vector3.down);
        // Left (-X)
        AddStripAlongZ(new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                       new Vector3(-0.5f, -0.5f, 0.5f),  new Vector3(-0.5f, 0.5f, 0.5f), Vector3.left);
        // Right (+X)
        AddStripAlongZ(new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                       new Vector3(0.5f, 0.5f, 0.5f),  new Vector3(0.5f, -0.5f, 0.5f), Vector3.right);
        // Front (-Z)
        AddCap(new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
               new Vector3(0.5f, 0.5f, -0.5f),   new Vector3(0.5f, -0.5f, -0.5f), Vector3.back);
        // Back (+Z)
        AddCap(new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f),
               new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f), Vector3.forward);

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(4f, 2f, 2f));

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
    // 3. Apply Subdivided Meshes to Chunk.prefab & GameScene.unity
    // =========================================================================

    private static void ApplySubdividedMeshesToChunkPrefab(Mesh seaMesh, Mesh longBoxMesh)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(ChunkPrefabPath);
        int swappedWater = 0;
        int swappedIslands = 0;

        try
        {
            MeshFilter[] filters = prefabRoot.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter mf in filters)
            {
                string n = mf.gameObject.name;
                if (n.Contains("WaterSurface"))
                {
                    mf.sharedMesh = seaMesh;
                    Vector3 s = mf.transform.localScale;
                    s.x = 110f; // 1100m wide sea so even curved horizon fills 100% of screen width
                    mf.transform.localScale = s;
                    swappedWater++;
                }
                else if (n.Contains("CapeBase") || n.Contains("CapeRidge") || n.Contains("IslandBase") ||
                         n.Contains("IslandRidge") || n.Contains("OuterCliff") || n.Contains("BayRock") ||
                         n.Contains("BayHeadland"))
                {
                    mf.sharedMesh = longBoxMesh;
                    swappedIslands++;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, ChunkPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        Log($"Updated Chunk.prefab -> {swappedWater} subdivided water planes, {swappedIslands} curvable coastal/island meshes.");
    }

    private static void SetupGameSceneCurvature(Mesh seaMesh, Mesh longBoxMesh)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Update Start Chunk water & cliffs with subdivided curvable meshes
        GameObject startChunk = FindInScene(scene, "Chunk Satrt");
        if (startChunk != null)
        {
            foreach (MeshFilter mf in startChunk.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.gameObject.name;
                if (n.Contains("WaterSurface"))
                {
                    mf.sharedMesh = seaMesh;
                    Vector3 s = mf.transform.localScale;
                    s.x = 110f;
                    mf.transform.localScale = s;
                }
                else if (n.Contains("StartCliff")) mf.sharedMesh = longBoxMesh;
            }
        }

        // Add or update SeaWorldCurvatureController under Manager
        GameObject managerObj = FindInScene(scene, "Manager");
        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        WorldMovementManager wm = UnityEngine.Object.FindFirstObjectByType<WorldMovementManager>();
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();

        SeaWorldCurvatureController curveCtrl = UnityEngine.Object.FindFirstObjectByType<SeaWorldCurvatureController>();
        if (curveCtrl == null)
        {
            GameObject obj = new GameObject("Sea World Curvature");
            if (managerObj != null) obj.transform.SetParent(managerObj.transform, false);
            curveCtrl = obj.AddComponent<SeaWorldCurvatureController>();
        }

        SerializedObject cso = new SerializedObject(curveCtrl);
        cso.FindProperty("player").objectReferenceValue = pc != null ? pc.transform : null;
        cso.FindProperty("gameManager").objectReferenceValue = gm;
        cso.FindProperty("worldMovement").objectReferenceValue = wm;
        cso.FindProperty("curveAmplitude").floatValue = 13.5f;
        cso.FindProperty("curveStartS").floatValue = 45f;
        cso.FindProperty("curveLength").floatValue = 720f;
        cso.FindProperty("halfCycles").floatValue = 2.0f;
        cso.FindProperty("randomizeDirection").boolValue = true;
        cso.ApplyModifiedPropertiesWithoutUndo();

        PlaneCameraController pcc = UnityEngine.Object.FindFirstObjectByType<PlaneCameraController>();
        if (pcc != null)
        {
            SerializedObject camSo = new SerializedObject(pcc);
            camSo.FindProperty("worldCurveYawAmount").floatValue = 1.0f;
            camSo.FindProperty("worldCurveRollAmount").floatValue = 0.5f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Sync Chunk 0, Chunk 0 (1), Chunk 0 (2) prefab instances in GameScene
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

        // Smooth far horizon fog so the ocean blends cleanly into the distant sky
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.55f, 0.60f, 0.66f, 1f);
        RenderSettings.fogStartDistance = 160f;
        RenderSettings.fogEndDistance = 450f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Wired SeaWorldCurvatureController into GameScene.unity and updated Start Chunk meshes.");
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
