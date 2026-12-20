using UnityEngine;

/// <summary>
/// Attached to island side coastlines in forked sea chunks.
/// Instead of frustrating webcam-jitter instant deaths when grazing an island edge,
/// smoothly deflects the vessel back into the open channel while playing tactile non-lethal
/// hull-bump & rock-scrape audio, camera impact jolt, lens sea-spray, and Unity Particle Pack
/// rock/metal impact sparks!
/// </summary>
public class SeaIslandDeflector : MonoBehaviour
{
    [Tooltip("-1 pushes vessel left (-X), +1 pushes vessel right (+X). 0 auto-picks away from island center.")]
    [SerializeField] private float pushDirection = 0f;
    [SerializeField] private float deflectImpulse = 10f;

    private float nextImpactFeedbackTime;

    private void OnEnable()
    {
        nextImpactFeedbackTime = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        TriggerNonLethalScrapeFeedback(other, isInitialContact: true);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlaneController vessel = other.GetComponentInParent<PlaneController>();
        if (vessel == null)
            vessel = other.GetComponent<PlaneController>();
        if (vessel == null)
            return;

        float dir = pushDirection;
        if (Mathf.Abs(dir) < 0.01f)
            dir = vessel.transform.position.x >= transform.position.x ? 1f : -1f;

        vessel.ApplyExternalLateralDeflection(dir * deflectImpulse, Time.deltaTime);

        if (Time.time >= nextImpactFeedbackTime)
            TriggerNonLethalScrapeFeedback(other, isInitialContact: false);
    }

    private void TriggerNonLethalScrapeFeedback(Collider other, bool isInitialContact)
    {
        if (!other.CompareTag("Player"))
            return;

        if (!isInitialContact && Time.time < nextImpactFeedbackTime)
            return;

        PlaneController vessel = other.GetComponentInParent<PlaneController>();
        if (vessel == null)
            vessel = other.GetComponent<PlaneController>();
        if (vessel == null)
            return;

        nextImpactFeedbackTime = Time.time + (isInitialContact ? 0.36f : 0.52f);

        bool isUsv = vessel.ActiveVesselType == VesselType.USV;
        float dir = pushDirection;
        if (Mathf.Abs(dir) < 0.01f)
            dir = vessel.transform.position.x >= transform.position.x ? 1f : -1f;

        float intensity = isInitialContact ? 0.92f : 0.62f;

        // 1. Real non-lethal hull bump + rocky shoreline scrape sound!
        SeaDynamicAudioController.PlayHullBump(intensity, isRockScrape: true, isUsv: isUsv);

        // 2. Unity Particle Pack rock/metal scrape sparks right on the hull contact side
        Vector3 contactPos = vessel.transform.position + new Vector3(-dir * 1.1f, 0.35f, 0.6f);
        SeaVfxCatalog.SpawnScrapeImpact(contactPos, new Vector3(dir, 0.45f, -0.3f), isRock: true);
        if (isInitialContact)
            SeaVfxCatalog.SpawnScrapeImpact(contactPos + Vector3.up * 0.25f, new Vector3(dir, 0.6f, 0f), isRock: false);

        // 3. Tactile micro camera jolt & localized sea-spray splash on the impact side of the lens
        PlaneCameraController cam = FindFirstObjectByType<PlaneCameraController>();
        if (cam != null)
            cam.AddImpulseShake(isInitialContact ? 0.18f : 0.10f, isInitialContact ? 0.20f : 0.14f);

        CameraWaterSplashController.TriggerWaveSplash(isInitialContact ? 0.72f : 0.44f, isUsv, -dir);
    }
}
