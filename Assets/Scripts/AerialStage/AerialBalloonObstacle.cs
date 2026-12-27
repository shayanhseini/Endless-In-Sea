using UnityEngine;

/// <summary>
/// Floating airborne barrage balloon hazard (Blue / Red optimized models from the 3D Shahed project).
/// Moves cleanly through the Stage 2 Shahed-136 flight corridor with gentle sinusoidal air bobbing
/// and mild wind sway, triggering ShahedStageManager collision handling on impact.
/// </summary>
public class AerialBalloonObstacle : MonoBehaviour
{
    [SerializeField] private float bobAmplitude = 0.55f;
    [SerializeField] private float bobSpeed = 1.6f;
    [SerializeField] private float swayAngleDeg = 5.5f;
    [SerializeField] private float hitRadius = 1.65f;

    private float baseY;
    private float phase;
    private bool consumed;

    public float HitRadius => hitRadius;
    public bool IsConsumed => consumed;

    public void Configure(Vector3 worldPos, float uniformScale, float customHitRadius = 1.65f)
    {
        transform.position = worldPos;
        transform.localScale = Vector3.one * uniformScale;
        baseY = worldPos.y;
        hitRadius = customHitRadius;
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
        transform.position = p;

        float sway = Mathf.Sin(Time.time * (bobSpeed * 0.72f) + phase) * swayAngleDeg;
        float yaw = Mathf.Cos(Time.time * 0.45f + phase) * 18f;
        transform.rotation = Quaternion.Euler(sway * 0.5f, yaw, sway);
    }

    public void MarkConsumed()
    {
        consumed = true;
        gameObject.SetActive(false);
    }
}
