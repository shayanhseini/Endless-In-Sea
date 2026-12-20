using UnityEngine;

/// <summary>
/// Sea hazard obstacle (naval mines, island bow rocks, etc.).
/// On collision, NEVER hides or disables the object — instead disables only its collider,
/// chars the wreckage dark soot-ash, tilts it physically, and ignites persistent Unity Particle Pack
/// flames & smoke! Restores cleanly to pristine state in OnEnable when pooled sea chunks recycle.
/// </summary>
public class Obstacle : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject box;
    [SerializeField] private Transform inner;

    [Header("Inner Animation (Optional)")]
    [SerializeField] private float moveHeight = 1.5f;
    [SerializeField] private float moveDuration = 1f;

    private Vector3 initialInnerPosition;
    private Collider pickupCollider;
    private SeaBurnableWreck burnable;
    private bool hasHit;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        burnable = SeaBurnableWreck.GetOrAdd(gameObject);

        if (inner != null)
            initialInnerPosition = inner.localPosition;
    }

    private void OnEnable()
    {
        hasHit = false;

        if (burnable == null)
            burnable = SeaBurnableWreck.GetOrAdd(gameObject);
        if (burnable != null)
            burnable.RestorePristine();

        if (inner != null)
        {
            inner.localPosition = initialInnerPosition;
            inner.gameObject.SetActive(true);
        }

        if (box != null)
            box.SetActive(true);

        if (pickupCollider != null)
            pickupCollider.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit)
            return;

        if (!other.CompareTag("Player"))
            return;

        PlaneInteraction plane = other.GetComponentInParent<PlaneInteraction>();
        if (plane == null)
            plane = other.GetComponent<PlaneInteraction>();
        if (plane == null)
            return;

        hasHit = true;

        plane.HitObstacle();

        // Disable ONLY the collider so the player never double-hits — KEEP the object visible & burning!
        if (pickupCollider != null)
            pickupCollider.enabled = false;

        bool isIslandHazard = gameObject.name.Contains("Island");
        if (burnable == null)
            burnable = SeaBurnableWreck.GetOrAdd(gameObject);

        if (burnable != null)
        {
            burnable.IgniteAndChar(
                bigExplosion: false,
                largeFlames: isIslandHazard,
                fireScale: isIslandHazard ? 1.35f : 0.85f,
                applyDamageTilt: !isIslandHazard);
        }
    }
}
