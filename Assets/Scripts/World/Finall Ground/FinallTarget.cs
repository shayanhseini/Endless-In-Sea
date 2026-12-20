using UnityEngine;

public class FinallTarget : MonoBehaviour
{
    public static Transform ActiveTargetTransform { get; private set; }

    private Collider pickupCollider;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        ActiveTargetTransform = transform;
        if (pickupCollider != null)
            pickupCollider.enabled = true;
    }

    private void OnDisable()
    {
        if (ActiveTargetTransform == transform)
            ActiveTargetTransform = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlaneInteraction plane = other.GetComponentInParent<PlaneInteraction>();
        if (plane == null)
            plane = other.GetComponent<PlaneInteraction>();
        if (plane == null)
            return;

        plane.HitObstacle(true);
        gameObject.SetActive(false);
    }
}
