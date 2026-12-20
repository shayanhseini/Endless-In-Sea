using System.Collections;
using UnityEngine;

public class ShieldController : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float shieldDuration = 6f;
    [SerializeField] private float maxDuration = 15f;
    [SerializeField] private float visualLeadTime = 0.25f;

    [Header("Visual")]
    [SerializeField] private GameObject shieldVisual;
    [SerializeField] private float shieldScale = 1.5f;
    [SerializeField] private float scaleDuration = 0.25f;

    private float remainingTime;
    private Coroutine scaleCoroutine;
    private bool visualDeactivated;
    private Material shieldMatInstance;
    private Color shieldBaseColor = new Color(0.18f, 0.85f, 1.0f, 0.17f);

    public bool IsActive => remainingTime > 0f;
    public float RemainingTime => Mathf.Max(0f, remainingTime);

    private void Awake()
    {
        if (shieldVisual == null)
            return;

        Renderer r = shieldVisual.GetComponentInChildren<Renderer>(true);
        if (r != null)
        {
            shieldMatInstance = r.material;
            if (shieldMatInstance.HasProperty("_BaseColor"))
                shieldMatInstance.SetColor("_BaseColor", shieldBaseColor);
            if (shieldMatInstance.HasProperty("_Color"))
                shieldMatInstance.SetColor("_Color", shieldBaseColor);
            if (shieldMatInstance.HasProperty("_EmissionColor"))
            {
                shieldMatInstance.EnableKeyword("_EMISSION");
                shieldMatInstance.SetColor("_EmissionColor", new Color(0.08f, 0.55f, 0.72f, 1f));
            }
        }

        shieldVisual.SetActive(true);
        shieldVisual.transform.localScale = Vector3.zero;
    }

    private void OnDestroy()
    {
        if (shieldMatInstance != null)
            Destroy(shieldMatInstance);
    }

    private void OnEnable()
    {
        GameEvents.GameOver += ForceDeactivate;
        GameEvents.Victory += ForceDeactivate;
    }

    private void OnDisable()
    {
        GameEvents.GameOver -= ForceDeactivate;
        GameEvents.Victory -= ForceDeactivate;
    }

    private void Update()
    {
        if (!IsActive)
            return;

        remainingTime -= Time.deltaTime;

        // Subtle warning pulse during the final 2.0 seconds so the player senses the shield expiring
        if (shieldMatInstance != null && !visualDeactivated)
        {
            float pulse = remainingTime <= 2.0f
                ? (0.10f + 0.14f * Mathf.Abs(Mathf.Sin(Time.time * 10f)))
                : (0.15f + 0.03f * Mathf.Sin(Time.time * 3.2f));
            Color c = new Color(shieldBaseColor.r, shieldBaseColor.g, shieldBaseColor.b, pulse);
            if (shieldMatInstance.HasProperty("_BaseColor"))
                shieldMatInstance.SetColor("_BaseColor", c);
            else if (shieldMatInstance.HasProperty("_Color"))
                shieldMatInstance.SetColor("_Color", c);
        }

        if (!visualDeactivated && remainingTime <= visualLeadTime)
        {
            visualDeactivated = true;
            DeactivateShieldVisual();
        }

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            DeactivateShield();
        }
    }

    public void Activate()
    {
        // Picking up a Shield while already active MUST NOT double/stack shields — ONLY extend remaining time!
        if (IsActive)
        {
            remainingTime = Mathf.Min(remainingTime + shieldDuration, Mathf.Max(shieldDuration, maxDuration));
            SeaDynamicAudioController.PlayAbilityExtend(isBoost: false);
            SeaCombatHUDFeedback.TriggerAbilityExtendFlash(isBoost: false);

            if (visualDeactivated && shieldVisual != null)
            {
                visualDeactivated = false;
                StartScaleAnimation(shieldVisual.transform.localScale, Vector3.one * shieldScale);
            }
            return;
        }

        remainingTime = shieldDuration;
        visualDeactivated = false;

        ActivateShieldVisual();
        GameEvents.RaiseShieldActivated();
    }

    public void Consume()
    {
        if (!IsActive)
            return;

        remainingTime = 0f;
        DeactivateShield();
    }

    private void DeactivateShield()
    {
        DeactivateShieldVisual();
        GameEvents.RaiseShieldDeactivated();
    }

    private void ActivateShieldVisual()
    {
        if (shieldVisual == null)
            return;

        shieldVisual.SetActive(true);
        StartScaleAnimation(Vector3.zero, Vector3.one * shieldScale);
    }

    private void DeactivateShieldVisual()
    {
        if (shieldVisual == null)
            return;

        StartScaleAnimation(shieldVisual.transform.localScale, Vector3.zero);
    }

    private void StartScaleAnimation(Vector3 from, Vector3 to)
    {
        if (scaleCoroutine != null)
            StopCoroutine(scaleCoroutine);

        scaleCoroutine = StartCoroutine(ScaleAnimation(from, to));
    }

    private IEnumerator ScaleAnimation(Vector3 from, Vector3 to)
    {
        shieldVisual.transform.localScale = from;
        float elapsed = 0f;

        while (elapsed < scaleDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / scaleDuration));
            shieldVisual.transform.localScale = Vector3.Lerp(from, to, t);
            yield return null;
        }

        shieldVisual.transform.localScale = to;
        scaleCoroutine = null;
    }

    public void ForceDeactivate()
    {
        if (!IsActive)
            return;

        remainingTime = 0f;
        visualDeactivated = true;

        DeactivateShieldVisual();
        GameEvents.RaiseShieldDeactivated();
    }
}
