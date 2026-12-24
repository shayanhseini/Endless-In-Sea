using UnityEngine;

/// <summary>
/// Clean Storm-Run Sky & Driving Rain Atmosphere Controller (keeps the original Persian Gulf sea, waves & props 100% untouched!):
/// - Drives the Storm-Run cloud skybox & pre-baked procedural forked lightning bolts ([ExecuteAlways], zero startup spike!)
/// - Drives the single-draw-call GPU wind-slanted rain volume around the camera
/// - Syncs overcast horizon fog & subtle lightning flash response on the main directional light
/// - Triggers occasional light raindrop beads on the camera lens and distant thunder rumbles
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
    [SerializeField] private Texture2D[] prebakedBoltTextures;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Transform rainObjectTransform;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Storm Rain & Lighting Settings")]
    [SerializeField] private float rainStrength = 0.85f;
    [SerializeField] private Color horizonEdgeColor = new Color(0.24f, 0.33f, 0.43f, 1f);
    [SerializeField] private float fogStartDistance = 1250f;
    [SerializeField] private float fogEndDistance = 2750f;
    [SerializeField] private float baseLightIntensity = 1.65f;
    [SerializeField] private bool enableThunderAudio = true;

    // 68-second storm lightning cadence from StarKnightt/storm-run
    private static readonly float[] LightningBursts = { 0f, 5.8f, 13.6f, 19.9f, 28.6f, 34f, 41.7f, 47.3f, 55f, 61.8f };
    private static readonly float[] LightningBearings = { -0.58f, 0.25f, -0.20f, -0.78f, 0.46f, 0.72f, -0.44f, -0.10f, 0.62f, -0.48f };

    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormFlashId = Shader.PropertyToID("_StormFlash");
    private static readonly int StormStrikeDirId = Shader.PropertyToID("_StormStrikeDir");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormBoltTexId = Shader.PropertyToID("_StormBoltTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");

    private float stormElapsed = 4.4f;
    private int lastBurstIndex = -1;
    private float nextLensRaindropTime;

    private AudioSource thunderSource;
    private AudioClip[] thunderClips;
    private float pendingThunderAt = -1f;
    private float pendingThunderVol = 0.40f;
    private bool playModeAudioInitialized;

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
            stormElapsed = 4.4f;
            nextLensRaindropTime = Time.time + 2.4f;
            SetupProceduralThunderAudio();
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

        if (thunderClips != null)
        {
            for (int i = 0; i < thunderClips.Length; i++)
                if (thunderClips[i] != null) Destroy(thunderClips[i]);
            thunderClips = null;
        }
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

        if (prebakedBoltTextures != null && prebakedBoltTextures.Length > 0 && prebakedBoltTextures[0] != null)
            Shader.SetGlobalTexture(StormBoltTexId, prebakedBoltTextures[0]);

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
                bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
                CameraWaterSplashController.TriggerWaveSplash(Random.Range(0.14f, 0.25f), isUsv, Random.Range(-0.4f, 0.4f));
            }

            if (enableThunderAudio && pendingThunderAt > 0f && Time.time >= pendingThunderAt)
            {
                pendingThunderAt = -1f;
                PlayThunderRumble(pendingThunderVol);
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
        float flash = 0f;
        int burstIdx = 0;

        if (isPlaying)
        {
            float phase = Mathf.Repeat(t, 68f);
            for (int i = LightningBursts.Length - 1; i >= 0; i--)
            {
                if (LightningBursts[i] <= phase)
                {
                    burstIdx = i;
                    break;
                }
            }

            float age = phase - LightningBursts[burstIdx];
            flash = Mathf.Exp(-age * 6.7f)
                  + 0.68f * Mathf.Exp(-Mathf.Abs(age - 0.21f) * 35f)
                  + 0.26f * Mathf.Exp(-Mathf.Abs(age - 0.39f) * 50f);
            flash = Mathf.Clamp(flash, 0f, 1.35f);

            if (burstIdx != lastBurstIndex && age < 0.35f)
            {
                lastBurstIndex = burstIdx;
                if (prebakedBoltTextures != null && prebakedBoltTextures.Length > 0)
                {
                    Texture2D bolt = prebakedBoltTextures[burstIdx % prebakedBoltTextures.Length];
                    if (bolt != null)
                        Shader.SetGlobalTexture(StormBoltTexId, bolt);
                }
                if (enableThunderAudio && Time.time > 1.5f)
                {
                    pendingThunderAt = Time.time + Random.Range(0.32f, 0.72f);
                    pendingThunderVol = Random.Range(0.30f, 0.48f);
                }
            }
        }

        float bearing = LightningBearings[burstIdx];
        Vector3 strikeDir = new Vector3(Mathf.Sin(bearing), 0.205f, Mathf.Cos(bearing)).normalized;

        // Ultra-far horizon-only blend (ZERO fog from 0..1250m so islands, ships & ocean stay 100% crisp!)
        Color fogCol = horizonEdgeColor + new Color(0.14f, 0.17f, 0.21f, 0f) * (flash * 0.45f);
        fogCol.a = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogCol;
        RenderSettings.fogStartDistance = fogStartDistance;
        RenderSettings.fogEndDistance = fogEndDistance;

        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.useColorTemperature = false;
            mainDirectionalLight.color = Color.Lerp(
                new Color(0.84f, 0.90f, 0.98f, 1f),
                new Color(0.92f, 0.96f, 1.0f, 1f),
                Mathf.Clamp01(flash * 0.6f));
            mainDirectionalLight.intensity = baseLightIntensity + flash * 1.15f;
        }

        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, t);
        Shader.SetGlobalFloat(StormFlashId, flash);
        Shader.SetGlobalVector(StormStrikeDirId, strikeDir);
        Shader.SetGlobalColor(StormHazeColorId, fogCol);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        if (rainObjectTransform != null && Camera.main != null)
        {
            rainObjectTransform.position = Camera.main.transform.position;
        }
    }

    private void SetupProceduralThunderAudio()
    {
        if (!enableThunderAudio || playModeAudioInitialized) return;
        playModeAudioInitialized = true;

        GameObject go = new GameObject("StormThunderAudio");
        go.transform.SetParent(transform, false);
        thunderSource = go.AddComponent<AudioSource>();
        thunderSource.playOnAwake = false;
        thunderSource.loop = false;
        thunderSource.spatialBlend = 0f;
        thunderSource.priority = 95;

        thunderClips = new AudioClip[]
        {
            SynthesizeThunderRumble(2.4f, 107u),
            SynthesizeThunderRumble(2.8f, 419u)
        };
    }

    private void PlayThunderRumble(float vol)
    {
        if (thunderSource == null || thunderClips == null || thunderClips.Length == 0) return;
        if (Time.timeScale <= 0.01f) return;

        AudioClip clip = thunderClips[Random.Range(0, thunderClips.Length)];
        thunderSource.pitch = Random.Range(0.86f, 1.06f);
        thunderSource.PlayOneShot(clip, vol);
    }

    private static AudioClip SynthesizeThunderRumble(float dur, uint seed)
    {
        const int sr = 11025;
        int n = Mathf.RoundToInt(sr * dur);
        float[] data = new float[n];
        uint rng = seed * 2654435761u + 31u;
        float lp1 = 0f, lp2 = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float u = t / dur;
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float noise = ((rng & 0x00FFFFFFu) / 8388607.5f) - 1f;

            lp1 += (noise - lp1) * 0.048f;
            lp2 += (lp1 - lp2) * 0.035f;

            float crack = Mathf.Exp(-t * 9.5f) * 0.42f;
            float swell = Mathf.Clamp01(t / 0.14f) * Mathf.Exp(-t * 1.15f)
                        * (0.72f + 0.28f * Mathf.Sin(t * 7.2f + seed));
            data[i] = Mathf.Clamp((lp2 * 4.8f * swell + lp1 * crack) * (1f - u * 0.25f), -0.92f, 0.92f);
        }

        AudioClip clip = AudioClip.Create($"StormThunder_{seed}", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
