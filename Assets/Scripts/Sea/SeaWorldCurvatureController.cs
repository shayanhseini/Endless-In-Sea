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
    [Tooltip("Lateral amplitude (m) of the scenic S-curves along the strait. Gentle 17m sweep (~10.5 deg peak bend) keeps sailing smooth and natural.")]
    [SerializeField] private float curveAmplitude = 17f;

    [Tooltip("Short launch stretch (m) before the sweeping S-curve eases in cleanly.")]
    [SerializeField] private float curveStartS = 18f;

    [Tooltip("Total distance (m) spanned by the sweeping S-curves before straightening cleanly into the final carrier bay.")]
    [SerializeField] private float curveLength = 740f;

    [Tooltip("Number of half-cycles across the strait (2.5 = gentle scenic maritime channel bends).")]
    [SerializeField] private float halfCycles = 2.5f;

    [Tooltip("Randomize initial curve direction (+1 right-first / -1 left-first) when the scene loads.")]
    [SerializeField] private bool randomizeDirection = true;

    private static readonly int WorldCurveGeoId = Shader.PropertyToID("_WorldCurveGeo");
    private static readonly int WorldCurveShapeId = Shader.PropertyToID("_WorldCurveShape");
    private static readonly int VesselWakeDataId = Shader.PropertyToID("_VesselWakeData");
    private static readonly int VesselWakeStyleId = Shader.PropertyToID("_VesselWakeStyle");

    private const float ReferenceMaxCurvature = 0.0042f;

    public float TravelDistance { get; private set; }
    public float CurrentCurvature { get; private set; }
    public float CurrentHeadingDeg { get; private set; }
    public float NormalizedCurve => Mathf.Clamp(CurrentCurvature / ReferenceMaxCurvature, -1f, 1f);

    private float signedAmplitude;
    private float invCurveLength;
    private PlaneController playerController;
    private float smoothedWakeDrift;
    private float waveSlamFoam;

    /// <summary>Called by PlaneController when hull slams into a wave for momentary stern/chine splash boost.</summary>
    public void NotifyWaveSlam(float intensity)
    {
        waveSlamFoam = Mathf.Max(waveSlamFoam, Mathf.Clamp01(intensity));
    }

    /// <summary>Called by ShahedStageManager during Stage 2 aerial flight to scroll the Persian Gulf ocean & distant islands smoothly beneath the drone.</summary>
    public void AddAerialTravelDistance(float deltaMeters)
    {
        if (deltaMeters > 0f)
            TravelDistance += deltaMeters;
    }

    /// <summary>
    /// Evaluates the exact shader-curved world position for any uncurved object (e.g. Missile / Final Carrier)
    /// so projected HUD reticles and threat diamonds align pixel-perfectly with the curved sea strait.
    /// </summary>
    public Vector3 EvaluateCurvedWorldPos(Vector3 rawPosWS)
    {
        float originZ = player != null ? player.position.z : -174.4f;
        float dz = rawPosWS.z - originZ;
        float sCoord = TravelDistance + dz;
        float pathX = EvalPathX(sCoord);
        float pathX0 = EvalPathX(TravelDistance);
        float slope0 = EvalPathSlope(TravelDistance);
        rawPosWS.x += (pathX - pathX0) - slope0 * dz;
        return rawPosWS;
    }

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
        if (player != null)
            playerController = player.GetComponent<PlaneController>();
        if (playerController == null)
            playerController = FindFirstObjectByType<PlaneController>();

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

    private static float SmoothStep01(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private float EvalPathX(float s)
    {
        if (invCurveLength <= 0f) return 0f;
        float u = (s - curveStartS) * invCurveLength;
        if (u <= 0f || u >= 1f) return 0f;

        // Plateau envelope: smooth ease-in & ease-out with full scenic curve amplitude across the strait
        float env = SmoothStep01(0f, 0.10f, u) * (1f - SmoothStep01(0.86f, 1.0f, u));
        return signedAmplitude * env * Mathf.Sin(halfCycles * Mathf.PI * u);
    }

    private float EvalPathSlope(float s)
    {
        const float eps = 0.5f;
        return (EvalPathX(s + eps) - EvalPathX(s - eps)) / (2f * eps);
    }

    private float EvalPathCurvature(float s)
    {
        const float eps = 0.75f;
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

        SeaVesselProfile profile = VesselSelectionManager.GetActiveProfile();
        bool isHeavy = profile.isHeavyHull;
        float wakeStyle = Mathf.Clamp01(profile.wakeStyleBlend);
        bool aerialActive = ShahedStageManager.Instance != null && ShahedStageManager.Instance.IsAerialStageActive;
        float wakeSpeedNorm = aerialActive ? 0f : 0.18f; // Hide boat wake during Stage 2 aerial flight
        if (!aerialActive && worldMovement != null && worldMovement.IsMovementEnabled)
        {
            wakeSpeedNorm = Mathf.Clamp(worldMovement.WorldSpeed / 12f, 0.65f, 1.85f);
        }
        float halfBeam = profile.wakeHalfBeam > 0.1f ? profile.wakeHalfBeam : (isHeavy ? 0.86f : 0.74f);

        // Smooth lateral drift for curved wake tail & decay momentary wave-slam splash
        float targetDrift = playerController != null ? playerController.CurrentLateralNormalized : 0f;
        float dt = Mathf.Max(0.001f, Time.deltaTime);
        smoothedWakeDrift = Mathf.Lerp(smoothedWakeDrift, targetDrift, 1f - Mathf.Exp(-4.5f * dt));
        waveSlamFoam = Mathf.MoveTowards(waveSlamFoam, 0f, dt * 1.8f);

        // Stern origin sits cleanly BEHIND the transom/engines (never underneath the boat cabin!)
        float sternOffset = profile.wakeSternOffset > 0.5f ? profile.wakeSternOffset : (isHeavy ? 2.50f : 2.25f);

        Shader.SetGlobalVector(WorldCurveGeoId, new Vector4(TravelDistance, pathX0, slope0, originZ));
        Shader.SetGlobalVector(WorldCurveShapeId, new Vector4(signedAmplitude, curveStartS, invCurveLength, halfCycles));
        Shader.SetGlobalVector(VesselWakeDataId, new Vector4(playerX, originZ, wakeSpeedNorm, halfBeam));
        Shader.SetGlobalVector(VesselWakeStyleId, new Vector4(wakeStyle, smoothedWakeDrift, sternOffset, waveSlamFoam));
    }

    public static void ClearGlobalShaderValues()
    {
        Shader.SetGlobalVector(WorldCurveGeoId, Vector4.zero);
        Shader.SetGlobalVector(WorldCurveShapeId, Vector4.zero);
        Shader.SetGlobalVector(VesselWakeDataId, Vector4.zero);
        Shader.SetGlobalVector(VesselWakeStyleId, Vector4.zero);
    }
}
