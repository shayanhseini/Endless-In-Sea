using UnityEngine;

/// <summary>
/// Attached to island side coastlines in forked sea chunks.
/// Instead of frustrating webcam-jitter instant deaths when grazing an island edge,
/// smoothly deflects the vessel back into the open channel (while keeping head-on
/// nose impacts as real hazards).
/// </summary>
public class SeaIslandDeflector : MonoBehaviour
{
    [Tooltip("-1 pushes vessel left (-X), +1 pushes vessel right (+X). 0 auto-picks away from island center.")]
    [SerializeField] private float pushDirection = 0f;
    [SerializeField] private float deflectImpulse = 10f;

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
        {
            dir = vessel.transform.position.x >= transform.position.x ? 1f : -1f;
        }

        vessel.ApplyExternalLateralDeflection(dir * deflectImpulse, Time.deltaTime);
    }
}
