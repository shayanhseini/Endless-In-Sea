using UnityEngine;

/// <summary>
/// Deterministic multi-harmonic sea surface simulator synchronized 1:1 with
/// URP_CurvedPersianGulfWater.shader's vertex displacement so player vessels,
/// mines, and pickups ALWAYS ride cleanly on top of the exact rendered waves.
/// </summary>
public class SeaWaveField : MonoBehaviour
{
    public static SeaWaveField Instance { get; private set; }

    [Header("Sea Surface")]
    [SerializeField] private float seaLevel = -3f;

    [Header("Shader-Synced Swell Parameters (Matches URP_CurvedPersianGulfWater.shader)")]
    [SerializeField] private float waveSpeed = 1.0f;
    [SerializeField] private float waveSwellScale = 1.0f;

    [Header("World Travel Coupling")]
    [SerializeField] private WorldMovementManager worldMovement;

    private Transform cachedPlayer;
    private float fallbackTravelDistance;

    public static float SeaLevel => Instance != null ? Instance.seaLevel : -3f;
    public static float ScrolledDistance =>
        SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.TravelDistance
            : (Instance != null ? Instance.fallbackTravelDistance : 0f);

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

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) cachedPlayer = p.transform;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (SeaWorldCurvatureController.Instance != null)
        {
            fallbackTravelDistance = SeaWorldCurvatureController.Instance.TravelDistance;
            return;
        }

        if (worldMovement != null && worldMovement.IsMovementEnabled)
            fallbackTravelDistance += worldMovement.WorldSpeed * Time.deltaTime;
    }

    public static float SampleHeight(float worldX, float worldZ)
    {
        return SampleHeight(worldX, worldZ, Time.time);
    }

    public static float SampleHeight(float worldX, float worldZ, float time)
    {
        if (Instance != null)
            return Instance.EvaluateHeight(worldX, worldZ, time);

        return EvaluateShaderMatchedHeight(-3f, worldX, worldZ, -174.4f, 0f, time, 1f, 1f);
    }

    public float EvaluateHeight(float worldX, float worldZ, float time)
    {
        float originZ = cachedPlayer != null ? cachedPlayer.position.z : -174.4f;
        float travel = SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.TravelDistance
            : fallbackTravelDistance;

        return EvaluateShaderMatchedHeight(
            seaLevel,
            worldX,
            worldZ,
            originZ,
            travel,
            time,
            waveSpeed,
            waveSwellScale
        );
    }

    /// <summary>
    /// Exact C# mirror of URP_CurvedPersianGulfWater.shader vert() swell math:
    ///   - Storm Mode active: 5-band Storm-Run sharpened-crest swell (cos(a) + 0.14 * (2*cos^2(a) - 1))
    ///   - Classic Daytime: 3-sine Persian Gulf swell
    /// </summary>
    private static float EvaluateShaderMatchedHeight(
        float baseSeaLevel,
        float origX,
        float origZ,
        float originZ,
        float travelDistance,
        float time,
        float speed,
        float scale)
    {
        float dz = origZ - originZ;
        float sCoord = travelDistance + dz;
        float dzAhead = Mathf.Max(0f, dz);

        if (StormRunAtmosphereController.IsStormActive)
        {
            float st = StormRunAtmosphereController.StormTime;
            float w = 0f;

            w += 0.24f * EvalSharpWave(0.0391f * origX + 0.1221f * sCoord - 1.121f * st + 0.58f);
            w += 0.145f * EvalSharpWave(-0.0896f * origX + 0.1679f * sCoord - 1.366f * st + 1.32f);
            w += 0.125f * EvalSharpWave(0.0564f * origX + 0.0697f * sCoord - 0.938f * st - 0.67f);
            w += 0.085f * EvalSharpWave(-0.0408f * origX + 0.2701f * sCoord - 1.637f * st + 1.17f);
            w += 0.048f * EvalSharpWave(0.327f * origX + 0.261f * sCoord - 2.027f * st - 0.56f);

            float stormAtten = Mathf.Clamp01(1f - dzAhead / 340f);
            return baseSeaLevel + w * stormAtten * scale;
        }

        float t = time * speed;

        float sw1 = Mathf.Sin(sCoord * 0.13f + origX * 0.055f + t * 1.45f);
        float sw2 = Mathf.Sin(sCoord * 0.24f - origX * 0.165f + t * 1.95f);
        float sw3 = Mathf.Sin(origX * 0.21f + sCoord * 0.09f - t * 1.25f);

        float rawSwell = sw1 * 0.11f + sw2 * 0.055f + sw3 * 0.035f;
        float distAtten = Mathf.Clamp01(1f - dzAhead / 260f);

        return baseSeaLevel + rawSwell * distAtten * scale;
    }

    private static float EvalSharpWave(float phase)
    {
        float s = Mathf.Cos(phase);
        return s + 0.14f * (2f * s * s - 1f);
    }

    /// <summary>
    /// Samples wave height at 5 hull points (center, bow, stern, port, starboard) and returns
    /// buoyant support height, pitch slope in degrees, and roll slope in degrees.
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
        float centerH = SampleHeight(centerX, centerZ, t);
        float bowH = SampleHeight(centerX, centerZ + halfLength, t);
        float sternH = SampleHeight(centerX, centerZ - halfLength, t);
        float portH = SampleHeight(centerX - halfBeam, centerZ, t);
        float starboardH = SampleHeight(centerX + halfBeam, centerZ, t);

        float fourPointAvg = (bowH + sternH + portH + starboardH) * 0.25f;
        // Bias slightly toward whichever is higher (center crest vs hull average) so crests never swallow the hull
        avgHeight = Mathf.Lerp(fourPointAvg, Mathf.Max(centerH, fourPointAvg), 0.45f);

        // Positive pitch in Unity tilts nose DOWN; if bow is higher than stern, nose tilts UP (negative X rotation)
        float pitchSlope = (sternH - bowH) / Mathf.Max(0.35f, halfLength * 2f);
        wavePitchDeg = Mathf.Clamp(Mathf.Atan(pitchSlope) * Mathf.Rad2Deg, -8f, 8f);

        // Positive roll in Unity tilts port DOWN / starboard UP
        float rollSlope = (starboardH - portH) / Mathf.Max(0.35f, halfBeam * 2f);
        waveRollDeg = Mathf.Clamp(Mathf.Atan(rollSlope) * Mathf.Rad2Deg, -8f, 8f);
    }
}
