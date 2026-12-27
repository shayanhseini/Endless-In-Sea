using UnityEngine;

/// <summary>
/// Airborne Shield or Speed Boost pickup floating along the Stage 2 Shahed-136 sky corridor.
/// </summary>
public class AerialStagePickup : MonoBehaviour
{
    public enum Kind { Shield, SpeedBoost }

    public Kind PickupKind { get; private set; }
    public bool IsConsumed { get; private set; }
    public float CollectRadius { get; private set; } = 2.4f;

    private float baseY;
    private float phase;

    public void Configure(Kind kind, Vector3 worldPos, float collectRadius = 2.45f)
    {
        PickupKind = kind;
        transform.position = worldPos;
        baseY = worldPos.y;
        CollectRadius = collectRadius;
        phase = Random.Range(0f, Mathf.PI * 2f);
        IsConsumed = false;
        gameObject.SetActive(true);
    }

    public void StepScroll(float worldSpeed, float dt)
    {
        if (IsConsumed) return;
        Vector3 p = transform.position;
        p.z -= worldSpeed * dt;
        p.y = baseY + Mathf.Sin(Time.time * 2.6f + phase) * 0.42f;
        transform.position = p;
        transform.Rotate(0f, 82f * dt, 0f, Space.World);
    }

    public void MarkConsumed()
    {
        IsConsumed = true;
        gameObject.SetActive(false);
    }
}
