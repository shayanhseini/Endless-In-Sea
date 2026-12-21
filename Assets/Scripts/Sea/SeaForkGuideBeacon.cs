using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Places a sleek animated pair of glowing cyan tactical water-surface chevrons
/// at the entrance of the Safe Branch on Island Fork chunks so players can
/// immediately read the clear channel from 120m+ ahead.
/// </summary>
public class SeaForkGuideBeacon : MonoBehaviour
{
    private Transform guideRoot;
    private Renderer[] chevronRenderers;
    private Material[] chevronMaterials;
    private Mesh chevronMesh;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public void ShowSafeChannel(float safeSideX, float entryZ)
    {
        EnsureVisuals();
        if (guideRoot == null) return;

        guideRoot.gameObject.SetActive(true);
        guideRoot.localPosition = new Vector3(safeSideX, 0.62f, entryZ);
    }

    public void Hide()
    {
        if (guideRoot != null)
            guideRoot.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (guideRoot == null || !guideRoot.gameObject.activeInHierarchy || chevronMaterials == null)
            return;

        // Sequential forward-sweeping glowing cyan pulse across the 3 chevrons
        for (int i = 0; i < chevronMaterials.Length; i++)
        {
            Material m = chevronMaterials[i];
            if (m == null) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f - i * 1.15f);
            float alpha = Mathf.Lerp(0.28f, 0.88f, wave * wave);
            Color c = Color.Lerp(
                new Color(0.16f, 0.88f, 1.0f, alpha),
                new Color(0.75f, 1.0f, 1.0f, alpha),
                wave * 0.45f
            );
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }
    }

    private void OnDestroy()
    {
        if (chevronMesh != null) Destroy(chevronMesh);
        if (chevronMaterials != null)
        {
            for (int i = 0; i < chevronMaterials.Length; i++)
            {
                if (chevronMaterials[i] != null)
                    Destroy(chevronMaterials[i]);
            }
        }
    }

    private void EnsureVisuals()
    {
        if (guideRoot != null)
            return;

        GameObject rootObj = new GameObject("SafeBranchGuideChevrons");
        rootObj.transform.SetParent(transform, false);
        guideRoot = rootObj.transform;

        chevronMesh = BuildChevronMesh();
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");

        const int count = 3;
        chevronRenderers = new Renderer[count];
        chevronMaterials = new Material[count];

        for (int i = 0; i < count; i++)
        {
            GameObject cObj = new GameObject("Chevron_" + i);
            cObj.transform.SetParent(guideRoot, false);
            // Spaced cleanly along the approach into the safe branch, tilted gently so camera sees crisp arrows
            cObj.transform.localPosition = new Vector3(0f, 0f, i * 7.5f);
            cObj.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            cObj.transform.localScale = new Vector3(2.8f, 1f, 2.2f);

            MeshFilter mf = cObj.AddComponent<MeshFilter>();
            mf.sharedMesh = chevronMesh;

            MeshRenderer mr = cObj.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Material mat = new Material(unlit);
            ConfigureTransparentUnlit(mat, new Color(0.22f, 0.94f, 1.0f, 0.72f));
            mr.material = mat;

            chevronRenderers[i] = mr;
            chevronMaterials[i] = mat;
        }
    }

    private static Mesh BuildChevronMesh()
    {
        // Forward-pointing (+Z) glowing V-chevron flat on XZ plane
        Mesh mesh = new Mesh { name = "ForkSafeChevron_Runtime" };
        Vector3[] verts = new Vector3[]
        {
            new Vector3(-1.0f, 0f, -0.55f), // 0: left outer tail
            new Vector3(-0.62f, 0f, -0.55f),// 1: left inner tail
            new Vector3(0.0f, 0f, 0.55f),   // 2: front outer tip
            new Vector3(0.0f, 0f, 0.16f),   // 3: front inner notch
            new Vector3(1.0f, 0f, -0.55f),  // 4: right outer tail
            new Vector3(0.62f, 0f, -0.55f), // 5: right inner tail
        };
        Vector3[] normals = new Vector3[]
        {
            Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up
        };
        int[] tris = new int[]
        {
            // Left wing
            0, 2, 1,
            1, 2, 3,
            // Right wing
            3, 2, 5,
            5, 2, 4
        };

        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void ConfigureTransparentUnlit(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)CullMode.Off);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + 18;
        if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
        if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
    }
}
