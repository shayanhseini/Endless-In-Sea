using UnityEngine;

/// <summary>
/// Attached to island side coastlines in forked sea chunks.
/// Instead of frustrating webcam-jitter instant deaths when grazing an island edge,
/// smoothly deflects the vessel back into the open channel while playing tactile non-lethal
/// hull-bump & rock-scrape audio, subtle camera jolt, and localized lens sea-spray.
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

        float intensity = isInitialContact ? 0.90f : 0.58f;

        // Non-lethal hull bump + rocky shoreline scrape sound!
        SeaDynamicAudioController.PlayHullBump(intensity, isRockScrape: true, isUsv: isUsv);

        PlaneCameraController cam = FindFirstObjectByType<PlaneCameraController>();
        if (cam != null)
            cam.AddImpulseShake(isInitialContact ? 0.16f : 0.09f, isInitialContact ? 0.18f : 0.12f);

        CameraWaterSplashController.TriggerWaveSplash(isInitialContact ? 0.68f : 0.40f, isUsv, -dir);
    }
}
