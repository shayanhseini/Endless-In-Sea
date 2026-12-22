using UnityEngine;

/// <summary>
/// Broadside Oil Tanker Final Target:
/// Triggers a clean non-collision Standoff Rocket-Salvo Victory automatically as soon as
/// the player vessel enters firing range (~54m ahead of the tanker center, ~35m clear of the hull).
/// The player vessel NEVER collides or crashes into the Oil Tanker!
/// </summary>
public class FinallTarget : MonoBehaviour
{
    public static Transform ActiveTargetTransform { get; private set; }

    [Header("Standoff Missile Strike Range")]
    [Tooltip("Forward distance (meters from tanker center) at which the player vessel automatically launches its moving rocket salvo.")]
    [SerializeField] private float standoffFireDistance = 120f;

    [Tooltip("Minimum forward distance safety bound so the salvo triggers well ahead of the tanker hull.")]
    [SerializeField] private float minFireDistance = 16f;

    [Tooltip("Max lateral offset from tanker center allowed for automatic lock-on & salvo launch.")]
    [SerializeField] private float maxLateralOffset = 18.0f;

    private Collider pickupCollider;
    private GameManager gameManager;
    private Transform cachedPlayer;
    private bool strikeTriggered;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        ActiveTargetTransform = transform;
        strikeTriggered = false;
        if (pickupCollider != null)
            pickupCollider.enabled = true;
    }

    private void OnDisable()
    {
        if (ActiveTargetTransform == transform)
            ActiveTargetTransform = null;
    }

    private void Update()
    {
        if (strikeTriggered)
            return;

        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsEndingSequence)
            return;

        if (cachedPlayer == null)
        {
            PlaneController pc = FindFirstObjectByType<PlaneController>();
            if (pc != null) cachedPlayer = pc.transform;
        }
        if (cachedPlayer == null)
            return;

        float dz = transform.position.z - cachedPlayer.position.z;
        float dx = Mathf.Abs(transform.position.x - cachedPlayer.position.x);

        if (dz <= standoffFireDistance && dz >= minFireDistance && dx <= maxLateralOffset)
        {
            TriggerCleanRocketStrike(cachedPlayer);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (strikeTriggered || !other.CompareTag("Player"))
            return;

        // Fail-safe: even if player ever reaches trigger edge, launch rocket salvo instead of kamikaze crash!
        Transform playerRoot = other.transform.root;
        PlaneController pc = other.GetComponentInParent<PlaneController>();
        if (pc != null) playerRoot = pc.transform;
        TriggerCleanRocketStrike(playerRoot);
    }

    private void TriggerCleanRocketStrike(Transform playerTransform)
    {
        if (strikeTriggered || playerTransform == null)
            return;

        strikeTriggered = true;
        if (pickupCollider != null)
            pickupCollider.enabled = false;

        SeaRocketStrikeController.EnsureInstance().TriggerVictorySalvo(playerTransform, transform);
    }
}
