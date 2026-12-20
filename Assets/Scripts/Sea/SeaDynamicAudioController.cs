using UnityEngine;

/// <summary>
/// Dynamic, WebGL-compatible procedural marine audio controller for Endless In Sea.
/// Pre-synthesizes seamless PCM AudioClips (zero OnAudioFilterRead dependency -> 100% WebGL2 & Desktop safe):
/// - Distinct Speedboat twin-outboard growl vs USV stealth waterjet hum
/// - Speed & carving-reactive ocean hull-rush loop
/// - Physical wave-slam splash impacts (hull thump + frothy spray burst)
/// - Crisp rising chime when extending an active Shield or Speed Boost timer
/// Auto-initializes via EnsureInstance() from PlaneController.
/// </summary>
public class SeaDynamicAudioController : MonoBehaviour
{
    public static SeaDynamicAudioController Instance { get; private set; }

    private const int SampleRate = 22050;

    private AudioSource engineSource;
    private AudioSource seaRushSource;
    private AudioSource sfxSource;

    private AudioClip speedboatEngineClip;
    private AudioClip usvEngineClip;
    private AudioClip seaRushClip;
    private AudioClip[] waveSlamClips;
    private AudioClip boostExtendClip;
    private AudioClip shieldExtendClip;

    private WorldMovementManager worldMovement;
    private PlaneController planeController;
    private SpeedPowerUpController speedPowerUp;
    private VesselType currentAudioVessel = VesselType.Speedboat;
    private bool initialized;

    public static SeaDynamicAudioController EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        SeaDynamicAudioController existing = FindFirstObjectByType<SeaDynamicAudioController>();
        if (existing != null)
        {
            Instance = existing;
            existing.InitializeIfNeeded();
            return existing;
        }

        GameObject go = new GameObject("SeaDynamicAudio");
        SeaDynamicAudioController ctrl = go.AddComponent<SeaDynamicAudioController>();
        ctrl.InitializeIfNeeded();
        return ctrl;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeIfNeeded();
    }

    private void OnEnable()
    {
        VesselSelectionManager.VesselChanged += HandleVesselChanged;
    }

    private void OnDisable()
    {
        VesselSelectionManager.VesselChanged -= HandleVesselChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyClip(speedboatEngineClip);
        DestroyClip(usvEngineClip);
        DestroyClip(seaRushClip);
        DestroyClip(boostExtendClip);
        DestroyClip(shieldExtendClip);
        if (waveSlamClips != null)
        {
            for (int i = 0; i < waveSlamClips.Length; i++)
                DestroyClip(waveSlamClips[i]);
        }
    }

    private static void DestroyClip(AudioClip clip)
    {
        if (clip != null) Destroy(clip);
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        worldMovement = FindFirstObjectByType<WorldMovementManager>();
        planeController = FindFirstObjectByType<PlaneController>();
        speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();

        // Pre-bake seamless PCM loops & one-shots (works identically in WebGL & Editor!)
        speedboatEngineClip = SynthesizeSpeedboatEngineLoop(2.0f);
        usvEngineClip = SynthesizeUsvWaterjetLoop(2.0f);
        seaRushClip = SynthesizeSeaHullRushLoop(2.5f);
        waveSlamClips = new AudioClip[]
        {
            SynthesizeWaveSlamClip(0.46f, 101),
            SynthesizeWaveSlamClip(0.52f, 307)
        };
        boostExtendClip = SynthesizeExtendChime(isBoost: true);
        shieldExtendClip = SynthesizeExtendChime(isBoost: false);

        engineSource = CreateSource("EngineLoop", loop: true, volume: 0.08f);
        seaRushSource = CreateSource("SeaRushLoop", loop: true, volume: 0.04f);
        sfxSource = CreateSource("SeaSfxOneShot", loop: false, volume: 0.55f);

        currentAudioVessel = VesselSelectionManager.SelectedVessel;
        ApplyVesselEngineClip(currentAudioVessel);

        seaRushSource.clip = seaRushClip;
        seaRushSource.Play();
    }

    private AudioSource CreateSource(string childName, bool loop, float volume)
    {
        GameObject obj = new GameObject(childName);
        obj.transform.SetParent(transform, false);
        AudioSource src = obj.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f; // Clean 2D mix so stereo never phases with camera bob
        src.volume = volume;
        src.priority = 110;
        return src;
    }

    private void HandleVesselChanged(VesselType type)
    {
        if (!initialized) return;
        currentAudioVessel = type;
        ApplyVesselEngineClip(type);
    }

    private void ApplyVesselEngineClip(VesselType type)
    {
        if (engineSource == null) return;
        AudioClip targetClip = type == VesselType.USV ? usvEngineClip : speedboatEngineClip;
        if (engineSource.clip != targetClip)
        {
            engineSource.clip = targetClip;
            engineSource.Play();
        }
        else if (!engineSource.isPlaying)
        {
            engineSource.Play();
        }
    }

    private void Update()
    {
        if (!initialized || engineSource == null || seaRushSource == null)
            return;

        if (Time.timeScale <= 0.01f)
        {
            engineSource.volume = Mathf.MoveTowards(engineSource.volume, 0f, Time.unscaledDeltaTime * 2.5f);
            seaRushSource.volume = Mathf.MoveTowards(seaRushSource.volume, 0f, Time.unscaledDeltaTime * 2.5f);
            return;
        }

        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (planeController == null) planeController = FindFirstObjectByType<PlaneController>();
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();

        bool isPlaying = worldMovement != null && worldMovement.IsMovementEnabled;
        bool isUsv = currentAudioVessel == VesselType.USV;
        bool isBoosting = speedPowerUp != null && speedPowerUp.IsActive;

        float speedNorm = isPlaying ? Mathf.Clamp01(worldMovement.WorldSpeed / 22f) : 0f;
        float steerLoad = (isPlaying && planeController != null) ? Mathf.Abs(planeController.Input.x) : 0f;

        float dt = Time.deltaTime;
        float smooth = 1f - Mathf.Exp(-6.5f * dt);

        // Engine pitch & volume (subtle calm idle on Start Menu, energetic revving at sea, turbo surge on Boost)
        float targetEnginePitch;
        float targetEngineVol;
        if (!isPlaying)
        {
            targetEnginePitch = isUsv ? 0.72f : 0.66f;
            targetEngineVol = isUsv ? 0.055f : 0.065f;
        }
        else
        {
            float basePitch = isUsv
                ? Mathf.Lerp(0.84f, 1.24f, speedNorm)
                : Mathf.Lerp(0.82f, 1.38f, speedNorm);
            targetEnginePitch = basePitch + steerLoad * (isUsv ? 0.06f : 0.11f) + (isBoosting ? 0.14f : 0f);
            targetEngineVol = (isUsv ? 0.16f : 0.19f) + speedNorm * 0.07f + (isBoosting ? 0.05f : 0f);
        }

        engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetEnginePitch, smooth);
        engineSource.volume = Mathf.Lerp(engineSource.volume, targetEngineVol, smooth);

        // Sea hull-rush & foam spray hiss
        float targetSeaVol = isPlaying
            ? (0.085f + speedNorm * 0.12f + steerLoad * (isUsv ? 0.03f : 0.07f) + (isBoosting ? 0.05f : 0f))
            : 0.045f;
        float targetSeaPitch = isPlaying
            ? (0.85f + speedNorm * 0.35f + steerLoad * 0.12f)
            : 0.78f;

        seaRushSource.volume = Mathf.Lerp(seaRushSource.volume, targetSeaVol, smooth);
        seaRushSource.pitch = Mathf.Lerp(seaRushSource.pitch, targetSeaPitch, smooth);
    }

    public static void PlayWaveSlam(float intensity, bool isUsv)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null || ctrl.waveSlamClips == null || ctrl.waveSlamClips.Length == 0)
            return;

        AudioClip clip = ctrl.waveSlamClips[Random.Range(0, ctrl.waveSlamClips.Length)];
        ctrl.sfxSource.pitch = (isUsv ? 1.12f : 0.94f) + Random.Range(-0.08f, 0.08f);
        float vol = Mathf.Lerp(0.14f, isUsv ? 0.24f : 0.38f, Mathf.Clamp01(intensity));
        ctrl.sfxSource.PlayOneShot(clip, vol);
    }

    public static void PlayAbilityExtend(bool isBoost)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null) return;
        AudioClip clip = isBoost ? ctrl.boostExtendClip : ctrl.shieldExtendClip;
        if (clip != null)
        {
            ctrl.sfxSource.pitch = 1.0f;
            ctrl.sfxSource.PlayOneShot(clip, 0.34f);
        }
    }

    // =========================================================================
    // Procedural Seamless PCM Marine Synthesizers (Zero External Assets, WebGL Safe)
    // =========================================================================

    private static AudioClip SynthesizeSpeedboatEngineLoop(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        // Integer cycles over durationSec guarantee 100% click-free seamless loop!
        float f0 = 56f; // 112 cycles in 2.0s -> throaty twin-outboard V-hull tone
        float lp = 0f;
        uint rng = 1234567u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float w = 2f * Mathf.PI * f0 * t;

            // Twin slightly-detuned outboard cylinders + warm harmonic overtones
            float cyl = Mathf.Sin(w) * 0.42f
                      + Mathf.Sin(w * 2f + 0.3f) * 0.28f
                      + Mathf.Sin(w * 3f + 0.9f) * 0.14f
                      + Mathf.Sin(w * 1.5f) * 0.16f;

            // Gentle marine exhaust burble (4 Hz integer over 2.0s)
            float burble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4f * t);

            // Soft low-pass exhaust air noise
            float noise = NextSignedNoise(ref rng);
            lp += (noise - lp) * 0.08f;

            float sample = (cyl * burble + lp * 0.25f) * 0.62f;
            data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("SpeedboatEngine_PCM", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeUsvWaterjetLoop(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        // Sleek low-mid waterjet turbine hum + pressurized jet hiss
        float fTurb = 88f;
        float lp1 = 0f, lp2 = 0f;
        uint rng = 89101112u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float w = 2f * Mathf.PI * fTurb * t;

            float hum = Mathf.Sin(w) * 0.34f
                      + Mathf.Sin(w * 2f) * 0.18f
                      + Mathf.Sin(w * 0.5f) * 0.26f;

            // Band-passed pressurized waterjet stream
            float noise = NextSignedNoise(ref rng);
            lp1 += (noise - lp1) * 0.22f;
            lp2 += (lp1 - lp2) * 0.05f;
            float jetHiss = (lp1 - lp2) * 0.95f;

            float mod = 0.92f + 0.08f * Mathf.Sin(2f * Mathf.PI * 2f * t);
            data[i] = Mathf.Clamp((hum * mod + jetHiss * 0.45f) * 0.58f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("UsvWaterjet_PCM", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeSeaHullRushLoop(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        float lp1 = 0f, lp2 = 0f;
        uint rng = 42424242u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float noise = NextSignedNoise(ref rng);
            // Warm ocean spray & water shear spectrum (band-limited pink-ish water hiss)
            lp1 += (noise - lp1) * 0.26f;
            lp2 += (lp1 - lp2) * 0.035f;
            float waterBand = (lp1 - lp2) * 1.15f + lp2 * 0.55f;

            // Slow natural wave cadence (0.8 Hz = 2 full cycles in 2.5s)
            float swell = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.8f * t);
            data[i] = Mathf.Clamp(waterBand * swell * 0.65f, -0.95f, 0.95f);
        }

        // Short crossfade at loop seam so wrap-around is 100% seamless
        int fade = Mathf.Min(1024, n / 8);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            data[i] = Mathf.Lerp(data[n - fade + i], data[i], a);
        }

        AudioClip clip = AudioClip.Create("SeaHullRush_PCM", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeWaveSlamClip(float durationSec, uint seed)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        float lpSplash = 0f, hpPrev = 0f;
        uint rng = seed * 2654435761u + 17u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = t / durationSec;

            // 1. Hollow hull-water thump (drops rapidly from 115Hz -> 48Hz in first 90ms)
            float thumpEnv = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t / 0.008f);
            float thumpFreq = Mathf.Lerp(115f, 48f, Mathf.Clamp01(t / 0.12f));
            float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * thumpEnv * 0.68f;

            // 2. Crisp frothy splash spray burst (peaks at ~30ms, trails naturally into mist)
            float splashAttack = Mathf.Clamp01(t / 0.028f);
            float splashDecay = Mathf.Exp(-t * 5.8f) * (1f - norm * 0.35f);
            float noise = NextSignedNoise(ref rng);
            lpSplash += (noise - lpSplash) * Mathf.Lerp(0.45f, 0.16f, norm);
            float hiSplash = lpSplash - hpPrev * 0.55f;
            hpPrev = lpSplash;

            float sample = thump + hiSplash * splashAttack * splashDecay * 0.85f;
            data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create($"WaveSlam_{seed}", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeExtendChime(bool isBoost)
    {
        float dur = 0.24f;
        int n = Mathf.RoundToInt(SampleRate * dur);
        float[] data = new float[n];
        float fStart = isBoost ? 520f : 440f;
        float fEnd = isBoost ? 980f : 760f;
        float phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = t / dur;
            float freq = Mathf.Lerp(fStart, fEnd, norm * norm);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-norm * 4.2f);
            data[i] = (Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.20f) * env * 0.7f;
        }

        AudioClip clip = AudioClip.Create(isBoost ? "BoostExtendChime" : "ShieldExtendChime", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float NextSignedNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return ((state & 0x00FFFFFFu) / 8388607.5f) - 1f;
    }
}
