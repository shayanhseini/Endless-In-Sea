using UnityEngine;

/// <summary>
/// Final Enemy Warship / Carrier target at the end of the Strait of Hormuz.
/// On victory ram, keeps the warship visible in the water, chars its hull & deck,
/// tilts it like a burning torpedoed vessel, and erupts with Unity Particle Pack
/// BigExplosion + multiple LargeFlames & Smoke plumes!
/// </summary>
public class FinallTarget : MonoBehaviour
{
    public static Transform ActiveTargetTransform { get; private set; }

    private Collider pickupCollider;
    private SeaBurnableWreck burnable;
    private bool hasBeenStruck;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        burnable = SeaBurnableWreck.GetOrAdd(gameObject);
    }

    private void OnEnable()
    {
        hasBeenStruck = false;
        ActiveTargetTransform = transform;

        if (burnable == null)
            burnable = SeaBurnableWreck.GetOrAdd(gameObject);
        if (burnable != null)
            burnable.RestorePristine();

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
        if (hasBeenStruck)
            return;

        if (!other.CompareTag("Player"))
            return;

        PlaneInteraction plane = other.GetComponentInParent<PlaneInteraction>();
        if (plane == null)
            plane = other.GetComponent<PlaneInteraction>();
        if (plane == null)
            return;

        hasBeenStruck = true;
        if (pickupCollider != null)
            pickupCollider.enabled = false;

        // Keep the Enemy Warship visible, charred, listing, and engulfed in Unity Particle Pack flames & smoke!
        if (burnable == null)
            burnable = SeaBurnableWreck.GetOrAdd(gameObject);

        if (burnable != null)
        {
            Vector3[] deckFireOffsets = new Vector3[]
            {
                new Vector3(0f, 1.6f, 2.2f),
                new Vector3(0.4f, 1.4f, -2.0f),
                new Vector3(-0.5f, 1.8f, 0.3f)
            };

            burnable.IgniteAndChar(
                bigExplosion: true,
                largeFlames: true,
                fireScale: 1.95f,
                applyDamageTilt: true,
                extraFireOffsets: deckFireOffsets);
        }

        plane.HitObstacle(true);
    }
}
