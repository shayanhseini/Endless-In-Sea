using UnityEngine;

/// <summary>
/// Floating airborne Red Bomb Balloon hazard (Balloon_Red + Bomb_Box from the 3D Shahed project).
/// Moves organically through the Stage 2 Shahed-136 flight corridor with gentle vertical bobbing,
/// subtle wind sway, and optional slow horizontal patrol drift.
/// Uses an accurate vertical-ellipsoid hitbox covering both the red balloon envelope and hanging bomb box.
/// </summary>
public class AerialBalloonObstacle : MonoBehaviour
{
    [SerializeField] private float bobAmplitude = 0.55f;
    [SerializeField] private float bobSpeed = 1.45f;
    [SerializeField] private float swayAngleDeg = 5.0f;
    [SerializeField] private float horizontalHitRadius = 1.35f;
    [SerializeField] private float verticalHitHalfHeight = 1.95f;

    private float baseX;
    private float baseY;
    private float phase;
    private float driftAmp;
    private float driftSpeed;
    private bool consumed;

    public bool IsConsumed => consumed;

    public void Configure(
        Vector3 worldPos,
        float uniformScale,
        float lateralDriftAmp = 0f,
        float lateralDriftSpeed = 0.75f)
    {
        transform.position = worldPos;
        transform.localScale = Vector3.one * uniformScale;
        baseX = worldPos.x;
        baseY = worldPos.y;
        driftAmp = lateralDriftAmp;
        driftSpeed = lateralDriftSpeed;
        horizontalHitRadius = 1.65f * uniformScale;
        verticalHitHalfHeight = 3.15f * uniformScale;
        phase = Random.Range(0f, Mathf.PI * 2f);
        consumed = false;
        gameObject.SetActive(true);
    }

    public void StepScroll(float worldSpeed, float dt)
    {
        if (consumed) return;

        Vector3 p = transform.position;
        p.z -= worldSpeed * dt;
        p.y = baseY + Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude;
        if (driftAmp > 0.01f)
            p.x = Mathf.Clamp(baseX + Mathf.Sin(Time.time * driftSpeed + phase * 1.3f) * driftAmp, -9.2f, 9.2f);
        transform.position = p;

        float sway = Mathf.Sin(Time.time * (bobSpeed * 0.70f) + phase) * swayAngleDeg;
        float yaw = Mathf.Cos(Time.time * 0.42f + phase) * 16f;
        transform.rotation = Quaternion.Euler(sway * 0.45f, yaw, sway);
    }

    /// <summary>
    /// Accurate 3D ellipsoid collision check covering both the upper Red Balloon and hanging Bomb Box.
    /// </summary>
    public bool CheckHit(Vector3 dronePos)
    {
        if (consumed) return false;
        Vector3 d = dronePos - transform.position;
        float rx = horizontalHitRadius + 0.72f;
        float ry = verticalHitHalfHeight + 0.42f;
        float rz = horizontalHitRadius + 0.92f;
        float normSq = (d.x * d.x) / (rx * rx) + (d.y * d.y) / (ry * ry) + (d.z * d.z) / (rz * rz);
        return normSq <= 1.0f;
    }

    public void MarkConsumed()
    {
        consumed = true;
        gameObject.SetActive(false);
    }
}
