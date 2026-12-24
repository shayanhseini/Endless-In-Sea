using UnityEngine;

/// <summary>
/// Clean Storm Clouds Sky & Driving Rain Atmosphere Controller (NO lightning / NO thunder):
/// - Drives the Storm-Run scrolling cloud skybox ([ExecuteAlways], zero startup spike)
/// - Drives the single-draw-call GPU wind-slanted rain volume around the camera
/// - Maintains crisp horizon-only fog (0..1250m crystal clear) & steady overcast directional light
/// - Triggers subtle occasional raindrop beads on the camera lens
/// </summary>
[ExecuteAlways]
public class StormRunAtmosphereController : MonoBehaviour
{
    public static StormRunAtmosphereController Instance { get; private set; }
    public static bool IsStormActive => Instance != null && Instance.stormEnabled;

    [Header("Storm Sky & Rain Master Toggle")]
    [SerializeField] private bool stormEnabled = true;

    [Header("Pre-Baked Assets (Zero Startup Spike)")]
    [SerializeField] private Texture2D stormCloudsTexture;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Transform rainObjectTransform;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Storm Rain & Lighting Settings")]
    [SerializeField] private float rainStrength = 0.72f;
    [SerializeField] private Color horizonEdgeColor = new Color(0.56f, 0.78f, 0.93f, 1f);
    [SerializeField] private float fogStartDistance = 1250f;
    [SerializeField] private float fogEndDistance = 2750f;
    [SerializeField] private float baseLightIntensity = 2.25f;
    [SerializeField] private Color daylightSunColor = new Color(1.0f, 0.97f, 0.92f, 1f);

    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");

    private float stormElapsed = 2.5f;
    private float nextLensRaindropTime;

    private void OnEnable()
    {
        Instance = this;
        ResolveReferences();
        ApplyStaticBindings();
        ApplyStormFrame(Application.isPlaying);
    }

    private void Awake()
    {
        if (Application.isPlaying && Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ResolveReferences();
        ApplyStaticBindings();

        if (Application.isPlaying && stormEnabled)
        {
            stormElapsed = 2.5f;
            nextLensRaindropTime = Time.time + 2.4f;
        }

        ApplyStormFrame(Application.isPlaying);
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        ResolveReferences();
        ApplyStaticBindings();
        ApplyStormFrame(Application.isPlaying);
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

    private void ResolveReferences()
    {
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

    private void ApplyStaticBindings()
    {
        if (rainObjectTransform != null && rainObjectTransform.gameObject.activeSelf != stormEnabled)
            rainObjectTransform.gameObject.SetActive(stormEnabled);

        if (!stormEnabled)
        {
            Shader.SetGlobalFloat(StormModeId, 0f);
            return;
        }

        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        if (stormSkyboxMaterial != null && RenderSettings.skybox != stormSkyboxMaterial)
            RenderSettings.skybox = stormSkyboxMaterial;

        if (mainDirectionalLight != null)
            mainDirectionalLight.useColorTemperature = false;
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
            ApplyStormFrame(true);

            // Subtle periodic raindrop beads on the camera lens
            if (Time.time >= nextLensRaindropTime && Time.timeScale > 0.1f)
            {
                nextLensRaindropTime = Time.time + Random.Range(3.2f, 5.8f);
                bool isHeavy = VesselSelectionManager.GetActiveProfile().isHeavyHull;
                CameraWaterSplashController.TriggerWaveSplash(Random.Range(0.14f, 0.25f), isHeavy, Random.Range(-0.4f, 0.4f));
            }
        }
        else
        {
            ApplyStormFrame(false);
        }
    }

    private void ApplyStormFrame(bool isPlaying)
    {
        float t = isPlaying ? stormElapsed : 2.5f;

        // Ultra-far horizon-only fog (ZERO fog from 0..1250m!)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = horizonEdgeColor;
        RenderSettings.fogStartDistance = fogStartDistance;
        RenderSettings.fogEndDistance = fogEndDistance;

        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.useColorTemperature = false;
            mainDirectionalLight.color = daylightSunColor;
            mainDirectionalLight.intensity = baseLightIntensity;
        }

        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, t);
        Shader.SetGlobalColor(StormHazeColorId, horizonEdgeColor);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        if (rainObjectTransform != null && Camera.main != null)
        {
            rainObjectTransform.position = Camera.main.transform.position;
        }
    }
}
