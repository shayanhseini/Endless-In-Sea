using UnityEngine;

/// <summary>
/// Airborne Shield Balloon (Balloon_Blue + shield_Box) or Speed Boost Carrier (Drone_Carier + Boost_Box)
/// floating along the Stage 2 Shahed-136 sky corridor.
/// Uses a generous 3D ellipsoid collection volume covering both the balloon/carrier and hanging crate!
/// </summary>
public class AerialStagePickup : MonoBehaviour
{
    public enum Kind { Shield, SpeedBoost }

    public Kind PickupKind { get; private set; }
    public bool IsConsumed { get; private set; }

    private float baseY;
    private float phase;
    private float collectRadiusXZ = 3.05f;
    private float collectHalfHeightY = 3.25f;

    public void Configure(Kind kind, Vector3 worldPos, float radiusXZ = 3.05f, float halfHeightY = 3.25f)
    {
        PickupKind = kind;
        transform.position = worldPos;
        baseY = worldPos.y;
        collectRadiusXZ = radiusXZ;
        collectHalfHeightY = halfHeightY;
        phase = Random.Range(0f, Mathf.PI * 2f);
        IsConsumed = false;
        gameObject.SetActive(true);
    }

    public void StepScroll(float worldSpeed, float dt)
    {
        if (IsConsumed) return;
        Vector3 p = transform.position;
        p.z -= worldSpeed * dt;
        p.y = baseY + Mathf.Sin(Time.time * 2.1f + phase) * 0.45f;
        transform.position = p;
        transform.Rotate(0f, 38f * dt, 0f, Space.World);
    }

    /// <summary>
    /// Generous 3D ellipsoid pickup check so flying through either the Blue Balloon or its hanging Shield/Boost Box
    /// reliably collects the power-up!
    /// </summary>
    public bool CheckCollected(Vector3 dronePos)
    {
        if (IsConsumed) return false;
        Vector3 d = dronePos - transform.position;
        float rx = collectRadiusXZ;
        float ry = collectHalfHeightY;
        float rz = collectRadiusXZ + 0.65f;
        float normSq = (d.x * d.x) / (rx * rx) + (d.y * d.y) / (ry * ry) + (d.z * d.z) / (rz * rz);
        return normSq <= 1.0f;
    }

    public void MarkConsumed()
    {
        IsConsumed = true;
        gameObject.SetActive(false);
    }
}
