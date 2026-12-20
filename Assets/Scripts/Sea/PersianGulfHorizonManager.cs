using UnityEngine;

/// <summary>
/// Keeps the iconic distant Persian Gulf & Strait of Hormuz horizon landmarks
/// (Qeshm, Kish, Hormuz, Larak/Hengam islands, Hormozgan mountain backdrop, and distant tankers)
/// anchored cleanly to the player's voyage with authentic slow nautical parallax and rigid heading
/// alignment matching SeaWorldCurvatureController.
/// </summary>
public class PersianGulfHorizonManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform islandsDriftGroup;
    [SerializeField] private Transform farBackdropGroup;

    [Header("Nautical Parallax")]
    [Tooltip("Slow parallax factor for distant Qeshm / Kish / Hormuz islands so they glide majestically past across a 65s voyage.")]
    [SerializeField] private float islandParallaxFactor = 0.22f;

    [Tooltip("Ultra-slow parallax factor for the distant Hormozgan/Zagros coastal mountain range on the horizon.")]
    [SerializeField] private float backdropParallaxFactor = 0.04f;

    [Tooltip("Matches heading rotation of the curved strait so distant islands rotate rigidly as your vessel sweeps through turns.")]
    [SerializeField] private float headingRotationScale = 1.0f;

    private Vector3 initialIslandsLocalPos;
    private Vector3 initialBackdropLocalPos;
    private float seaLevelY = -3f;
    private Material horizonWaterMat;

    private void Awake()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        seaLevelY = SeaWaveField.SeaLevel;

        if (islandsDriftGroup != null)
            initialIslandsLocalPos = islandsDriftGroup.localPosition;
        if (farBackdropGroup != null)
            initialBackdropLocalPos = farBackdropGroup.localPosition;

        EnsureInfiniteOceanHorizon();
        ExtendCameraFarView();
    }

    private void OnDestroy()
    {
        if (horizonWaterMat != null)
            Destroy(horizonWaterMat);
    }

    /// <summary>
    /// Creates a seamless 4800m x 3200m ocean skirt anchored to the horizon root at y = -0.44m
    /// (strictly below near wave troughs so it NEVER z-fights, while extending the Persian Gulf ocean
    /// uninterrupted far beyond the Final Naval Carrier all the way to the sky horizon!).
    /// </summary>
    private void EnsureInfiniteOceanHorizon()
    {
        if (transform.Find("InfiniteHorizonOceanSkirt") != null)
            return;

        // Grab the active Persian Gulf ocean material from any WaterSurface in the scene
        Material sourceWaterMat = null;
        SeaSurfaceScroller scroller = FindFirstObjectByType<SeaSurfaceScroller>(FindObjectsInactive.Include);
        if (scroller != null)
        {
            Renderer sr = scroller.GetComponent<Renderer>();
            if (sr != null) sourceWaterMat = sr.sharedMaterial;
        }
        if (sourceWaterMat == null)
        {
            Shader s = Shader.Find("EndlessInSea/URP Curved Persian Gulf Water");
            if (s != null) sourceWaterMat = new Material(s);
        }
        if (sourceWaterMat == null) return;

        horizonWaterMat = new Material(sourceWaterMat);
        horizonWaterMat.name = "PG_InfiniteHorizonWater_Runtime";
        horizonWaterMat.SetFloat("_CurvatureScale", 0f);
        horizonWaterMat.SetFloat("_WaveSwellScale", 0f);
        horizonWaterMat.SetFloat("_WakeEnabled", 0f);
        horizonWaterMat.SetFloat("_LaneHaloEnabled", 0f);

        GameObject skirt = GameObject.CreatePrimitive(PrimitiveType.Plane);
        skirt.name = "InfiniteHorizonOceanSkirt";
        skirt.transform.SetParent(transform, false);
        // Plane default size is 10x10 -> scale (480, 1, 320) = 4800m wide x 3200m deep, centered 1100m ahead (-500..+2700m)
        skirt.transform.localPosition = new Vector3(0f, -0.44f, 1100f);
        skirt.transform.localRotation = Quaternion.identity;
        skirt.transform.localScale = new Vector3(480f, 1f, 320f);

        Collider col = skirt.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = skirt.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = horizonWaterMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }

    /// <summary>
    /// Ensures the camera far clip plane and linear horizon haze stretch far enough so the distant sea
    /// merges smoothly into the sunlit horizon sky instead of cutting off sharply behind the target ship.
    /// </summary>
    private void ExtendCameraFarView()
    {
        const float targetFar = 2800f;
        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            if (cam.farClipPlane < targetFar)
                cam.farClipPlane = targetFar;

            // Also update CameraDistanceCulling if attached on the camera
            MonoBehaviour[] comps = cam.GetComponents<MonoBehaviour>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i].GetType().Name == "CameraDistanceCulling")
                {
                    var field = comps[i].GetType().GetField("renderDistance",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (field != null && field.FieldType == typeof(float))
                    {
                        float cur = (float)field.GetValue(comps[i]);
                        if (cur < targetFar)
                        {
                            field.SetValue(comps[i], targetFar);
                            // Re-apply camera culling distances immediately
                            float[] dists = new float[32];
                            for (int l = 0; l < 32; l++) dists[l] = targetFar;
                            cam.layerCullDistances = dists;
                        }
                    }
                }
            }
        }

        // Smooth Persian Gulf sunlit horizon haze (far beyond the carrier, blending sea cleanly into sky!)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.81f, 0.92f, 1f);
        RenderSettings.fogStartDistance = 260f;
        RenderSettings.fogEndDistance = 1850f;
    }

    private void LateUpdate()
    {
        float originZ = player != null ? player.position.z : -174.4f;
        transform.position = new Vector3(0f, seaLevelY, originZ);

        float travel = 0f;
        float headingDeg = 0f;

        if (SeaWorldCurvatureController.Instance != null)
        {
            travel = SeaWorldCurvatureController.Instance.TravelDistance;
            headingDeg = SeaWorldCurvatureController.Instance.CurrentHeadingDeg;
        }

        // Rotate horizon rigidly opposite to vessel tangent heading so Qeshm/Hormuz/Kish never warp
        transform.rotation = Quaternion.Euler(0f, -headingDeg * headingRotationScale, 0f);

        if (islandsDriftGroup != null)
        {
            Vector3 p = initialIslandsLocalPos;
            p.z -= travel * islandParallaxFactor;
            islandsDriftGroup.localPosition = p;
        }

        if (farBackdropGroup != null)
        {
            Vector3 p = initialBackdropLocalPos;
            p.z -= travel * backdropParallaxFactor;
            farBackdropGroup.localPosition = p;
        }
    }
}
