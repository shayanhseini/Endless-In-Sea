using System.Collections;
using UnityEngine;

public class SpeedPowerUpController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldMovementManager worldMovement;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlaneCameraController planeCameraController;

    [Header("Settings")]
    [SerializeField] private float duration = 6f;
    [SerializeField] private float maxDuration = 15f;
    [SerializeField] private float speedMultiplier = 1.90f;
    [SerializeField] private int bonusScore = 0;

    [Header("Speed Transition")]
    [SerializeField] private float speedTransitionDuration = 0.35f;

    [Header("Speed Particle")]
    [SerializeField] private ParticleSystem speedParticle;
    [SerializeField] private float particleMultiplier = 2f;

    private float initialParticleRate;
    private float remainingTime;

    private Coroutine powerUpCoroutine;
    private Coroutine speedTransitionCoroutine;

    public bool IsActive { get; private set; }
    public float RemainingTime => IsActive ? Mathf.Max(0f, remainingTime) : 0f;
    public float Duration => duration;

    private void Awake()
    {
        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (planeCameraController == null) planeCameraController = FindFirstObjectByType<PlaneCameraController>();

        if (speedParticle != null)
        {
            speedParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            speedParticle.gameObject.SetActive(false);
            initialParticleRate = 0f;
        }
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

    public void Activate()
    {
        // Picking up Speed Boost while already active MUST NOT stack speed — ONLY extend remaining time!
        if (IsActive)
        {
            remainingTime = Mathf.Min(remainingTime + duration, Mathf.Max(duration, maxDuration));
            SeaDynamicAudioController.PlayAbilityExtend(isBoost: true);
            SeaCombatHUDFeedback.TriggerAbilityExtendFlash(isBoost: true);
            return;
        }

        IsActive = true;
        remainingTime = duration;

        SetParticleRate(particleMultiplier);

        if (planeCameraController != null)
            planeCameraController.SetSpeedFOV(true);

        GameEvents.RaiseSpeedBoostActivated();

        if (speedTransitionCoroutine != null)
            StopCoroutine(speedTransitionCoroutine);

        if (worldMovement != null)
        {
            speedTransitionCoroutine = StartCoroutine(
                ChangeSpeedMultiplier(worldMovement.SpeedMultiplier, speedMultiplier)
            );
        }

        if (powerUpCoroutine != null)
            StopCoroutine(powerUpCoroutine);

        powerUpCoroutine = StartCoroutine(PowerUpRoutine());
    }

    public void ForceDeactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
        remainingTime = 0f;

        if (powerUpCoroutine != null)
        {
            StopCoroutine(powerUpCoroutine);
            powerUpCoroutine = null;
        }

        if (speedTransitionCoroutine != null)
        {
            StopCoroutine(speedTransitionCoroutine);
            speedTransitionCoroutine = null;
        }

        SetParticleRate(1f);

        if (planeCameraController != null)
            planeCameraController.SetSpeedFOV(false);

        if (worldMovement != null)
            worldMovement.SetSpeedMultiplier(1f);

        GameEvents.RaiseSpeedBoostDeactivated();
    }

    private IEnumerator PowerUpRoutine()
    {
        while (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            yield return null;
        }

        IsActive = false;
        remainingTime = 0f;
        powerUpCoroutine = null;

        GameEvents.RaiseSpeedBoostDeactivated();
        SetParticleRate(1f);

        if (planeCameraController != null)
            planeCameraController.SetSpeedFOV(false);

        if (speedTransitionCoroutine != null)
            StopCoroutine(speedTransitionCoroutine);

        if (worldMovement != null)
        {
            speedTransitionCoroutine = StartCoroutine(
                ChangeSpeedMultiplier(worldMovement.SpeedMultiplier, 1f)
            );
        }

        if (gameManager != null)
            gameManager.AddScore(bonusScore);
    }

    private IEnumerator ChangeSpeedMultiplier(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < speedTransitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / speedTransitionDuration));
            float multiplier = Mathf.Lerp(from, to, t);

            if (worldMovement != null)
                worldMovement.SetSpeedMultiplier(multiplier);

            yield return null;
        }

        if (worldMovement != null)
            worldMovement.SetSpeedMultiplier(to);

        speedTransitionCoroutine = null;
    }

    private void SetParticleRate(float multiplier)
    {
        if (speedParticle == null)
            return;

        var emission = speedParticle.emission;
        emission.rateOverTime = initialParticleRate * multiplier;
    }
}
