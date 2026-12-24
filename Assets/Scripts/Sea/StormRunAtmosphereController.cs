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
    [SerializeField] private Light vesselLanternLight;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Storm Lighting & Atmosphere")]
    [SerializeField] private float rainStrength = 0.85f;
    [SerializeField] private Color stormHazeColor = new Color(0.252f, 0.317f, 0.392f, 1f);
    [SerializeField] private float stormFogDensity = 0.00125f;
    [SerializeField] private Color stormKeyLightColor = new Color(0.68f, 0.82f, 1.0f, 1f);
    [SerializeField] private float stormKeyLightIntensity = 1.25f;

    // Global Shader IDs shared across Water, Skybox, Coastline, Curved Props & Rain shaders
    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormLanternPosId = Shader.PropertyToID("_StormLanternPos");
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
        RenderSettings.reflectionIntensity = 0.45f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = stormFogDensity;
    }

    private void SetRigVisible(bool visible)
    {
        if (rainObjectTransform != null && rainObjectTransform.gameObject.activeSelf != visible)
            rainObjectTransform.gameObject.SetActive(visible);
        if (vesselLanternLight != null && vesselLanternLight.gameObject.activeSelf != visible)
            vesselLanternLight.gameObject.SetActive(visible);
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
        float seaY = SeaWaveField.SeaLevel;

        // 1. Seamless Storm Haze Color — passed via Shader.SetGlobalColor so Unity converts sRGB -> Linear
        //    IDENTICALLY to RenderSettings.fogColor (ZERO horizon seam between Sky, Ocean, Cliffs & Ships!)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHazeColor;
        RenderSettings.fogDensity = stormFogDensity;

        // 2. Moody Overcast / Moonlight Key Light & Balanced Ambient
        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.useColorTemperature = false;
            mainDirectionalLight.color = stormKeyLightColor;
            mainDirectionalLight.intensity = stormKeyLightIntensity;
            mainDirectionalLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
        }

        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.46f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.25f, 0.34f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.12f, 0.18f, 1f);

        // 3. Warm Golden Vessel Stern/Deck Lantern (illuminates wet 2K PBR deck & shimmers warmly across frothy storm wake!)
        Vector3 lanternPos = playerTransform != null
            ? playerTransform.TransformPoint(new Vector3(0f, 1.85f, -1.65f))
            : new Vector3(0f, seaY + 1.85f, -176f);

        if (vesselLanternLight != null)
        {
            vesselLanternLight.transform.position = lanternPos;
            vesselLanternLight.intensity = 4.8f + (isPlaying ? 0.28f * Mathf.Sin(t * 7.5f) : 0f);
        }

        // 4. Keep Driving Rain volume centered on the active camera
        if (rainObjectTransform != null && Camera.main != null)
        {
            rainObjectTransform.position = Camera.main.transform.position;
        }

        // 5. Push ALL Shared Global Shader Uniforms (note SetGlobalColor for exact sRGB -> Linear!)
        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, t);
        Shader.SetGlobalColor(StormHazeColorId, stormHazeColor);
        Shader.SetGlobalVector(StormLanternPosId, lanternPos);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        Shader.SetGlobalFloat(StormFogDensityId, stormFogDensity);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);
    }
}
