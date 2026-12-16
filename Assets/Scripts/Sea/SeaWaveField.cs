using UnityEngine;

/// <summary>
/// Deterministic multi-harmonic Gerstner-inspired sea surface simulator shared by
/// player vessels, floating obstacles, pickups, and water visuals.
/// </summary>
public class SeaWaveField : MonoBehaviour
{
    public static SeaWaveField Instance { get; private set; }

    [Header("Sea Surface")]
    [SerializeField] private float seaLevel = -3f;

    [Header("Primary Swell")]
    [SerializeField] private float swellAmplitude = 0.24f;
    [SerializeField] private float swellFrequencyZ = 0.16f;
    [SerializeField] private float swellFrequencyX = 0.08f;
    [SerializeField] private float swellSpeed = 1.9f;

    [Header("Secondary Cross Wave")]
    [SerializeField] private float crossAmplitude = 0.11f;
    [SerializeField] private float crossFrequencyZ = 0.34f;
    [SerializeField] private float crossFrequencyX = 0.28f;
    [SerializeField] private float crossSpeed = 2.7f;

    [Header("Surface Chop")]
    [SerializeField] private float chopAmplitude = 0.055f;
    [SerializeField] private float chopFrequencyZ = 0.72f;
    [SerializeField] private float chopFrequencyX = 0.55f;
    [SerializeField] private float chopSpeed = 4.6f;

    [Header("World Travel Coupling")]
    [SerializeField] private WorldMovementManager worldMovement;
    [SerializeField] private float travelScrollScale = 0.45f;

    private float scrolledDistance;

    public static float SeaLevel => Instance != null ? Instance.seaLevel : -3f;
    public static float ScrolledDistance => Instance != null ? Instance.scrolledDistance : 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (worldMovement == null)
            worldMovement = FindFirstObjectByType<WorldMovementManager>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        float speed = 3.5f;
        if (worldMovement != null && worldMovement.IsMovementEnabled)
        {
            speed = Mathf.Max(speed, worldMovement.WorldSpeed);
        }

        scrolledDistance += speed * travelScrollScale * Time.deltaTime;
    }

    public static float SampleHeight(float worldX, float worldZ)
    {
        return SampleHeight(worldX, worldZ, Time.time);
    }

    public static float SampleHeight(float worldX, float worldZ, float time)
    {
        if (Instance != null)
            return Instance.EvaluateHeight(worldX, worldZ, time);

        float z = worldZ + time * 4f;
        float w1 = Mathf.Sin(z * 0.16f + worldX * 0.08f + time * 1.9f) * 0.22f;
        float w2 = Mathf.Sin(z * 0.34f - worldX * 0.28f + time * 2.7f) * 0.10f;
        float w3 = Mathf.Sin(z * 0.72f + worldX * 0.55f - time * 4.6f) * 0.05f;
        return -3f + w1 + w2 + w3;
    }

    public float EvaluateHeight(float worldX, float worldZ, float time)
    {
        float effectiveZ = worldZ + scrolledDistance;

        float swell = Mathf.Sin(effectiveZ * swellFrequencyZ + worldX * swellFrequencyX + time * swellSpeed) * swellAmplitude;
        float cross = Mathf.Sin(effectiveZ * crossFrequencyZ - worldX * crossFrequencyX + time * crossSpeed) * crossAmplitude;
        float chop = Mathf.Sin(effectiveZ * chopFrequencyZ + worldX * chopFrequencyX - time * chopSpeed) * chopAmplitude;

        return seaLevel + swell + cross + chop;
    }

    /// <summary>
    /// Samples wave height at 4 hull points (bow, stern, port, starboard) and returns
    /// average height, pitch slope in degrees, and roll slope in degrees.
    /// </summary>
    public static void SampleHullSurface(
        float centerX,
        float centerZ,
        float halfLength,
        float halfBeam,
        out float avgHeight,
        out float wavePitchDeg,
        out float waveRollDeg)
    {
        float t = Time.time;
        float bowH = SampleHeight(centerX, centerZ + halfLength, t);
        float sternH = SampleHeight(centerX, centerZ - halfLength, t);
        float portH = SampleHeight(centerX - halfBeam, centerZ, t);
        float starboardH = SampleHeight(centerX + halfBeam, centerZ, t);

        avgHeight = (bowH + sternH + portH + starboardH) * 0.25f;

        // Positive pitch in Unity tilts nose DOWN; if bow is higher than stern, nose tilts UP (negative X rotation)
        float pitchSlope = (sternH - bowH) / Mathf.Max(0.25f, halfLength * 2f);
        wavePitchDeg = Mathf.Atan(pitchSlope) * Mathf.Rad2Deg;

        // Positive roll in Unity tilts port DOWN / starboard UP
        float rollSlope = (starboardH - portH) / Mathf.Max(0.25f, halfBeam * 2f);
        waveRollDeg = Mathf.Atan(rollSlope) * Mathf.Rad2Deg;
    }
}
