using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Imports and configures the 4 optimized WebGL-ready Iranian naval vessel models
/// (Taregh, Heydar110, Azarakhsh, Almohandes) under Assets/Player/Vessels/,
/// builds URP/Lit PBR materials & prefabs, replaces the legacy greybox player meshes in GameScene.unity,
/// wires all 4 visual roots onto PlaneController, and rebuilds the 4-vessel Start Menu UI.
/// </summary>
public static class PlayerVesselsInstaller
{
    private const string VesselsRoot = "Assets/Player/Vessels";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ReportPath = "Temp/player_vessels_install_report.txt";

    private struct VesselAssetSpec
    {
        public string FolderName;
        public string SceneObjName;
        public string PlaneControllerField;
        public float SmoothnessScale;
        public bool DefaultActiveInScene;
    }

    private static readonly VesselAssetSpec[] Specs =
    {
        new VesselAssetSpec
        {
            FolderName = "Taregh",
            SceneObjName = "Vessel_Taregh",
            PlaneControllerField = "speedboatVisualRoot",
            SmoothnessScale = 0.88f,
            DefaultActiveInScene = true
        },
        new VesselAssetSpec
        {
            FolderName = "Heydar110",
            SceneObjName = "Vessel_Heydar110",
            PlaneControllerField = "heydar110VisualRoot",
            SmoothnessScale = 0.88f,
            DefaultActiveInScene = false
        },
        new VesselAssetSpec
        {
            FolderName = "Azarakhsh",
            SceneObjName = "Vessel_Azarakhsh",
            PlaneControllerField = "azarakhshVisualRoot",
            SmoothnessScale = 0.86f,
            DefaultActiveInScene = false
        },
        new VesselAssetSpec
        {
            FolderName = "Almohandes",
            SceneObjName = "Vessel_Almohandes",
            PlaneControllerField = "usvVisualRoot",
            SmoothnessScale = 0.88f,
            DefaultActiveInScene = false
        }
    };

    [MenuItem("Tools/Endless In Sea/Install Optimized Player Vessels")]
    public static void InstallAll()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== PlayerVesselsInstaller Report ===");

        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new Exception("Universal Render Pipeline/Lit shader not found!");

            var prefabs = new GameObject[Specs.Length];

            for (int i = 0; i < Specs.Length; i++)
            {
                VesselAssetSpec spec = Specs[i];
                string folder = $"{VesselsRoot}/{spec.FolderName}";
                string fbxPath = $"{folder}/{spec.FolderName}.fbx";
                string albedoPath = $"{folder}/{spec.FolderName}_Albedo.png";
                string normalPath = $"{folder}/{spec.FolderName}_Normal.png";
                string msPath = $"{folder}/{spec.FolderName}_MetallicSmoothness.png";
                string matPath = $"{folder}/{spec.FolderName}_Mat.mat";
                string prefabPath = $"{folder}/{spec.FolderName}_Vessel.prefab";

                ConfigureModelImporter(fbxPath, readable: true);
                ConfigureTextureImporter(albedoPath, isNormal: false, isSrgb: true, webglMaxSize: 2048);
                ConfigureTextureImporter(normalPath, isNormal: true, isSrgb: false, webglMaxSize: 2048);
                ConfigureTextureImporter(msPath, isNormal: false, isSrgb: false, webglMaxSize: 1024);

                Texture2D albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                Texture2D msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);

                Material mat = CreateOrUpdateUrpMaterial(matPath, urpLit, albedoTex, normalTex, msTex, spec.SmoothnessScale);
                GameObject prefab = BuildVesselPrefab(fbxPath, prefabPath, spec.SceneObjName, mat, sb);
                ConfigureModelImporter(fbxPath, readable: false);
                prefabs[i] = prefab;
            }

            WireIntoGameScene(prefabs, sb);
            NavalCombatUIBuilder.BuildAll();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine("SUCCESS: All 4 optimized player vessels installed and wired cleanly!");
            Debug.Log("[PlayerVesselsInstaller] SUCCESS!");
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

    private static void ConfigureModelImporter(string fbxPath, bool readable)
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
        importer.weldVertices = false; // Already cleanly welded & baked in Blender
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
        importer.wrapMode = TextureWrapMode.Clamp;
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
        string matPath, Shader shader, Texture2D albedo, Texture2D normal, Texture2D metallicSmoothness, float smoothnessScale)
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

        if (metallicSmoothness != null)
        {
            mat.SetTexture("_MetallicGlossMap", metallicSmoothness);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", smoothnessScale);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.enableInstancing = true;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildVesselPrefab(string fbxPath, string prefabPath, string objName, Material mat, StringBuilder sb)
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxAsset == null)
            throw new Exception($"FBX GameObject not found at {fbxPath}");

        GameObject root = new GameObject(objName);
        GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        modelInst.name = "MeshModel";
        modelInst.transform.SetParent(root.transform, false);
        modelInst.transform.localPosition = Vector3.zero;
        modelInst.transform.localRotation = Quaternion.identity;
        modelInst.transform.localScale = Vector3.one;

        int totalVerts = 0;
        int totalTris = 0;
        Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshRenderer mr in modelInst.GetComponentsInChildren<MeshRenderer>(true))
        {
            mr.sharedMaterial = mat;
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

        string orientInfo = "";
        foreach (MeshFilter mf in modelInst.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh != null)
            {
                Mesh m = mf.sharedMesh;
                totalVerts += m.vertexCount;
                totalTris += m.triangles.Length / 3;
                if (m.isReadable)
                {
                    Vector3[] verts = m.vertices;
                    Transform t = mf.transform;
                    float minZ = float.MaxValue, maxZ = float.MinValue;
                    for (int k = 0; k < verts.Length; k++)
                    {
                        float wz = t.TransformPoint(verts[k]).z;
                        if (wz < minZ) minZ = wz;
                        if (wz > maxZ) maxZ = wz;
                    }
                    float zSpan = Mathf.Max(0.01f, maxZ - minZ);
                    float negMinX = float.MaxValue, negMaxX = float.MinValue, negMaxY = float.MinValue;
                    float posMinX = float.MaxValue, posMaxX = float.MinValue, posMaxY = float.MinValue;
                    for (int k = 0; k < verts.Length; k++)
                    {
                        Vector3 wp = t.TransformPoint(verts[k]);
                        if (wp.z < minZ + 0.2f * zSpan)
                        {
                            negMinX = Mathf.Min(negMinX, wp.x); negMaxX = Mathf.Max(negMaxX, wp.x); negMaxY = Mathf.Max(negMaxY, wp.y);
                        }
                        if (wp.z > maxZ - 0.2f * zSpan)
                        {
                            posMinX = Mathf.Min(posMinX, wp.x); posMaxX = Mathf.Max(posMaxX, wp.x); posMaxY = Mathf.Max(posMaxY, wp.y);
                        }
                    }
                    orientInfo = $" | +Z_end(w={posMaxX - posMinX:F2}, maxY={posMaxY:F2}) vs -Z_end(w={negMaxX - negMinX:F2}, maxY={negMaxY:F2})";
                }
            }
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        sb.AppendLine($"Prefab {objName}: UnityGPUVerts={totalVerts}, Tris={totalTris}, BoundsCenter={combinedBounds.center}, BoundsSize={combinedBounds.size}{orientInfo}");
        return saved;
    }

    private static void WireIntoGameScene(GameObject[] prefabs, StringBuilder sb)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        if (pc == null)
            throw new Exception("PlaneController not found in GameScene.unity!");

        Transform player = pc.transform;

        // Remove legacy greybox cube vessels and any previous Vessel_* instances
        string[] oldNames =
        {
            "USV_Shahpad_Greyscale",
            "Speedboat_Greyscale",
            "Vessel_Taregh",
            "Vessel_Heydar110",
            "Vessel_Azarakhsh",
            "Vessel_Almohandes"
        };
        foreach (string n in oldNames)
        {
            Transform child = player.Find(n);
            if (child != null)
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        // Fit trigger BoxCollider cleanly to the real naval vessel hulls
        BoxCollider col = player.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.42f, 0f);
            col.size = new Vector3(1.42f, 1.15f, 4.10f);
        }

        SerializedObject pso = new SerializedObject(pc);

        for (int i = 0; i < Specs.Length; i++)
        {
            VesselAssetSpec spec = Specs[i];
            VesselType vType = spec.FolderName == "Almohandes" ? VesselType.Almohandes
                : spec.FolderName == "Heydar110" ? VesselType.Heydar110
                : spec.FolderName == "Azarakhsh" ? VesselType.Azarakhsh
                : VesselType.Taregh;
            SeaVesselProfile vProfile = SeaVesselProfile.CreateProfile(vType);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], player);
            inst.name = spec.SceneObjName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = vProfile.visualScale.sqrMagnitude > 0.01f ? vProfile.visualScale : Vector3.one;
            inst.SetActive(spec.DefaultActiveInScene);

            SerializedProperty prop = pso.FindProperty(spec.PlaneControllerField);
            if (prop == null)
                throw new Exception($"Property '{spec.PlaneControllerField}' not found on PlaneController!");
            prop.objectReferenceValue = inst;
        }

        // Clear legacy greybox rudder/outboard pivots (real models are unified optimized meshes)
        SerializedProperty rProp = pso.FindProperty("usvRudderPivot");
        if (rProp != null) rProp.objectReferenceValue = null;
        SerializedProperty oProp = pso.FindProperty("speedboatOutboardPivot");
        if (oProp != null) oProp.objectReferenceValue = null;

        pso.ApplyModifiedPropertiesWithoutUndo();

        // Ensure VesselSelectionManager defaults to Taregh (1)
        VesselSelectionManager vsm = UnityEngine.Object.FindFirstObjectByType<VesselSelectionManager>();
        if (vsm != null)
        {
            SerializedObject vso = new SerializedObject(vsm);
            SerializedProperty defProp = vso.FindProperty("defaultVessel");
            if (defProp != null) defProp.intValue = (int)VesselType.Taregh;
            vso.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        sb.AppendLine("Wired all 4 vessel prefabs into GameScene.unity under Player and saved scene.");
    }
}
