using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Detects thrilling close-call grazes past active sea mines or missiles without colliding.
/// Awards a brief +20% Mini-Surge speed burst, crisp Doppler whoosh audio, subtle camera impulse,
/// and a floating tactical callout so skilled steering feels deeply rewarding!
/// </summary>
public class SeaNearMissDetector : MonoBehaviour
{
    [Header("Near-Miss Thresholds")]
    [SerializeField] private float minLateralDist = 1.25f;
    [SerializeField] private float maxLateralDist = 3.45f;
    [SerializeField] private float triggerBehindMinZ = 0.35f;
    [SerializeField] private float triggerBehindMaxZ = 4.40f;
    [SerializeField] private float cooldownSeconds = 1.60f;
    [SerializeField] private float surgeBonus = 0.20f;
    [SerializeField] private float surgeDuration = 0.90f;

    private PlaneInteraction planeInteraction;
    private WorldMovementManager worldMovement;
    private PlaneCameraController cameraController;

    private Obstacle[] cachedObstacles = System.Array.Empty<Obstacle>();
    private Missile[] cachedMissiles = System.Array.Empty<Missile>();
    private float nextScanTime;
    private float nextTriggerAllowedTime;
    private readonly HashSet<int> awardedIds = new HashSet<int>();

    public static SeaNearMissDetector AttachTo(PlaneController controller)
    {
        if (controller == null) return null;
        SeaNearMissDetector existing = controller.GetComponent<SeaNearMissDetector>();
        if (existing != null) return existing;
        return controller.gameObject.AddComponent<SeaNearMissDetector>();
    }

    private void Awake()
    {
        planeInteraction = GetComponent<PlaneInteraction>();
        worldMovement = FindFirstObjectByType<WorldMovementManager>();
        cameraController = FindFirstObjectByType<PlaneCameraController>();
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
        awardedIds.Clear();
        nextTriggerAllowedTime = Time.time + 1.2f;
        nextScanTime = 0f;
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + 0.45f;
            cachedObstacles = FindObjectsByType<Obstacle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            cachedMissiles = FindObjectsByType<Missile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        if (planeInteraction != null && planeInteraction.IsInvulnerable)
            return;

        Vector3 playerPos = transform.position;
        bool canAwardNow = Time.time >= nextTriggerAllowedTime;

        CheckList(cachedObstacles, playerPos, ref canAwardNow);
        CheckList(cachedMissiles, playerPos, ref canAwardNow);
    }

    private void CheckList<T>(T[] items, Vector3 playerPos, ref bool canAwardNow) where T : Component
    {
        if (items == null) return;

        for (int i = 0; i < items.Length; i++)
        {
            T item = items[i];
            if (item == null || !item.gameObject.activeInHierarchy)
                continue;

            int id = item.GetInstanceID();
            Vector3 p = item.transform.position;
            float dz = playerPos.z - p.z; // Positive once obstacle has just passed behind the bow

            // Recycled far ahead again -> clear from awarded set so it can count on future chunks
            if (dz < -14f)
            {
                awardedIds.Remove(id);
                continue;
            }

            if (!canAwardNow || awardedIds.Contains(id))
                continue;

            if (dz < triggerBehindMinZ || dz > triggerBehindMaxZ)
                continue;

            float dx = Mathf.Abs(p.x - playerPos.x);
            if (dx >= minLateralDist && dx <= maxLateralDist)
            {
                awardedIds.Add(id);
                canAwardNow = false;
                TriggerNearMissReward();
            }
        }
    }

    private void TriggerNearMissReward()
    {
        nextTriggerAllowedTime = Time.time + cooldownSeconds;

        if (worldMovement == null)
            worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (cameraController == null)
            cameraController = FindFirstObjectByType<PlaneCameraController>();

        if (worldMovement != null)
            worldMovement.TriggerNearMissSurge(surgeBonus, surgeDuration);

        if (cameraController != null)
            cameraController.AddImpulseShake(0.08f, 0.14f);

        SeaDynamicAudioController.PlayNearMiss();
        SeaCombatHUDFeedback.ShowFloatingToast("عبور نزدیک!  +سرعت", new Color(0.32f, 0.96f, 1.0f, 1f));
    }
}
