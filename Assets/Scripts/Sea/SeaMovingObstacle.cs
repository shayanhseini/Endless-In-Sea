using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Turns a standard sea mine inside a strait chunk into a lateral patrolling mine
/// on Normal/Hard difficulties, complete with a pulsing amber navigation beacon so
/// players can read its lateral movement cleanly from afar.
/// Resets cleanly to its pristine local position whenever recycled.
/// </summary>
public class SeaMovingObstacle : MonoBehaviour
{
    private bool hasPristinePos;
    private Vector3 pristineLocalPos;
    private Quaternion pristineLocalRot;

    private bool isPatrolling;
    private float patrolCenterX;
    private float patrolAmplitude;
    private float patrolSpeed;
    private float patrolPhase;

    private GameObject beaconOrb;
    private Material beaconMat;
    private Renderer[] cachedRenderers;
    private MaterialPropertyBlock mpb;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        CapturePristineTransform();
    }

    private void CapturePristineTransform()
    {
        if (hasPristinePos) return;
        pristineLocalPos = transform.localPosition;
        pristineLocalRot = transform.localRotation;
        hasPristinePos = true;
    }

    public void ConfigurePatrol(bool enablePatrol, float amplitude = 3.4f, float speed = 1.9f, float phase = 0f)
    {
        CapturePristineTransform();

        transform.localPosition = pristineLocalPos;
        transform.localRotation = pristineLocalRot;

        isPatrolling = enablePatrol;
        if (!enablePatrol)
        {
            if (beaconOrb != null)
                beaconOrb.SetActive(false);
            ClearHighlight();
            return;
        }

        // Clamp patrol sweep cleanly inside the navigable corridor [-8.4, 8.4]
        const float minX = -8.4f;
        const float maxX = 8.4f;
        float clampedCenter = Mathf.Clamp(pristineLocalPos.x, minX + 2.2f, maxX - 2.2f);
        float maxSafeAmp = Mathf.Min(clampedCenter - minX, maxX - clampedCenter);

        patrolCenterX = clampedCenter;
        patrolAmplitude = Mathf.Clamp(amplitude, 1.8f, Mathf.Max(1.8f, maxSafeAmp));
        patrolSpeed = Mathf.Clamp(speed, 1.2f, 2.8f);
        patrolPhase = phase;

        EnsureBeaconVisual();
        if (beaconOrb != null)
            beaconOrb.SetActive(true);
    }

    public void ResetToStatic()
    {
        ConfigurePatrol(false);
    }

    private void Update()
    {
        if (!isPatrolling)
            return;

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;

        float angle = Time.time * patrolSpeed + patrolPhase;
        float offsetX = Mathf.Sin(angle) * patrolAmplitude;
        float velX = Mathf.Cos(angle) * patrolAmplitude * patrolSpeed;

        Vector3 lp = pristineLocalPos;
        lp.x = patrolCenterX + offsetX;
        transform.localPosition = lp;

        // Subtle hydrodynamic roll into lateral drift direction
        float rollZ = Mathf.Clamp(-velX * 1.8f, -12f, 12f);
        transform.localRotation = pristineLocalRot * Quaternion.Euler(0f, 0f, rollZ);

        // Pulsing amber-red warning beacon
        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 7.5f + patrolPhase);
        if (beaconMat != null)
        {
            Color c = Color.Lerp(new Color(1.0f, 0.36f, 0.08f, 0.92f), new Color(1.0f, 0.84f, 0.24f, 1.0f), pulse);
            if (beaconMat.HasProperty(BaseColorId)) beaconMat.SetColor(BaseColorId, c);
            if (beaconMat.HasProperty(ColorId)) beaconMat.SetColor(ColorId, c);
        }

        if (beaconOrb != null)
        {
            float s = Mathf.Lerp(0.32f, 0.46f, pulse);
            beaconOrb.transform.localScale = Vector3.one * s;
        }
    }

    private void OnDisable()
    {
        if (hasPristinePos)
        {
            transform.localPosition = pristineLocalPos;
            transform.localRotation = pristineLocalRot;
        }
    }

    private void OnDestroy()
    {
        if (beaconMat != null)
            Destroy(beaconMat);
    }

    private void EnsureBeaconVisual()
    {
        if (beaconOrb != null)
            return;

        beaconOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        beaconOrb.name = "PatrolMineBeacon";
        beaconOrb.transform.SetParent(transform, false);
        beaconOrb.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        beaconOrb.transform.localScale = Vector3.one * 0.38f;

        Collider col = beaconOrb.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer mr = beaconOrb.GetComponent<Renderer>();
        if (mr != null)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            beaconMat = new Material(unlit);
            Color colInit = new Color(1.0f, 0.58f, 0.12f, 1f);
            if (beaconMat.HasProperty(BaseColorId)) beaconMat.SetColor(BaseColorId, colInit);
            if (beaconMat.HasProperty(ColorId)) beaconMat.SetColor(ColorId, colInit);
            mr.material = beaconMat;
        }
    }

    private void ClearHighlight()
    {
        if (cachedRenderers == null || mpb == null) return;
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] != null)
            {
                cachedRenderers[i].SetPropertyBlock(null);
            }
        }
    }
}
