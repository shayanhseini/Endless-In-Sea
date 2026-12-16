using UnityEngine;

/// <summary>
/// Scrolls a greyscale sea-surface material smoothly in sync with WorldMovementManager
/// so forward speed and wave motion read clearly even in greybox mode.
/// </summary>
public class SeaSurfaceScroller : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private float scrollFactor = 0.04f;
    [SerializeField] private float idleDriftSpeed = 1.8f;
    [SerializeField] private float subtleSwayAmplitude = 0.015f;
    [SerializeField] private float subtleSwaySpeed = 0.7f;

    private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
    private static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");

    private MaterialPropertyBlock mpb;
    private WorldMovementManager worldMovement;
    private Vector4 baseTilingOffset = new Vector4(18f, 20f, 0f, 0f);
    private float offsetY;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        mpb = new MaterialPropertyBlock();
        worldMovement = FindFirstObjectByType<WorldMovementManager>();

        if (targetRenderer != null && targetRenderer.sharedMaterial != null)
        {
            Material mat = targetRenderer.sharedMaterial;
            if (mat.HasProperty("_BaseMap"))
            {
                Vector2 scale = mat.GetTextureScale("_BaseMap");
                Vector2 offset = mat.GetTextureOffset("_BaseMap");
                baseTilingOffset = new Vector4(scale.x, scale.y, offset.x, offset.y);
            }
            else if (mat.HasProperty("_MainTex"))
            {
                Vector2 scale = mat.GetTextureScale("_MainTex");
                Vector2 offset = mat.GetTextureOffset("_MainTex");
                baseTilingOffset = new Vector4(scale.x, scale.y, offset.x, offset.y);
            }
        }
    }

    private void Update()
    {
        if (targetRenderer == null)
            return;

        if (worldMovement == null)
            worldMovement = FindFirstObjectByType<WorldMovementManager>();

        float speed = idleDriftSpeed;
        if (worldMovement != null && worldMovement.IsMovementEnabled)
        {
            speed = Mathf.Max(idleDriftSpeed, worldMovement.WorldSpeed);
        }

        offsetY = (offsetY + speed * scrollFactor * Time.deltaTime) % 1000f;
        float offsetX = Mathf.Sin(Time.time * subtleSwaySpeed) * subtleSwayAmplitude;

        Vector4 st = new Vector4(
            baseTilingOffset.x,
            baseTilingOffset.y,
            baseTilingOffset.z + offsetX,
            baseTilingOffset.w + offsetY
        );

        targetRenderer.GetPropertyBlock(mpb);
        mpb.SetVector(BaseMapStId, st);
        mpb.SetVector(MainTexStId, st);
        targetRenderer.SetPropertyBlock(mpb);
    }
}
