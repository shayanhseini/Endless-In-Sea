using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum SeaWeatherMode
{
    Stormy = 0,   // طوفانی و بارانی (Storm-Run smoky-silver sky, driving rain, emerald-slate-teal sea)
    SunnyDay = 1  // روز آفتابی (4K HDRI realistic Persian Gulf daylight sky, crisp golden sunlight, sapphire-turquoise sea)
}

/// <summary>
/// Dual-Weather Live Atmosphere Controller for Hormuz Hunter (شکارچی هرمز):
/// - Supports instant zero-spike switching between Stormy (طوفانی) and SunnyDay (روز آفتابی)
///   live on the Start Menu & persisted across rounds via PlayerPrefs.
/// - Runs with [ExecuteAlways] so Scene View, Start Menu, and Gameplay match 100% from Frame 0.
/// - Strictly NO lighthouse, NO lightning/thunder, and NO orange stern lantern.
/// </summary>
[ExecuteAlways]
public class StormRunAtmosphereController : MonoBehaviour
{
    private const string WeatherPrefKey = "HormuzHunter_WeatherMode";

    public static StormRunAtmosphereController Instance { get; private set; }
    public static SeaWeatherMode SelectedWeather { get; private set; } = SeaWeatherMode.Stormy;
    public static bool IsStormActive => Instance != null && Instance.stormEnabled && Instance.currentWeatherMode == SeaWeatherMode.Stormy;
    public static float StormTime => Instance != null ? Instance.stormElapsed : Time.time;
    public static event Action<SeaWeatherMode> WeatherChanged;

    [Header("Weather Mode")]
    [SerializeField] private SeaWeatherMode currentWeatherMode = SeaWeatherMode.Stormy;
    [SerializeField] private bool stormEnabled = true;

    [Header("Stormy Mode Assets (Pre-Baked, Zero Startup Spike)")]
    [SerializeField] private Texture2D stormCloudsTexture;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Material stormRainMaterial;
    [SerializeField] private Mesh prebakedRainMesh;

    [Header("Sunny Day Mode Assets (4K HDRI Persian Gulf Daylight)")]
    [SerializeField] private Material sunnySkyboxMaterial;
    [SerializeField] private Cubemap sunnyReflectionCubemap;
    [SerializeField] private Material seaWaterMaterial;
    [SerializeField] private Material horizonWaterMaterial;

    [Header("Scene-Serialized Atmosphere Rig References")]
    [SerializeField] private Transform rainObjectTransform;
    [SerializeField] private Transform horizonOceanSkirtTransform;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Stormy Lighting & Atmosphere")]
    [SerializeField] private float rainStrength = 0.85f;
    // sRGB (0.538, 0.598, 0.656) converts in Linear URP to exact 5102cb8 (0.252, 0.317, 0.392)
    [SerializeField] private Color stormHazeColor = new Color(0.538f, 0.598f, 0.656f, 1f);
    [SerializeField] private float stormFogDensity = 0.00135f;
    [SerializeField] private Color stormKeyLightColor = new Color(0.84f, 0.90f, 0.98f, 1f);
    [SerializeField] private float stormKeyLightIntensity = 1.75f;

    [Header("Sunny Day Lighting & Atmosphere")]
    [SerializeField] private Color sunnyFogColor = new Color(0.75f, 0.83f, 0.90f, 1f);
    [SerializeField] private float sunnyFogStart = 420f;
    [SerializeField] private float sunnyFogEnd = 2100f;
    [SerializeField] private Color sunnyKeyLightColor = new Color(1.0f, 0.97f, 0.91f, 1f);
    [SerializeField] private float sunnyKeyLightIntensity = 2.05f;

    // Exact 0b2e874 sunlit Persian Gulf directional sun quaternion
    private static readonly Quaternion SunnySunRotation = new Quaternion(0.3233864f, -0.305934f, 0.111350864f, 0.8884969f);
    private static readonly Quaternion StormySunRotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);

    // Global Shader IDs shared across Water, Skybox, Coastline, Curved Props & Rain shaders
    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");
    private static readonly int StormFogDensityId = Shader.PropertyToID("_StormFogDensity");
    private static readonly int NormalStrengthId = Shader.PropertyToID("_NormalStrength");
    private static readonly int SpecularStrengthId = Shader.PropertyToID("_SpecularStrength");
    private static readonly int SkyCubeId = Shader.PropertyToID("_SkyCube");

    private float stormElapsed = 4.4f;
    private float nextLensRaindropTime;
    private Transform playerTransform;

    public SeaWeatherMode CurrentWeatherMode => currentWeatherMode;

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

    public static SeaWeatherMode LoadSavedWeather()
    {
        int raw = PlayerPrefs.GetInt(WeatherPrefKey, (int)SeaWeatherMode.Stormy);
        SelectedWeather = (raw == (int)SeaWeatherMode.SunnyDay) ? SeaWeatherMode.SunnyDay : SeaWeatherMode.Stormy;
        return SelectedWeather;
    }

    public void SetWeatherMode(SeaWeatherMode mode, bool savePref = true)
    {
        currentWeatherMode = mode;
        stormEnabled = (mode == SeaWeatherMode.Stormy);
        SelectedWeather = mode;

        if (savePref && Application.isPlaying)
        {
            PlayerPrefs.SetInt(WeatherPrefKey, (int)mode);
            PlayerPrefs.Save();
        }

        ResolveSceneReferences();
        BindInitialStaticState();
        ApplyAtmosphereFrame(isPlaying: Application.isPlaying);
        WeatherChanged?.Invoke(mode);
    }

    private void OnEnable()
    {
        Instance = this;
        ResolveSceneReferences();
        if (Application.isPlaying)
        {
            currentWeatherMode = LoadSavedWeather();
            stormEnabled = (currentWeatherMode == SeaWeatherMode.Stormy);
        }
        else
        {
            SelectedWeather = currentWeatherMode;
            stormEnabled = (currentWeatherMode == SeaWeatherMode.Stormy);
        }
        BindInitialStaticState();
        ApplyAtmosphereFrame(isPlaying: Application.isPlaying);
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

        if (Application.isPlaying)
        {
            currentWeatherMode = LoadSavedWeather();
            stormEnabled = (currentWeatherMode == SeaWeatherMode.Stormy);
            stormElapsed = 4.4f;
            nextLensRaindropTime = Time.time + 2.4f;
        }
        else
        {
            SelectedWeather = currentWeatherMode;
            stormEnabled = (currentWeatherMode == SeaWeatherMode.Stormy);
        }

        BindInitialStaticState();
        ApplyAtmosphereFrame(isPlaying: Application.isPlaying);
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        stormEnabled = (currentWeatherMode == SeaWeatherMode.Stormy);
        SelectedWeather = currentWeatherMode;
        ResolveSceneReferences();
        BindInitialStaticState();
        ApplyAtmosphereFrame(isPlaying: Application.isPlaying);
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
        bool isStorm = currentWeatherMode == SeaWeatherMode.Stormy;
        stormEnabled = isStorm;

        if (rainObjectTransform != null && rainObjectTransform.gameObject.activeSelf != isStorm)
            rainObjectTransform.gameObject.SetActive(isStorm);

        if (horizonOceanSkirtTransform != null && !horizonOceanSkirtTransform.gameObject.activeSelf)
            horizonOceanSkirtTransform.gameObject.SetActive(true);

        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        if (mainDirectionalLight != null)
            mainDirectionalLight.useColorTemperature = false;

        if (isStorm)
        {
            if (stormSkyboxMaterial != null && RenderSettings.skybox != stormSkyboxMaterial)
                RenderSettings.skybox = stormSkyboxMaterial;

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0.72f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = stormHazeColor;
            RenderSettings.fogDensity = stormFogDensity;

            ConfigureWaterMaterial(seaWaterMaterial, normalStrength: 1.15f, specStrength: 2.4f);
            ConfigureWaterMaterial(horizonWaterMaterial, normalStrength: 1.15f, specStrength: 2.4f);
        }
        else
        {
            if (sunnySkyboxMaterial != null && RenderSettings.skybox != sunnySkyboxMaterial)
                RenderSettings.skybox = sunnySkyboxMaterial;

            if (sunnyReflectionCubemap != null)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = sunnyReflectionCubemap;
                RenderSettings.reflectionIntensity = 1.15f;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sunnyFogColor;
            RenderSettings.fogStartDistance = sunnyFogStart;
            RenderSettings.fogEndDistance = sunnyFogEnd;

            ConfigureWaterMaterial(seaWaterMaterial, normalStrength: 1.35f, specStrength: 2.8f);
            ConfigureWaterMaterial(horizonWaterMaterial, normalStrength: 1.35f, specStrength: 2.8f);
        }
    }

    private void ConfigureWaterMaterial(Material mat, float normalStrength, float specStrength)
    {
        if (mat == null) return;
        if (mat.HasProperty(NormalStrengthId))
            mat.SetFloat(NormalStrengthId, normalStrength);
        if (mat.HasProperty(SpecularStrengthId))
            mat.SetFloat(SpecularStrengthId, specStrength);
        if (sunnyReflectionCubemap != null && mat.HasProperty(SkyCubeId))
        {
            mat.SetTexture(SkyCubeId, sunnyReflectionCubemap);
            mat.EnableKeyword("_SKYCUBE");
        }
    }

    private void LateUpdate()
    {
        if (Application.isPlaying)
        {
            if (currentWeatherMode == SeaWeatherMode.Stormy)
            {
                stormElapsed += Time.deltaTime;

                // Subtle raindrop beads sliding down the camera lens ONLY in Stormy weather
                if (Time.time >= nextLensRaindropTime && Time.timeScale > 0.1f)
                {
                    nextLensRaindropTime = Time.time + UnityEngine.Random.Range(3.2f, 5.8f);
                    bool isHeavy = VesselSelectionManager.GetActiveProfile().isHeavyHull;
                    CameraWaterSplashController.TriggerWaveSplash(
                        UnityEngine.Random.Range(0.14f, 0.25f),
                        isHeavy,
                        UnityEngine.Random.Range(-0.4f, 0.4f));
                }
            }

            ApplyAtmosphereFrame(isPlaying: true);
        }
        else
        {
            ApplyAtmosphereFrame(isPlaying: false);
        }
    }

    private void ApplyAtmosphereFrame(bool isPlaying)
    {
        bool isStorm = currentWeatherMode == SeaWeatherMode.Stormy;

        if (isStorm)
        {
            float t = isPlaying ? stormElapsed : 2.5f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = stormHazeColor;
            RenderSettings.fogDensity = stormFogDensity;

            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.useColorTemperature = false;
                mainDirectionalLight.color = stormKeyLightColor;
                mainDirectionalLight.intensity = stormKeyLightIntensity;
                mainDirectionalLight.transform.rotation = StormySunRotation;
            }

            RenderSettings.ambientSkyColor = new Color(0.46f, 0.58f, 0.68f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.45f, 0.54f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.24f, 0.30f, 1f);

            if (rainObjectTransform != null && Camera.main != null)
                rainObjectTransform.position = Camera.main.transform.position;

            Shader.SetGlobalFloat(StormModeId, 1f);
            Shader.SetGlobalFloat(StormTimeId, t);
            Shader.SetGlobalColor(StormHazeColorId, stormHazeColor);
            Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
            Shader.SetGlobalFloat(StormFogDensityId, stormFogDensity);
            if (stormCloudsTexture != null)
                Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);
        }
        else
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sunnyFogColor;
            RenderSettings.fogStartDistance = sunnyFogStart;
            RenderSettings.fogEndDistance = sunnyFogEnd;

            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.useColorTemperature = false;
                mainDirectionalLight.color = sunnyKeyLightColor;
                mainDirectionalLight.intensity = sunnyKeyLightIntensity;
                mainDirectionalLight.transform.rotation = SunnySunRotation;
            }

            RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.96f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.89f, 0.95f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.50f, 0.60f, 1f);

            Shader.SetGlobalFloat(StormModeId, 0f);
            Shader.SetGlobalFloat(StormRainStrengthId, 0f);
        }
    }
}
