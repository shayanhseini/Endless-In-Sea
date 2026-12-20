using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns any hit maritime object (Sea Mine, Island Hazard, Enemy Warship, or Wrecked Player Vessel)
/// into a charred, smoking, burning wreckage using Unity Particle Pack flames & smoke instead of
/// hiding/deactivating the object. Cleanly restores original pristine state when pooled chunks recycle.
/// </summary>
public class SeaBurnableWreck : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

    private static readonly Color CharredAlbedo = new Color(0.11f, 0.095f, 0.088f, 1f);
    private static readonly Color SmolderEmission = new Color(0.32f, 0.07f, 0.012f, 1f);

    private readonly List<GameObject> activeFireEffects = new List<GameObject>();
    private Renderer[] cachedRenderers;
    private MaterialPropertyBlock charBlock;
    private Vector3 pristineLocalPos;
    private Quaternion pristineLocalRot;
    private bool pristineCaptured;
    private bool isBurnt;

    public bool IsBurnt => isBurnt;

    public static SeaBurnableWreck GetOrAdd(GameObject go)
    {
        if (go == null) return null;
        SeaBurnableWreck comp = go.GetComponent<SeaBurnableWreck>();
        if (comp == null) comp = go.AddComponent<SeaBurnableWreck>();
        return comp;
    }

    private void Awake()
    {
        CapturePristineTransform();
    }

    private void OnEnable()
    {
        CapturePristineTransform();
    }

    private void CapturePristineTransform()
    {
        if (pristineCaptured) return;
        pristineLocalPos = transform.localPosition;
        pristineLocalRot = transform.localRotation;
        pristineCaptured = true;
    }

    /// <summary>
    /// Chars all mesh renderers to dark soot/ash, optionally tilts & sinks the damaged wreck,
    /// triggers a Unity Particle Pack explosion burst, and anchors persistent flames + dark smoke.
    /// </summary>
    public void IgniteAndChar(
        bool bigExplosion,
        bool largeFlames,
        float fireScale = 1.0f,
        bool applyDamageTilt = true,
        Vector3[] extraFireOffsets = null)
    {
        CapturePristineTransform();
        if (isBurnt) return;
        isBurnt = true;

        // 1. Char/scorch all mesh renderers cleanly via MaterialPropertyBlock (zero material leaks!)
        ApplyCharredMaterialOverlay();

        // 2. Physical damage tilt & slight hull settle into the waves
        if (applyDamageTilt)
        {
            float rollDir = Random.value > 0.5f ? 1f : -1f;
            float rollAngle = bigExplosion ? Random.Range(9f, 14f) : Random.Range(18f, 34f);
            float pitchAngle = bigExplosion ? Random.Range(-5f, -2.5f) : Random.Range(-18f, 18f);
            transform.localRotation = pristineLocalRot * Quaternion.Euler(pitchAngle, Random.Range(-15f, 15f), rollDir * rollAngle);
            transform.localPosition = pristineLocalPos + Vector3.down * (bigExplosion ? 0.55f : 0.16f);
        }

        // 3. Compute crisp visual center height so flames erupt right off the hull/mine top
        Vector3 fireLocalPos = ComputeFireAnchorLocalPos();

        // 4. Unity Particle Pack immediate blast burst + persistent burning flames & dark smoke
        Vector3 blastWorldPos = transform.TransformPoint(fireLocalPos);
        SeaVfxCatalog.SpawnExplosion(blastWorldPos, bigExplosion, fireScale * (bigExplosion ? 1.15f : 0.95f), transform);

        GameObject flames = SeaVfxCatalog.AttachPersistentFlames(transform, fireLocalPos, largeFlames, fireScale);
        if (flames != null) activeFireEffects.Add(flames);

        GameObject smoke = SeaVfxCatalog.AttachPersistentSmoke(transform, fireLocalPos + Vector3.up * (0.25f * fireScale), fireScale * 0.95f);
        if (smoke != null) activeFireEffects.Add(smoke);

        // Optional extra fires along large vessels (e.g., Enemy Warship bow, bridge & stern!)
        if (extraFireOffsets != null)
        {
            for (int i = 0; i < extraFireOffsets.Length; i++)
            {
                GameObject extraFlame = SeaVfxCatalog.AttachPersistentFlames(transform, extraFireOffsets[i], largeFlames, fireScale * 0.85f);
                if (extraFlame != null) activeFireEffects.Add(extraFlame);

                if (i % 2 == 0)
                {
                    GameObject extraSmoke = SeaVfxCatalog.AttachPersistentSmoke(transform, extraFireOffsets[i] + Vector3.up * 0.35f, fireScale * 0.85f);
                    if (extraSmoke != null) activeFireEffects.Add(extraSmoke);
                }
            }
        }
    }

    /// <summary>
    /// Cleanly extinguishes fire/smoke, clears charred MaterialPropertyBlocks, and restores original transform
    /// so pooled sea chunks reuse objects in 100% pristine condition.
    /// </summary>
    public void RestorePristine()
    {
        for (int i = 0; i < activeFireEffects.Count; i++)
        {
            if (activeFireEffects[i] != null)
                Destroy(activeFireEffects[i]);
        }
        activeFireEffects.Clear();

        if (cachedRenderers != null)
        {
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null)
                    cachedRenderers[i].SetPropertyBlock(null);
            }
        }

        if (pristineCaptured && isBurnt)
        {
            transform.localPosition = pristineLocalPos;
            transform.localRotation = pristineLocalRot;
        }

        isBurnt = false;
    }

    private void ApplyCharredMaterialOverlay()
    {
        cachedRenderers = GetComponentsInChildren<MeshRenderer>(true);
        if (cachedRenderers == null || cachedRenderers.Length == 0)
            return;

        if (charBlock == null) charBlock = new MaterialPropertyBlock();

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer r = cachedRenderers[i];
            if (r == null) continue;
            // Skip Energy Shield bubble or transparent VFX overlays
            string rName = r.gameObject.name;
            if (rName.Contains("Shield") || rName.Contains("Halo"))
                continue;

            r.GetPropertyBlock(charBlock);
            charBlock.SetColor(BaseColorId, CharredAlbedo);
            charBlock.SetColor(ColorId, CharredAlbedo);
            charBlock.SetColor(EmissionColorId, SmolderEmission);
            charBlock.SetFloat(SmoothnessId, 0.08f);
            charBlock.SetFloat(MetallicId, 0.06f);
            r.SetPropertyBlock(charBlock);
        }
    }

    private Vector3 ComputeFireAnchorLocalPos()
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(false);
        if (renderers == null || renderers.Length == 0)
            return new Vector3(0f, 0.45f, 0f);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            if (renderers[i].gameObject.name.Contains("Shield")) continue;
            b.Encapsulate(renderers[i].bounds);
        }

        Vector3 topCenterWorld = new Vector3(b.center.x, Mathf.Lerp(b.center.y, b.max.y, 0.55f), b.center.z);
        return transform.InverseTransformPoint(topCenterWorld);
    }
}
