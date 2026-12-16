using UnityEngine;

/// <summary>
/// Keeps sea obstacles, buoys, mines, and pickups floating realistically on the sea surface
/// with gentle wave heave and tilt, synced to SeaWaveField.
/// </summary>
public class SeaFloatingItem : MonoBehaviour
{
    [SerializeField] private float heightOffset = 0.0f;
    [SerializeField] private float heaveMultiplier = 0.85f;
    [SerializeField] private float tiltDegrees = 6f;
    [SerializeField] private float tiltSpeed = 1.8f;

    private float baseLocalY;
    private Quaternion baseLocalRotation;
    private float phase;
    private bool initialized;

    private static Transform cachedPlayer;
    private static float nextPlayerSearchTime;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        baseLocalY = transform.localPosition.y;
        baseLocalRotation = transform.localRotation;
        phase = Random.Range(0f, Mathf.PI * 2f);
        initialized = true;
    }

    private void Update()
    {
        if (cachedPlayer == null && Time.time >= nextPlayerSearchTime)
        {
            nextPlayerSearchTime = Time.time + 1f;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
                cachedPlayer = p.transform;
        }

        if (cachedPlayer != null)
        {
            float dz = transform.position.z - cachedPlayer.position.z;
            if (dz > 95f || dz < -15f)
                return;
        }

        Vector3 worldPos = transform.position;
        float waveDelta = (SeaWaveField.SampleHeight(worldPos.x, worldPos.z) - SeaWaveField.SeaLevel) * heaveMultiplier;

        Vector3 lp = transform.localPosition;
        lp.y = baseLocalY + heightOffset + waveDelta;
        transform.localPosition = lp;

        if (tiltDegrees > 0.01f)
        {
            float t = Time.time * tiltSpeed + phase;
            float rx = Mathf.Sin(t) * tiltDegrees;
            float rz = Mathf.Cos(t * 0.85f) * tiltDegrees;
            transform.localRotation = baseLocalRotation * Quaternion.Euler(rx, 0f, rz);
        }
    }
}
