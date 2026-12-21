using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tactical Naval Energy Shield Controller:
/// - Drives the custom URP Fresnel + Procedural Hex Grid dome shader (crystal-clear center, glowing cyan rim)
/// - Fits tightly to the active watercraft hull (Speedboat vs USV) with a glowing waterline contact skirt
/// - Animated waterline-up deployment curtain on activation
/// - Bow-to-stern recharge energy sweep when extending active duration
/// - Tactical amber warning pulse during final 2.5 seconds
/// - Expanding hex-shatter plasma shockwave burst on Consume() when blocking a sea mine or enemy missile
/// </summary>
public class ShieldController : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float shieldDuration = 6f;
    [SerializeField] private float maxDuration = 16f;
    [SerializeField] private float usvDurationMultiplier = 1.30f;
    [SerializeField] private float usvStartingShieldDuration = 5.5f;
    [SerializeField] private float visualLeadTime = 0.28f;
    [SerializeField] private float warningThreshold = 2.5f;

    [Header("Visual")]
    [SerializeField] private GameObject shieldVisual;
    [SerializeField] private Material haloRingMaterial;
    [SerializeField] private float shieldScale = 1.0f;
    [SerializeField] private float scaleDuration = 0.28f;

    private static readonly int DeployProgressId = Shader.PropertyToID("_DeployProgress");
    private static readonly int WarningFactorId = Shader.PropertyToID("_WarningFactor");
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
    private static readonly int RechargePosId = Shader.PropertyToID("_RechargePos");
    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    private static readonly int OverallAlphaId = Shader.PropertyToID("_OverallAlpha");

    private float remainingTime;
    private Coroutine animCoroutine;
    private bool visualDeactivated;
    private bool isShattering;

    private Transform domeTransform;
    private Transform haloRingTransform;
    private Material domeMatInstance;
    private Material haloMatInstance;
    private Mesh proceduralDomeMesh;
    private Mesh proceduralRingMesh;
    private bool usesCustomShieldShader;

    private float rechargeWaveTimer = -1f;
    private const float RechargeWaveDuration = 0.44f;

    // Fitted vessel-specific dome geometry (in player-local coordinates with shieldVisual at Vector3.zero)
    private Vector3 fittedDomePos = new Vector3(0f, 0.62f, 0.25f);
    private Vector3 fittedDomeScale = new Vector3(2.55f, 2.25f, 5.20f);
    private Vector3 fittedRingPos = new Vector3(0f, 0.14f, 0.25f);
    private Vector3 fittedRingScale = new Vector3(1.18f, 1.0f, 2.42f);

    private float EffectiveDuration =>
        VesselSelectionManager.SelectedVessel == VesselType.USV
            ? shieldDuration * usvDurationMultiplier
            : shieldDuration;

    public bool IsActive => remainingTime > 0f;
    public float RemainingTime => Mathf.Max(0f, remainingTime);
    public float Duration => EffectiveDuration;

    private void Awake()
    {
        if (shieldVisual == null)
            return;

        // Normalize root offset so fitted dome coordinates align identically for Speedboat & USV
        shieldVisual.transform.localPosition = Vector3.zero;
        shieldVisual.transform.localRotation = Quaternion.identity;

        SetupDomeAndHaloVisuals();
        ApplyVesselFit(VesselSelectionManager.SelectedVessel);

        shieldVisual.SetActive(false);
        shieldVisual.transform.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        if (domeMatInstance != null) Destroy(domeMatInstance);
        if (haloMatInstance != null) Destroy(haloMatInstance);
        if (proceduralDomeMesh != null) Destroy(proceduralDomeMesh);
        if (proceduralRingMesh != null) Destroy(proceduralRingMesh);
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += HandleGameStarted;
        GameEvents.GameOver += ForceDeactivate;
        GameEvents.Victory += ForceDeactivate;
        VesselSelectionManager.VesselChanged += HandleVesselChanged;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= HandleGameStarted;
        GameEvents.GameOver -= ForceDeactivate;
        GameEvents.Victory -= ForceDeactivate;
        VesselSelectionManager.VesselChanged -= HandleVesselChanged;
    }

    private void HandleGameStarted()
    {
        if (VesselSelectionManager.SelectedVessel == VesselType.USV && usvStartingShieldDuration > 0.1f)
        {
            ActivateStarterArmor(usvStartingShieldDuration);
        }
    }

    private void ActivateStarterArmor(float customDuration)
    {
        remainingTime = customDuration;
        visualDeactivated = false;
        isShattering = false;
        rechargeWaveTimer = -1f;

        ApplyVesselFit(VesselType.USV);
        StartDeployAnimation();
        GameEvents.RaiseShieldActivated();
        SeaCombatHUDFeedback.ShowFloatingToast("سپر زرهی شهپاد فعال!", new Color(0.28f, 0.94f, 1.0f, 1f));
    }

    private void HandleVesselChanged(VesselType type)
    {
        ApplyVesselFit(type);
    }

    private void SetupDomeAndHaloVisuals()
    {
        MeshRenderer domeRenderer = shieldVisual.GetComponentInChildren<MeshRenderer>(true);
        if (domeRenderer == null)
            return;

        domeTransform = domeRenderer.transform;

        // Upgrade low-poly Unity primitive sphere to silky-smooth high-resolution ellipsoid dome
        MeshFilter mf = domeRenderer.GetComponent<MeshFilter>();
        if (mf != null)
        {
            proceduralDomeMesh = BuildSmoothDomeSphereMesh(48, 28, 0.5f);
            mf.sharedMesh = proceduralDomeMesh;
        }

        // Shield energy barrier must NEVER cast or receive shadows
        domeRenderer.shadowCastingMode = ShadowCastingMode.Off;
        domeRenderer.receiveShadows = false;

        // Ensure our custom Fresnel + Hex shader is active (falls back gracefully if shader missing)
        Shader tacticalShader = Shader.Find("EndlessInSea/URP Tactical Energy Shield");
        if (tacticalShader != null)
        {
            domeMatInstance = domeRenderer.sharedMaterial != null
                ? new Material(domeRenderer.sharedMaterial)
                : new Material(tacticalShader);
            if (domeMatInstance.shader != tacticalShader)
                domeMatInstance.shader = tacticalShader;
            domeRenderer.material = domeMatInstance;
            usesCustomShieldShader = true;

            domeMatInstance.SetFloat(DeployProgressId, 1f);
            domeMatInstance.SetFloat(WarningFactorId, 0f);
            domeMatInstance.SetFloat(HitFlashId, 0f);
            domeMatInstance.SetFloat(RechargePosId, -1.5f);
            domeMatInstance.SetFloat(DissolveId, 0f);
            domeMatInstance.SetFloat(OverallAlphaId, 1f);
        }
        else
        {
            domeMatInstance = domeRenderer.material;
            usesCustomShieldShader = domeMatInstance != null && domeMatInstance.HasProperty(DeployProgressId);
        }

        // Create sleek segmented holographic waterline perimeter ring around the base of the dome
        Transform existingRing = shieldVisual.transform.Find("ShieldWaterlineHalo");
        GameObject ringObj;
        if (existingRing != null)
        {
            ringObj = existingRing.gameObject;
        }
        else
        {
            ringObj = new GameObject("ShieldWaterlineHalo");
            ringObj.transform.SetParent(shieldVisual.transform, false);
        }

        haloRingTransform = ringObj.transform;
        MeshFilter ringMf = ringObj.GetComponent<MeshFilter>();
        if (ringMf == null) ringMf = ringObj.AddComponent<MeshFilter>();
        MeshRenderer ringMr = ringObj.GetComponent<MeshRenderer>();
        if (ringMr == null) ringMr = ringObj.AddComponent<MeshRenderer>();

        proceduralRingMesh = BuildSegmentedHaloRingMesh(64, 0.94f, 1.05f);
        ringMf.sharedMesh = proceduralRingMesh;
        ringMr.shadowCastingMode = ShadowCastingMode.Off;
        ringMr.receiveShadows = false;

        if (haloRingMaterial != null)
        {
            haloMatInstance = new Material(haloRingMaterial);
        }
        else
        {
            Shader ringShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (ringShader == null) ringShader = Shader.Find("Sprites/Default");
            haloMatInstance = new Material(ringShader);
        }
        ConfigureTransparentUnlit(haloMatInstance, new Color(0.22f, 0.95f, 1.0f, 0.52f));
        ringMr.material = haloMatInstance;
    }

    private void ApplyVesselFit(VesselType type)
    {
        if (type == VesselType.USV)
        {
            // Wide low-profile stealth hull with side sponsons
            fittedDomePos = new Vector3(0f, 0.54f, 0.26f);
            fittedDomeScale = new Vector3(2.95f, 1.98f, 5.30f);
            fittedRingPos = new Vector3(0f, 0.12f, 0.26f);
            fittedRingScale = new Vector3(1.36f, 1.0f, 2.46f);
        }
        else
        {
            // Sleek planing Speedboat hull with radar arch & Iranian flag
            fittedDomePos = new Vector3(0f, 0.62f, 0.25f);
            fittedDomeScale = new Vector3(2.55f, 2.25f, 5.20f);
            fittedRingPos = new Vector3(0f, 0.14f, 0.25f);
            fittedRingScale = new Vector3(1.18f, 1.0f, 2.40f);
        }

        if (domeTransform != null)
        {
            domeTransform.localPosition = fittedDomePos;
            domeTransform.localRotation = Quaternion.identity;
            domeTransform.localScale = fittedDomeScale;
        }

        if (haloRingTransform != null)
        {
            haloRingTransform.localPosition = fittedRingPos;
            haloRingTransform.localScale = fittedRingScale;
        }
    }

    private void Update()
    {
        if (isShattering)
            return;

        if (!IsActive)
            return;

        remainingTime -= Time.deltaTime;

        // Advance bow-to-stern recharge wave if active
        if (rechargeWaveTimer >= 0f)
        {
            rechargeWaveTimer += Time.deltaTime;
            float u = Mathf.Clamp01(rechargeWaveTimer / RechargeWaveDuration);
            float zWave = Mathf.Lerp(0.85f, -0.85f, u);
            if (domeMatInstance != null && usesCustomShieldShader)
                domeMatInstance.SetFloat(RechargePosId, zWave);
            if (u >= 1f)
            {
                rechargeWaveTimer = -1f;
                if (domeMatInstance != null && usesCustomShieldShader)
                    domeMatInstance.SetFloat(RechargePosId, -1.5f);
            }
        }

        // Drive warning color & subtle hover/breathing dynamics
        float warningFactor = remainingTime <= warningThreshold
            ? Mathf.Clamp01(1f - (remainingTime / Mathf.Max(0.1f, warningThreshold)))
            : 0f;

        if (domeMatInstance != null && usesCustomShieldShader && !visualDeactivated)
        {
            domeMatInstance.SetFloat(WarningFactorId, warningFactor);
        }

        if (shieldVisual != null && shieldVisual.activeSelf && animCoroutine == null && !visualDeactivated)
        {
            float breathe = 1.0f + 0.014f * Mathf.Sin(Time.time * 3.4f);
            if (rechargeWaveTimer >= 0f)
            {
                float pulse = Mathf.Sin(Mathf.Clamp01(rechargeWaveTimer / RechargeWaveDuration) * Mathf.PI);
                breathe += pulse * 0.055f;
            }
            shieldVisual.transform.localScale = Vector3.one * (shieldScale * breathe);
        }

        // Animate waterline holographic perimeter ring
        if (haloRingTransform != null && haloMatInstance != null && !visualDeactivated)
        {
            float rotSpeed = warningFactor > 0.01f ? 52f : 24f;
            haloRingTransform.Rotate(0f, rotSpeed * Time.deltaTime, 0f, Space.Self);

            Color cyanRing = new Color(0.22f, 0.96f, 1.0f, 0.44f + 0.12f * Mathf.Sin(Time.time * 4.5f));
            Color amberRing = new Color(1.0f, 0.64f, 0.14f, 0.35f + 0.38f * Mathf.Abs(Mathf.Sin(Time.time * 12f)));
            Color ringCol = Color.Lerp(cyanRing, amberRing, warningFactor);
            if (rechargeWaveTimer >= 0f)
                ringCol = Color.Lerp(ringCol, new Color(0.85f, 1f, 1f, 0.85f), 0.65f);
            SetUnlitColor(haloMatInstance, ringCol);
        }

        if (!visualDeactivated && remainingTime <= visualLeadTime)
        {
            visualDeactivated = true;
            StartRetractAnimation();
        }

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            DeactivateShield(shatter: false);
        }
    }

    public void Activate()
    {
        float addDur = EffectiveDuration;
        float capDur = Mathf.Max(addDur, maxDuration);

        // Picking up a Shield while already active MUST NOT stack shields — ONLY extend remaining time!
        if (IsActive)
        {
            remainingTime = Mathf.Min(remainingTime + addDur, capDur);
            rechargeWaveTimer = 0f;
            SeaDynamicAudioController.PlayAbilityExtend(isBoost: false);
            SeaCombatHUDFeedback.TriggerAbilityExtendFlash(isBoost: false);
            SeaCombatHUDFeedback.ShowFloatingToast(
                $"+{Mathf.RoundToInt(addDur)}s تمدید سپر دفاعی!",
                new Color(0.28f, 0.94f, 1.0f, 1f)
            );

            if (visualDeactivated && shieldVisual != null)
            {
                visualDeactivated = false;
                StartDeployAnimation();
            }
            return;
        }

        remainingTime = addDur;
        visualDeactivated = false;
        isShattering = false;
        rechargeWaveTimer = -1f;

        ApplyVesselFit(VesselSelectionManager.SelectedVessel);
        StartDeployAnimation();
        GameEvents.RaiseShieldActivated();
        SeaCombatHUDFeedback.ShowFloatingToast(
            $"سپر دفاعی ({Mathf.RoundToInt(addDur)}s)",
            new Color(0.28f, 0.94f, 1.0f, 1f)
        );
    }

    public void Consume()
    {
        if (!IsActive)
            return;

        remainingTime = 0f;
        visualDeactivated = true;
        DeactivateShield(shatter: true);
    }

    private void DeactivateShield(bool shatter)
    {
        if (shatter)
            StartShatterAnimation();
        else
            StartRetractAnimation();

        GameEvents.RaiseShieldDeactivated();
    }

    public void ForceDeactivate()
    {
        if (!IsActive && !isShattering)
            return;

        remainingTime = 0f;
        visualDeactivated = true;
        isShattering = false;

        if (animCoroutine != null)
        {
            StopCoroutine(animCoroutine);
            animCoroutine = null;
        }

        if (shieldVisual != null)
            shieldVisual.SetActive(false);

        GameEvents.RaiseShieldDeactivated();
    }

    private void StartDeployAnimation()
    {
        if (shieldVisual == null) return;
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(DeployCoroutine());
    }

    private void StartRetractAnimation()
    {
        if (shieldVisual == null || !shieldVisual.activeSelf) return;
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(RetractCoroutine());
    }

    private void StartShatterAnimation()
    {
        if (shieldVisual == null) return;
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(ShatterCoroutine());
    }

    private IEnumerator DeployCoroutine()
    {
        shieldVisual.SetActive(true);
        isShattering = false;

        if (domeMatInstance != null && usesCustomShieldShader)
        {
            domeMatInstance.SetFloat(WarningFactorId, 0f);
            domeMatInstance.SetFloat(HitFlashId, 0.35f);
            domeMatInstance.SetFloat(DissolveId, 0f);
            domeMatInstance.SetFloat(RechargePosId, -1.5f);
            domeMatInstance.SetFloat(OverallAlphaId, 1f);
        }

        float elapsed = 0f;
        float dur = Mathf.Max(0.14f, scaleDuration);
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            shieldVisual.transform.localScale = Vector3.one * (shieldScale * Mathf.Lerp(0.84f, 1.0f, ease));
            if (domeMatInstance != null && usesCustomShieldShader)
            {
                domeMatInstance.SetFloat(DeployProgressId, ease);
                domeMatInstance.SetFloat(HitFlashId, (1f - ease) * 0.38f);
            }
            if (haloMatInstance != null)
                SetUnlitColor(haloMatInstance, new Color(0.35f, 0.98f, 1.0f, 0.55f * ease));

            yield return null;
        }

        shieldVisual.transform.localScale = Vector3.one * shieldScale;
        if (domeMatInstance != null && usesCustomShieldShader)
        {
            domeMatInstance.SetFloat(DeployProgressId, 1f);
            domeMatInstance.SetFloat(HitFlashId, 0f);
            domeMatInstance.SetFloat(OverallAlphaId, 1f);
        }
        animCoroutine = null;
    }

    private IEnumerator RetractCoroutine()
    {
        float elapsed = 0f;
        float dur = Mathf.Max(0.14f, scaleDuration);
        Vector3 startScale = shieldVisual.transform.localScale;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float ease = t * t;

            shieldVisual.transform.localScale = Vector3.Lerp(startScale, Vector3.one * (shieldScale * 0.88f), ease);
            if (domeMatInstance != null && usesCustomShieldShader)
            {
                domeMatInstance.SetFloat(DeployProgressId, 1f - ease);
                domeMatInstance.SetFloat(OverallAlphaId, 1f - ease);
            }
            if (haloMatInstance != null)
                SetUnlitColor(haloMatInstance, new Color(1.0f, 0.65f, 0.15f, 0.45f * (1f - ease)));

            yield return null;
        }

        shieldVisual.SetActive(false);
        animCoroutine = null;
    }

    private IEnumerator ShatterCoroutine()
    {
        isShattering = true;
        shieldVisual.SetActive(true);

        float elapsed = 0f;
        const float shatterDuration = 0.36f;

        while (elapsed < shatterDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / shatterDuration);
            float expand = 1f - Mathf.Pow(1f - t, 2.4f);

            // Explosive kinetic shockwave expansion while individual hex cells fracture apart
            shieldVisual.transform.localScale = Vector3.one * (shieldScale * Mathf.Lerp(1.02f, 1.68f, expand));

            if (domeMatInstance != null && usesCustomShieldShader)
            {
                domeMatInstance.SetFloat(DeployProgressId, 1f);
                domeMatInstance.SetFloat(HitFlashId, Mathf.Pow(1f - t, 1.6f));
                domeMatInstance.SetFloat(DissolveId, Mathf.SmoothStep(0f, 1f, t));
                domeMatInstance.SetFloat(OverallAlphaId, 1f - t * t);
            }

            if (haloMatInstance != null)
                SetUnlitColor(haloMatInstance, new Color(0.85f, 1.0f, 1.0f, 0.85f * (1f - t)));

            yield return null;
        }

        isShattering = false;
        shieldVisual.SetActive(false);
        shieldVisual.transform.localScale = Vector3.one * shieldScale;

        if (domeMatInstance != null && usesCustomShieldShader)
        {
            domeMatInstance.SetFloat(HitFlashId, 0f);
            domeMatInstance.SetFloat(DissolveId, 0f);
            domeMatInstance.SetFloat(OverallAlphaId, 1f);
        }

        animCoroutine = null;
    }

    // =========================================================================
    // Procedural High-Smoothness Dome & Segmented Waterline Halo Ring Meshes
    // =========================================================================

    private static Mesh BuildSmoothDomeSphereMesh(int lonSegments, int latSegments, float radius)
    {
        Mesh mesh = new Mesh { name = "TacticalShieldDome_Runtime" };
        int vertCount = (lonSegments + 1) * (latSegments + 1);
        Vector3[] verts = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        int idx = 0;
        for (int lat = 0; lat <= latSegments; lat++)
        {
            float v = lat / (float)latSegments;
            float phi = v * Mathf.PI; // 0 (top pole) -> PI (bottom pole)
            float sinPhi = Mathf.Sin(phi);
            float cosPhi = Mathf.Cos(phi);

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float u = lon / (float)lonSegments;
                float theta = u * Mathf.PI * 2f;
                Vector3 n = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta));
                normals[idx] = n;
                verts[idx] = n * radius;
                uvs[idx] = new Vector2(u, v);
                idx++;
            }
        }

        int[] tris = new int[lonSegments * latSegments * 6];
        int t = 0;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int i0 = lat * (lonSegments + 1) + lon;
                int i1 = i0 + 1;
                int i2 = i0 + (lonSegments + 1);
                int i3 = i2 + 1;

                tris[t++] = i0;
                tris[t++] = i1;
                tris[t++] = i2;

                tris[t++] = i1;
                tris[t++] = i3;
                tris[t++] = i2;
            }
        }

        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildSegmentedHaloRingMesh(int segments, float innerR, float outerR)
    {
        // Builds a crisp segmented 8-arc horizontal energy ring hovering at the waterline perimeter
        Mesh mesh = new Mesh { name = "ShieldWaterlineHalo_Runtime" };
        int arcCount = 8;
        int segsPerArc = Mathf.Max(4, segments / arcCount);
        float arcSpan = (Mathf.PI * 2f / arcCount) * 0.72f; // 72% glowing arc, 28% tactical gap
        float stepAngle = Mathf.PI * 2f / arcCount;

        int vertsPerArc = (segsPerArc + 1) * 2;
        Vector3[] verts = new Vector3[arcCount * vertsPerArc];
        Vector3[] normals = new Vector3[verts.Length];
        int[] tris = new int[arcCount * segsPerArc * 6];

        int vIdx = 0;
        int tIdx = 0;
        for (int a = 0; a < arcCount; a++)
        {
            float baseAngle = a * stepAngle;
            int arcStartVert = vIdx;

            for (int s = 0; s <= segsPerArc; s++)
            {
                float frac = s / (float)segsPerArc;
                float ang = baseAngle + frac * arcSpan;
                float c = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);

                verts[vIdx] = new Vector3(c * innerR, 0f, sn * innerR);
                normals[vIdx] = Vector3.up;
                vIdx++;

                verts[vIdx] = new Vector3(c * outerR, 0f, sn * outerR);
                normals[vIdx] = Vector3.up;
                vIdx++;
            }

            for (int s = 0; s < segsPerArc; s++)
            {
                int i0 = arcStartVert + s * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;

                tris[tIdx++] = i0;
                tris[tIdx++] = i2;
                tris[tIdx++] = i1;

                tris[tIdx++] = i1;
                tris[tIdx++] = i2;
                tris[tIdx++] = i3;
            }
        }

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
        mat.renderQueue = (int)RenderQueue.Transparent + 25;
        SetUnlitColor(mat, color);
    }

    private static void SetUnlitColor(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
    }
}
