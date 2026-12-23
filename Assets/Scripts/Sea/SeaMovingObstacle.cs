using UnityEngine;

/// <summary>
/// Turns a standard sea mine inside a strait chunk into a lateral patrolling mine
/// on Normal/Hard difficulties with smooth hydrodynamic wave roll (no floating beacon orb).
/// Resets cleanly to its pristine local position whenever recycled.
/// </summary>
public class SeaMovingObstacle : MonoBehaviour
{
    private bool hasPristinePos;
    private Vector3 pristineLocalPos;
    private Quaternion pristineLocalRot;

    private bool isPatrolling;
    private float patrolCenterX;
    private float patrolAmplitude;
    private float patrolSpeed;
    private float patrolPhase;

    private void Awake()
    {
        CapturePristineTransform();

        // Ensure no legacy floating blinking beacon orb exists on any mine
        Transform legacyBeacon = transform.Find("PatrolMineBeacon");
        if (legacyBeacon != null)
            Destroy(legacyBeacon.gameObject);
    }

    private void CapturePristineTransform()
    {
        if (hasPristinePos) return;
        pristineLocalPos = transform.localPosition;
        pristineLocalRot = transform.localRotation;
        hasPristinePos = true;
    }

    public void ConfigurePatrol(bool enablePatrol, float amplitude = 3.4f, float speed = 1.9f, float phase = 0f)
    {
        CapturePristineTransform();

        transform.localPosition = pristineLocalPos;
        transform.localRotation = pristineLocalRot;

        isPatrolling = enablePatrol;
        if (!enablePatrol)
            return;

        // Clamp patrol sweep cleanly inside the navigable corridor [-8.4, 8.4]
        const float minX = -8.4f;
        const float maxX = 8.4f;
        float clampedCenter = Mathf.Clamp(pristineLocalPos.x, minX + 2.2f, maxX - 2.2f);
        float maxSafeAmp = Mathf.Min(clampedCenter - minX, maxX - clampedCenter);

        patrolCenterX = clampedCenter;
        patrolAmplitude = Mathf.Clamp(amplitude, 1.8f, Mathf.Max(1.8f, maxSafeAmp));
        patrolSpeed = Mathf.Clamp(speed, 1.2f, 2.8f);
        patrolPhase = phase;
    }

    public void ResetToStatic()
    {
        ConfigurePatrol(false);
    }

    private void Update()
    {
        if (!isPatrolling)
            return;

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;

        float angle = Time.time * patrolSpeed + patrolPhase;
        float offsetX = Mathf.Sin(angle) * patrolAmplitude;
        float velX = Mathf.Cos(angle) * patrolAmplitude * patrolSpeed;

        Vector3 lp = pristineLocalPos;
        lp.x = patrolCenterX + offsetX;
        transform.localPosition = lp;

        // Subtle hydrodynamic roll into lateral drift direction
        float rollZ = Mathf.Clamp(-velX * 1.8f, -12f, 12f);
        transform.localRotation = pristineLocalRot * Quaternion.Euler(0f, 0f, rollZ);
    }

    private void OnDisable()
    {
        if (hasPristinePos)
        {
            transform.localPosition = pristineLocalPos;
            transform.localRotation = pristineLocalRot;
        }
    }
}
