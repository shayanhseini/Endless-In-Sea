using System.Collections;
using UnityEngine;

public class PlaneInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ShieldController shield;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameAudioController gameAudioController;

    [Header("Hit Effect")]
    [SerializeField] private GameObject hitEffect;

    [Header("Invulnerability Grace Period")]
    [Tooltip("Immunity window after shield is consumed so multi-collider triggers or simultaneous missiles do not kill the player.")]
    [SerializeField] private float shieldBreakGracePeriod = 0.8f;

    private float invulnerableUntilTime = -1f;
    private PlaneCameraController cameraController;
    private bool endingSequenceStarted;

    public bool IsInvulnerable => Time.time < invulnerableUntilTime || endingSequenceStarted;

    /// <summary>Marks the vessel immune during the clean standoff rocket-salvo victory sequence.</summary>
    public void MarkEndingSequenceActive()
    {
        endingSequenceStarted = true;
    }

    private void Awake()
    {
        cameraController = FindFirstObjectByType<PlaneCameraController>();
        endingSequenceStarted = false;
    }

    private void OnDestroy()
    {
        if (endingSequenceStarted && Time.timeScale > 0.01f && Time.timeScale < 0.99f)
            Time.timeScale = 1f;
    }

    public void HitObstacle(bool win = false)
    {
        if (endingSequenceStarted)
            return;

        if (gameManager != null && (gameManager.State != GameState.Playing || gameManager.IsEndingSequence))
            return;

        if (cameraController == null)
            cameraController = FindFirstObjectByType<PlaneCameraController>();

        bool isUsv = VesselSelectionManager.GetActiveProfile().isHeavyHull;

        if (win)
        {
            endingSequenceStarted = true;
            if (gameManager != null)
                gameManager.BeginEndingSequence();

            GameEvents.RaisePlaneHit();
            PlayHitEffect();
            if (cameraController != null)
                cameraController.AddImpulseShake(0.60f, 0.56f);
            CameraWaterSplashController.TriggerWaveSplash(1.0f, isUsv, 0f);
            if (gameAudioController != null)
                gameAudioController.PlayExplosionSound(this.transform);
            SeaDynamicAudioController.PlayVictorySting();
            SeaCombatHUDFeedback.ShowFloatingToast("اصابت مستقیم به هدف!", new Color(1.0f, 0.84f, 0.22f, 1f));

            StartCoroutine(CinematicVictoryRoutine());
            return;
        }

        // If plane is in post-shield break grace period, ignore subsequent hits
        if (IsInvulnerable)
            return;

        if (shield != null && shield.IsActive)
        {
            // Non-lethal Shield-absorbed impact: heavy metallic hull crunch + shield shatter + splash!
            invulnerableUntilTime = Time.time + shieldBreakGracePeriod;

            GameEvents.RaisePlaneHit();
            PlayHitEffect();
            if (cameraController != null)
                cameraController.AddImpulseShake(0.32f, 0.28f);
            CameraWaterSplashController.TriggerWaveSplash(0.95f, isUsv, 0f);
            SeaCombatHUDFeedback.TriggerShieldBreakFlash();
            SeaDynamicAudioController.PlayShieldShatter();
            SeaDynamicAudioController.PlayHullHeavyImpact(isUsv);
            SeaDynamicAudioController.PlayWaveSlam(0.95f, isUsv);

            shield.Consume();
            return;
        }

        endingSequenceStarted = true;
        if (gameManager != null)
            gameManager.BeginEndingSequence();

        GameEvents.RaisePlaneHit();
        PlayHitEffect();
        if (cameraController != null)
            cameraController.AddImpulseShake(0.55f, 0.45f);
        CameraWaterSplashController.TriggerWaveSplash(1.0f, isUsv, 0f);
        if (gameAudioController != null)
            gameAudioController.PlayExplosionSound(this.transform);
        SeaDynamicAudioController.PlayDefeatSting();

        StartCoroutine(CinematicDefeatRoutine());
    }

    private IEnumerator CinematicVictoryRoutine()
    {
        // Dramatic impact freeze-frame + cinematic slow-motion bloom before EndPanel opens
        Time.timeScale = 0.06f;
        yield return new WaitForSecondsRealtime(0.06f);

        Time.timeScale = 0.24f;
        yield return new WaitForSecondsRealtime(0.62f);

        float elapsed = 0f;
        const float rampDur = 0.44f;
        while (elapsed < rampDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / rampDur);
            Time.timeScale = Mathf.Lerp(0.24f, 1.0f, t * t);
            yield return null;
        }

        Time.timeScale = 1f;
        if (gameManager != null)
            gameManager.Victory();
    }

    private IEnumerator CinematicDefeatRoutine()
    {
        // Crisp 60ms kinetic hit-stop + brief slow-mo impact beat before Defeat EndPanel
        Time.timeScale = 0.04f;
        yield return new WaitForSecondsRealtime(0.06f);

        float elapsed = 0f;
        const float slowDur = 0.56f;
        while (elapsed < slowDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slowDur);
            Time.timeScale = Mathf.Lerp(0.28f, 1.0f, t * t);
            yield return null;
        }

        Time.timeScale = 1f;
        if (gameManager != null)
            gameManager.GameOver();
    }

    private void PlayHitEffect()
    {
        if (hitEffect == null)
            return;

        hitEffect.SetActive(false);
        hitEffect.transform.position = transform.position;
        hitEffect.SetActive(true);
    }

    private void DisableShield()
    {
        if (shield == null)
            return;

        shield.ForceDeactivate();
    }
}
