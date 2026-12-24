using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Clean, Zero-Spike, Edit-and-Play-Consistent Storm-Run Visual Atmosphere Controller:
/// - Runs with [ExecuteAlways] so Scene View, Start Menu, and Gameplay render 100% identically from Frame 0!
/// - Drives the Storm-Run moody cloud skybox, deep slate-teal ocean optics, wind-slanted GPU driving rain,
///   warm golden stern/deck vessel lantern glow, and seamless Linear exponential storm mist.
/// - Strictly NO lighthouse (not native to the Persian Gulf) and NO artificial lightning/thunder!
/// </summary>
[ExecuteAlways]
public class StormRunAtmosphereController : MonoBehaviour
{
    public static StormRunAtmosphereController Instance { get; private set; }
    public static bool IsStormActive => Instance != null && Instance.stormEnabled;
    public static float StormTime => Instance != null ? Instance.stormElapsed : Time.time;

    [Header("Storm Master Toggle")]
    [SerializeField] private bool stormEnabled = true;

    [Header("Pre-Baked Serialized Assets (Zero Runtime Generation Spike!)")]
    [SerializeField] private Texture2D stormCloudsTexture;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Material stormRainMaterial;
    [SerializeField] private Mesh prebakedRainMesh;

    [Header("Scene-Serialized Storm Rig References")]
    [SerializeField] private Transform rainObjectTransform;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Storm Lighting & Atmosphere")]
    [SerializeField] private float rainStrength = 0.85f;
    // sRGB (0.538, 0.598, 0.656) converts in Linear URP to exact 5102cb8 (0.252, 0.317, 0.392)!
    [SerializeField] private Color stormHazeColor = new Color(0.538f, 0.598f, 0.656f, 1f);
    [SerializeField] private float stormFogDensity = 0.00135f;
    [SerializeField] private Color stormKeyLightColor = new Color(0.84f, 0.90f, 0.98f, 1f);
    [SerializeField] private float stormKeyLightIntensity = 1.75f;

    // Global Shader IDs shared across Water, Skybox, Coastline, Curved Props & Rain shaders
    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");
    private static readonly int StormFogDensityId = Shader.PropertyToID("_StormFogDensity");

    private float stormElapsed = 4.4f;
    private float nextLensRaindropTime;
    private Transform playerTransform;

    public static StormRunAtmosphereController EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        StormRunAtmosphereController existing = FindFirstObjectByType<StormRunAtmosphereController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        return null;
    }

    private void OnEnable()
    {
        Instance = this;
        ResolveSceneReferences();
        BindInitialStaticState();
        ApplyStormFrame(isPlaying: Application.isPlaying);
    }

    private void Awake()
    {
        if (Application.isPlaying && Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ResolveSceneReferences();
        BindInitialStaticState();

        if (Application.isPlaying && stormEnabled)
        {
            stormElapsed = 4.4f;
            nextLensRaindropTime = Time.time + 2.4f;
        }

        ApplyStormFrame(isPlaying: Application.isPlaying);
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        ResolveSceneReferences();
        BindInitialStaticState();
        ApplyStormFrame(isPlaying: Application.isPlaying);
    }

    private void OnDisable()
    {
        if (Instance == this && !stormEnabled)
            Shader.SetGlobalFloat(StormModeId, 0f);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void ResolveSceneReferences()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (mainDirectionalLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].isActiveAndEnabled)
                {
                    mainDirectionalLight = lights[i];
                    break;
                }
            }
        }
    }

    private void BindInitialStaticState()
    {
        if (!stormEnabled)
        {
            Shader.SetGlobalFloat(StormModeId, 0f);
            SetRigVisible(false);
            return;
        }

        SetRigVisible(true);

        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        if (stormSkyboxMaterial != null && RenderSettings.skybox != stormSkyboxMaterial)
            RenderSettings.skybox = stormSkyboxMaterial;

        if (mainDirectionalLight != null)
            mainDirectionalLight.useColorTemperature = false;

        if (RenderSettings.defaultReflectionMode != DefaultReflectionMode.Skybox)
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.72f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = stormFogDensity;
    }

    private void SetRigVisible(bool visible)
    {
        if (rainObjectTransform != null && rainObjectTransform.gameObject.activeSelf != visible)
            rainObjectTransform.gameObject.SetActive(visible);
    }

    private void LateUpdate()
    {
        if (!stormEnabled)
        {
            Shader.SetGlobalFloat(StormModeId, 0f);
            return;
        }

        if (Application.isPlaying)
        {
            stormElapsed += Time.deltaTime;
            ApplyStormFrame(isPlaying: true);

            // Subtle raindrop beads sliding down the camera lens
            if (Time.time >= nextLensRaindropTime && Time.timeScale > 0.1f)
            {
                nextLensRaindropTime = Time.time + Random.Range(3.2f, 5.8f);
                bool isHeavy = VesselSelectionManager.GetActiveProfile().isHeavyHull;
                CameraWaterSplashController.TriggerWaveSplash(Random.Range(0.14f, 0.25f), isHeavy, Random.Range(-0.4f, 0.4f));
            }
        }
        else
        {
            ApplyStormFrame(isPlaying: false);
        }
    }

    private void ApplyStormFrame(bool isPlaying)
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        float t = isPlaying ? stormElapsed : 2.5f;

        // 1. Seamless Storm Haze Color — sRGB (0.538,0.598,0.656) converts cleanly to Linear (0.252,0.317,0.392)
        //    IDENTICALLY in RenderSettings.fogColor & _StormHazeColor (exact 5102cb8 silver-mist horizon!)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHazeColor;
        RenderSettings.fogDensity = stormFogDensity;

        // 2. Crisp Overcast Storm Key Light & Bright Trilight Ambient (keeps all 4 warships clearly readable!)
        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.useColorTemperature = false;
            mainDirectionalLight.color = stormKeyLightColor;
            mainDirectionalLight.intensity = stormKeyLightIntensity;
            mainDirectionalLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
        }

        RenderSettings.ambientSkyColor = new Color(0.46f, 0.58f, 0.68f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.45f, 0.54f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.24f, 0.30f, 1f);

        // 3. Keep Driving Rain volume centered on the active camera
        if (rainObjectTransform != null && Camera.main != null)
        {
            rainObjectTransform.position = Camera.main.transform.position;
        }

        // 4. Push ALL Shared Global Shader Uniforms (note SetGlobalColor for exact sRGB -> Linear!)
        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, t);
        Shader.SetGlobalColor(StormHazeColorId, stormHazeColor);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        Shader.SetGlobalFloat(StormFogDensityId, stormFogDensity);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);
    }
}
