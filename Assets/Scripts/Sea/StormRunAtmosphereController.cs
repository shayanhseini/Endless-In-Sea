using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Zero-spike, Edit-and-Play-consistent Unity 6 URP port of StarKnightt/storm-run's visual engine:
/// - Runs with [ExecuteAlways] so Scene View (before Play), Start Menu, and Gameplay all render the EXACT same
///   Storm-Run ocean, sky, fog, lighting, lighthouse, and rain from Frame 0 with ZERO runtime switching!
/// - Uses pre-baked forked lightning bolt PNGs, pre-baked GPU Driving Rain mesh, and scene-serialized lighthouse & lantern
///   so Awake() has ZERO texture/mesh generation spike!
/// - Uses proper Linear-space Shader.SetGlobalColor so Fog, Ocean, Skybox, Coastline & Curved Props match seamlessly!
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
    [SerializeField] private Texture2D[] prebakedBoltTextures;
    [SerializeField] private Material stormSkyboxMaterial;
    [SerializeField] private Material stormRainMaterial;
    [SerializeField] private Mesh prebakedRainMesh;

    [Header("Scene-Serialized Storm Rig References")]
    [SerializeField] private Transform rainObjectTransform;
    [SerializeField] private Transform lighthouseRoot;
    [SerializeField] private Transform lighthouseHalo;
    [SerializeField] private Light vesselLanternLight;
    [SerializeField] private Light mainDirectionalLight;

    [Header("Storm Lighting & Atmosphere")]
    [SerializeField] private float rainStrength = 0.85f;
    [SerializeField] private float lighthouseSweepSpeed = 0.42f;
    [SerializeField] private Vector3 lighthouseOffsetFromPlayer = new Vector3(112f, 24f, 275f);
    [SerializeField] private bool enableThunderAudio = true;

    // Exact 68-second storm lightning cadence from StarKnightt/storm-run/src/navigation.js
    private static readonly float[] LightningBursts = { 0f, 5.8f, 13.6f, 19.9f, 28.6f, 34f, 41.7f, 47.3f, 55f, 61.8f };
    private static readonly float[] LightningBearings = { -0.58f, 0.25f, -0.20f, -0.78f, 0.46f, 0.72f, -0.44f, -0.10f, 0.62f, -0.48f };

    // Global Shader IDs shared across Water, Skybox, Coastline, Curved Props & Rain shaders
    private static readonly int StormModeId = Shader.PropertyToID("_StormMode");
    private static readonly int StormTimeId = Shader.PropertyToID("_StormTime");
    private static readonly int StormFlashId = Shader.PropertyToID("_StormFlash");
    private static readonly int StormStrikeDirId = Shader.PropertyToID("_StormStrikeDir");
    private static readonly int StormBeaconPosId = Shader.PropertyToID("_StormBeaconPos");
    private static readonly int StormBeamDirId = Shader.PropertyToID("_StormBeamDir");
    private static readonly int StormHazeColorId = Shader.PropertyToID("_StormHazeColor");
    private static readonly int StormLanternPosId = Shader.PropertyToID("_StormLanternPos");
    private static readonly int StormCloudsTexId = Shader.PropertyToID("_StormCloudsTex");
    private static readonly int StormBoltTexId = Shader.PropertyToID("_StormBoltTex");
    private static readonly int StormRainStrengthId = Shader.PropertyToID("_StormRainStrength");

    private float stormElapsed = 4.4f;
    private int lastBurstIndex = -1;
    private float nextLensRaindropTime;

    private Transform playerTransform;
    private MaterialPropertyBlock haloMpb;
    private Renderer lighthouseHaloRenderer;

    private AudioSource thunderSource;
    private AudioClip[] thunderClips;
    private float pendingThunderAt = -1f;
    private float pendingThunderVol = 0.42f;
    private bool playModeAudioInitialized;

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
            SetupProceduralThunderAudio();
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
        {
            Shader.SetGlobalFloat(StormModeId, 0f);
        }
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

        if (lighthouseHalo != null && lighthouseHaloRenderer == null)
        {
            lighthouseHaloRenderer = lighthouseHalo.GetComponent<Renderer>();
            if (haloMpb == null) haloMpb = new MaterialPropertyBlock();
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

        if (prebakedBoltTextures != null && prebakedBoltTextures.Length > 0 && prebakedBoltTextures[0] != null)
            Shader.SetGlobalTexture(StormBoltTexId, prebakedBoltTextures[0]);

        if (stormSkyboxMaterial != null && RenderSettings.skybox != stormSkyboxMaterial)
            RenderSettings.skybox = stormSkyboxMaterial;

        if (mainDirectionalLight != null)
            mainDirectionalLight.useColorTemperature = false;

        // Ensure PBR reflections come from the Storm Skybox (never an old sunny midday custom cubemap!)
        if (RenderSettings.defaultReflectionMode != DefaultReflectionMode.Skybox)
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.42f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.00175f;
    }

    private void SetRigVisible(bool visible)
    {
        if (rainObjectTransform != null && rainObjectTransform.gameObject.activeSelf != visible)
            rainObjectTransform.gameObject.SetActive(visible);
        if (lighthouseRoot != null && lighthouseRoot.gameObject.activeSelf != visible)
            lighthouseRoot.gameObject.SetActive(visible);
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

            // Occasional subtle raindrop beads sliding down the camera lens during the storm
            if (Time.time >= nextLensRaindropTime && Time.timeScale > 0.1f)
            {
                nextLensRaindropTime = Time.time + Random.Range(3.2f, 5.8f);
                bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
                CameraWaterSplashController.TriggerWaveSplash(Random.Range(0.14f, 0.26f), isUsv, Random.Range(-0.4f, 0.4f));
            }

            if (enableThunderAudio && pendingThunderAt > 0f && Time.time >= pendingThunderAt)
            {
                pendingThunderAt = -1f;
                PlayThunderRumble(pendingThunderVol);
            }
        }
        else
        {
            // Keep Edit Mode / Scene View locked identically to the Play Mode Storm aesthetic (zero pop on Play!)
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

        // 1. Storm-Run 68s Lightning Weather Cadence (calm resting twilight in Edit Mode, live bursts in Play Mode)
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
            flash = Mathf.Clamp(flash, 0f, 1.45f);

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
                    pendingThunderVol = Random.Range(0.32f, 0.52f);
                }
            }
        }

        float bearing = LightningBearings[burstIdx];
        Vector3 strikeDir = new Vector3(Mathf.Sin(bearing), 0.205f, Mathf.Cos(bearing)).normalized;

        // 2. Coastal Lighthouse Position & Sweeping Volumetric Searchlight Beam
        float seaY = SeaWaveField.SeaLevel;
        Vector3 anchorPos = playerTransform != null
            ? new Vector3(0f, seaY, playerTransform.position.z)
            : new Vector3(0f, seaY, -174.4f);

        float headingDeg = (isPlaying && SeaWorldCurvatureController.Instance != null)
            ? SeaWorldCurvatureController.Instance.CurrentHeadingDeg
            : 0f;
        Quaternion horizonRot = Quaternion.Euler(0f, -headingDeg, 0f);
        Vector3 beaconWorldPos = anchorPos + horizonRot * lighthouseOffsetFromPlayer;

        if (lighthouseRoot != null)
        {
            lighthouseRoot.position = beaconWorldPos;
            lighthouseRoot.rotation = horizonRot;
        }

        float sweepAngle = -2.35f + Mathf.Sin(t * lighthouseSweepSpeed) * 0.78f;
        Vector3 beamDir = (horizonRot * new Vector3(Mathf.Sin(sweepAngle), -0.055f, Mathf.Cos(sweepAngle))).normalized;

        if (lighthouseHalo != null && Camera.main != null)
        {
            lighthouseHalo.LookAt(Camera.main.transform.position);
            Vector3 toCam = (Camera.main.transform.position - beaconWorldPos).normalized;
            float hot = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(toCam, beamDir)), 24f);
            lighthouseHalo.localScale = Vector3.one * (14f + hot * 22f);

            if (lighthouseHaloRenderer != null && haloMpb != null)
            {
                Color hc = new Color(1.0f, 0.87f, 0.62f, Mathf.Clamp01(0.55f + hot * 0.45f));
                lighthouseHaloRenderer.GetPropertyBlock(haloMpb);
                haloMpb.SetColor("_BaseColor", hc);
                haloMpb.SetColor("_Color", hc);
                lighthouseHaloRenderer.SetPropertyBlock(haloMpb);
            }
        }

        // 3. Dynamic Storm Haze Color — passed via Shader.SetGlobalColor so Unity converts sRGB -> Linear
        //    IDENTICALLY to RenderSettings.fogColor (ZERO horizon fog seam between Sky, Water, Cliffs & Props!)
        Color baseHaze = new Color(0.252f, 0.317f, 0.392f, 1f);
        Color flashHaze = new Color(0.390f, 0.428f, 0.480f, 1f);
        Color stormHaze = baseHaze + flashHaze * (flash * 0.65f);
        stormHaze.a = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = stormHaze;
        RenderSettings.fogDensity = 0.00175f;

        // 4. Lightning-Reactive Moonlight / Storm-Cloud Key Light + Ambient (Linear-friendly balanced intensities!)
        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.useColorTemperature = false;
            mainDirectionalLight.color = Color.Lerp(
                new Color(0.66f, 0.80f, 1.0f, 1f),
                new Color(0.86f, 0.94f, 1.0f, 1f),
                Mathf.Clamp01(flash * 0.7f));
            mainDirectionalLight.intensity = 1.15f + flash * 2.65f;
            mainDirectionalLight.transform.rotation = Quaternion.LookRotation(new Vector3(0.42f, -0.62f, 0.66f).normalized, Vector3.up);
        }

        float ambBoost = 1f + flash * 0.85f;
        RenderSettings.ambientSkyColor = new Color(0.22f, 0.31f, 0.42f, 1f) * ambBoost;
        RenderSettings.ambientEquatorColor = new Color(0.16f, 0.23f, 0.31f, 1f) * ambBoost;
        RenderSettings.ambientGroundColor = new Color(0.06f, 0.11f, 0.16f, 1f) * ambBoost;

        // 5. Vessel Warm Stern/Bridge Lantern (illuminates wet 2K PBR deck & sparkles in frothy stern wake!)
        Vector3 lanternPos = playerTransform != null
            ? playerTransform.TransformPoint(new Vector3(0f, 1.85f, -1.65f))
            : new Vector3(0f, seaY + 1.85f, -176f);

        if (vesselLanternLight != null)
        {
            vesselLanternLight.transform.position = lanternPos;
            vesselLanternLight.intensity = 4.8f + (isPlaying ? 0.32f * Mathf.Sin(t * 7.5f) : 0f);
        }

        // 6. Push ALL Shared Global Shader Uniforms (note SetGlobalColor for exact sRGB->Linear!)
        Shader.SetGlobalFloat(StormModeId, 1f);
        Shader.SetGlobalFloat(StormTimeId, t);
        Shader.SetGlobalFloat(StormFlashId, flash);
        Shader.SetGlobalVector(StormStrikeDirId, strikeDir);
        Shader.SetGlobalVector(StormBeaconPosId, beaconWorldPos);
        Shader.SetGlobalVector(StormBeamDirId, beamDir);
        Shader.SetGlobalColor(StormHazeColorId, stormHaze);
        Shader.SetGlobalVector(StormLanternPosId, lanternPos);
        Shader.SetGlobalFloat(StormRainStrengthId, rainStrength);
        if (stormCloudsTexture != null)
            Shader.SetGlobalTexture(StormCloudsTexId, stormCloudsTexture);

        // Keep pre-baked Driving Rain mesh bounds centered on camera
        if (rainObjectTransform != null && Camera.main != null)
        {
            rainObjectTransform.position = Camera.main.transform.position;
        }
    }

    // =========================================================================
    // Lightweight Distant Storm Thunder Audio (Only ~48K samples, <2ms once!)
    // =========================================================================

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
