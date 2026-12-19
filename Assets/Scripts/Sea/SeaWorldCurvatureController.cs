using UnityEngine;

/// <summary>
/// Drives a true distance-baked spatial curve for the sea strait using a tangent-frame
/// projection in URP_CurvedSeaLit.shader.
///
/// Unlike naive time-varying curved-world shaders (which visibly wag the horizon left/right
/// in real time), every island, buoy, cliff, and water tile is locked to a fixed 3D curve X(s)
/// baked to its travel coordinate s = travelDistance + dz. As the vessel sails forward, the
/// entire world rotates as a rigid body at an imperceptible <= ~1 deg/s turn rate, letting the
/// player naturally see upcoming S-bends approach from the horizon and smoothly glide through them.
/// </summary>
public class SeaWorldCurvatureController : MonoBehaviour
{
    public static SeaWorldCurvatureController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private WorldMovementManager worldMovement;

    [Header("Distance-Baked Spatial Strait Curve")]
    [Tooltip("Lateral amplitude (m) of the grand S-curve along the mission. 13.5m gives ~30m visible horizon bend at <= 1 deg/s turn rate.")]
    [SerializeField] private float curveAmplitude = 13.5f;

    [Tooltip("Straight launch stretch (m) before the spatial curve eases in with C2 continuity.")]
    [SerializeField] private float curveStartS = 45f;

    [Tooltip("Total distance (m) spanned by the sweeping S-curve before straightening naturally into the final target approach.")]
    [SerializeField] private float curveLength = 720f;

    [Tooltip("Number of half-cycles across the strait (2.0 = one sweeping right bend followed by one sweeping left bend).")]
    [SerializeField] private float halfCycles = 2.0f;

    [Tooltip("Randomize initial curve direction (+1 right-first / -1 left-first) when the scene loads.")]
    [SerializeField] private bool randomizeDirection = true;

    private static readonly int WorldCurveGeoId = Shader.PropertyToID("_WorldCurveGeo");
    private static readonly int WorldCurveShapeId = Shader.PropertyToID("_WorldCurveShape");
    private static readonly int VesselWakeDataId = Shader.PropertyToID("_VesselWakeData");

    private const float ReferenceMaxCurvature = 0.0016f;

    public float TravelDistance { get; private set; }
    public float CurrentCurvature { get; private set; }
    public float CurrentHeadingDeg { get; private set; }
    public float NormalizedCurve => Mathf.Clamp(CurrentCurvature / ReferenceMaxCurvature, -1f, 1f);

    private float signedAmplitude;
    private float invCurveLength;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        InitializeCourseCurve();
    }

    private void OnDisable()
    {
        ClearGlobalShaderValues();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        ClearGlobalShaderValues();
    }

    private void InitializeCourseCurve()
    {
        TravelDistance = 0f;
        float dirSign = (!randomizeDirection || Random.value > 0.5f) ? 1f : -1f;
        signedAmplitude = Mathf.Abs(curveAmplitude) * dirSign;
        invCurveLength = curveLength > 10f ? (1f / curveLength) : 0f;

        PushGlobals();
    }

    private void Update()
    {
        // Synchronized 1:1 with ChunkManager.MoveChunks() so every object's world coordinate
        // s = TravelDistance + (posWS.z - originZ) remains 100% invariant across frames!
        if (worldMovement != null && worldMovement.IsMovementEnabled)
        {
            TravelDistance += worldMovement.WorldSpeed * Time.deltaTime;
        }
    }

    private void LateUpdate()
    {
        PushGlobals();
    }

    private float EvalPathX(float s)
    {
        if (invCurveLength <= 0f) return 0f;
        float u = (s - curveStartS) * invCurveLength;
        if (u <= 0f || u >= 1f) return 0f;

        float env = Mathf.Sin(Mathf.PI * u);
        return signedAmplitude * (env * env) * Mathf.Sin(halfCycles * Mathf.PI * u);
    }

    private float EvalPathSlope(float s)
    {
        if (invCurveLength <= 0f) return 0f;
        float u = (s - curveStartS) * invCurveLength;
        if (u <= 0f || u >= 1f) return 0f;

        float a = Mathf.PI * u;
        float b = halfCycles * a;
        float sinA = Mathf.Sin(a);
        float cosA = Mathf.Cos(a);
        float sinB = Mathf.Sin(b);
        float cosB = Mathf.Cos(b);

        float dXdu = signedAmplitude * Mathf.PI * sinA * (2f * cosA * sinB + halfCycles * sinA * cosB);
        return dXdu * invCurveLength;
    }

    private float EvalPathCurvature(float s)
    {
        const float eps = 0.25f;
        return (EvalPathSlope(s + eps) - EvalPathSlope(s - eps)) / (2f * eps);
    }

    private void PushGlobals()
    {
        float originZ = player != null ? player.position.z : -174.4f;
        float playerX = player != null ? player.position.x : 0f;
        float pathX0 = EvalPathX(TravelDistance);
        float slope0 = EvalPathSlope(TravelDistance);
        CurrentCurvature = EvalPathCurvature(TravelDistance);
        CurrentHeadingDeg = Mathf.Atan(slope0) * Mathf.Rad2Deg;

        float wakeSpeedNorm = 0.22f; // Subtle idle engine wash at start menu
        if (worldMovement != null && worldMovement.IsMovementEnabled)
        {
            wakeSpeedNorm = Mathf.Clamp(worldMovement.WorldSpeed / 12f, 0.65f, 1.85f);
        }
        float halfBeam = VesselSelectionManager.SelectedVessel == VesselType.USV ? 0.92f : 0.78f;

        Shader.SetGlobalVector(WorldCurveGeoId, new Vector4(TravelDistance, pathX0, slope0, originZ));
        Shader.SetGlobalVector(WorldCurveShapeId, new Vector4(signedAmplitude, curveStartS, invCurveLength, halfCycles));
        Shader.SetGlobalVector(VesselWakeDataId, new Vector4(playerX, originZ, wakeSpeedNorm, halfBeam));
    }

    public static void ClearGlobalShaderValues()
    {
        Shader.SetGlobalVector(WorldCurveGeoId, Vector4.zero);
        Shader.SetGlobalVector(WorldCurveShapeId, Vector4.zero);
        Shader.SetGlobalVector(VesselWakeDataId, Vector4.zero);
    }
}
