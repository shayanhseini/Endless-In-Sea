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
    private SeaBurnableWreck playerBurnable;

    public bool IsInvulnerable => Time.time < invulnerableUntilTime;

    private void Awake()
    {
        cameraController = FindFirstObjectByType<PlaneCameraController>();
        playerBurnable = SeaBurnableWreck.GetOrAdd(gameObject);
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += HandleGameStarted;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= HandleGameStarted;
    }

    private void HandleGameStarted()
    {
        if (playerBurnable != null)
            playerBurnable.RestorePristine();
    }

    public void HitObstacle(bool win = false)
    {
        if (cameraController == null)
            cameraController = FindFirstObjectByType<PlaneCameraController>();

        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;

        if (win)
        {
            GameEvents.RaisePlaneHit();
            PlayHitEffect();
            SeaVfxCatalog.SpawnExplosion(transform.position + Vector3.forward * 1.5f, big: true, scale: 1.4f);
            if (cameraController != null)
                cameraController.AddImpulseShake(0.55f, 0.42f);
            if (gameAudioController != null)
                gameAudioController.PlayExplosionSound(this.transform);
            gameManager.Victory();
            return;
        }

        // If vessel is in post-shield break grace period, ignore subsequent hits
        if (IsInvulnerable)
            return;

        if (shield != null && shield.IsActive)
        {
            // Non-lethal Shield-absorbed impact: heavy metallic hull crunch + shield shatter + sparks + splash!
            invulnerableUntilTime = Time.time + shieldBreakGracePeriod;

            GameEvents.RaisePlaneHit();
            PlayHitEffect();
            SeaVfxCatalog.SpawnExplosion(transform.position + Vector3.forward * 1.1f, big: false, scale: 0.72f);
            SeaVfxCatalog.SpawnScrapeImpact(transform.position + Vector3.up * 0.4f, Vector3.up, isRock: false);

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

        // Fatal collision: keep player boat visible, charred & burning with Unity Particle Pack fire/smoke!
        GameEvents.RaisePlaneHit();
        PlayHitEffect();
        if (playerBurnable == null)
            playerBurnable = SeaBurnableWreck.GetOrAdd(gameObject);
        if (playerBurnable != null)
        {
            playerBurnable.IgniteAndChar(
                bigExplosion: false,
                largeFlames: false,
                fireScale: 1.10f,
                applyDamageTilt: true);
        }

        if (cameraController != null)
            cameraController.AddImpulseShake(0.52f, 0.38f);
        if (gameAudioController != null)
            gameAudioController.PlayExplosionSound(this.transform);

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
