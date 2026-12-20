using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dynamic marine & tactical naval audio controller for Endless In Sea.
/// Uses real recorded, seamlessly crossfade-looped marine AudioClips serialized from Assets/Sounds/Sea/
/// (with automatic procedural PCM fallback only if a clip slot is unassigned — 100% WebGL2 & Editor safe):
/// - Distinct real Motorboat outboard roar (Speedboat) vs Naval Turbine/Ship hum (USV)
/// - Speed & carving-reactive real ocean waves / hull-rush ambience loop
/// - Subtle futuristic Energy Shield active hum (rises in urgency during final 2.5s warning)
/// - Multi-variation real water splash recordings on wave trough slams
/// - High-impact electric shockwave shatter when Energy Shield absorbs a sea mine or missile
/// - Crisp sci-fi power-up chimes for Shield / Speed Boost timer extension & naval radar Target Lock ping
/// </summary>
public class SeaDynamicAudioController : MonoBehaviour
{
    public static SeaDynamicAudioController Instance { get; private set; }

    private const int SampleRate = 22050;

    [Header("Real Marine Loops (Assets/Sounds/Sea)")]
    [SerializeField] private AudioClip speedboatEngineClip;
    [SerializeField] private AudioClip usvEngineClip;
    [SerializeField] private AudioClip seaRushClip;
    [SerializeField] private AudioClip shieldHumClip;

    [Header("Real Marine & Tactical One-Shots")]
    [SerializeField] private AudioClip[] waveSlamClips;
    [SerializeField] private AudioClip[] hullBumpClips;
    [SerializeField] private AudioClip hullRockScrapeClip;
    [SerializeField] private AudioClip hullHeavyCrunchClip;
    [SerializeField] private AudioClip shieldShatterClip;
    [SerializeField] private AudioClip shieldExtendClip;
    [SerializeField] private AudioClip boostExtendClip;
    [SerializeField] private AudioClip targetLockPingClip;

    private AudioSource engineSource;
    private AudioSource engineBodySource;
    private AudioSource seaRushSource;
    private AudioSource shieldHumSource;
    private AudioSource sfxSource;

    private AudioClip synthSpeedboatBodyClip;
    private AudioClip synthUsvBodyClip;

    private readonly List<AudioClip> runtimeSynthesizedClips = new List<AudioClip>();

    private WorldMovementManager worldMovement;
    private PlaneController planeController;
    private SpeedPowerUpController speedPowerUp;
    private ShieldController shieldController;
    private VesselType currentAudioVessel = VesselType.Speedboat;
    private bool initialized;
    private float nextLockPingAllowedTime;
    private float nextHullBumpAllowedTime;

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

        // Only destroy clips synthesized at runtime — never destroy serialized asset clips!
        for (int i = 0; i < runtimeSynthesizedClips.Count; i++)
        {
            if (runtimeSynthesizedClips[i] != null)
                Destroy(runtimeSynthesizedClips[i]);
        }
        runtimeSynthesizedClips.Clear();
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        worldMovement = FindFirstObjectByType<WorldMovementManager>();
        planeController = FindFirstObjectByType<PlaneController>();
        speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();
        shieldController = FindFirstObjectByType<ShieldController>();

        // Preload any serialized real recordings; synthesize fallback only if a slot is empty
        EnsureClipOrFallback(ref speedboatEngineClip, () => SynthesizeSpeedboatEngineLoop(2.0f));
        EnsureClipOrFallback(ref usvEngineClip, () => SynthesizeUsvWaterjetLoop(2.0f));
        EnsureClipOrFallback(ref seaRushClip, () => SynthesizeSeaHullRushLoop(2.5f));
        PreloadClip(shieldHumClip);
        PreloadClip(shieldShatterClip);
        PreloadClip(targetLockPingClip);

        if (waveSlamClips == null || waveSlamClips.Length == 0)
        {
            waveSlamClips = new AudioClip[]
            {
                RegisterSynth(SynthesizeWaveSlamClip(0.46f, 101)),
                RegisterSynth(SynthesizeWaveSlamClip(0.52f, 307))
            };
        }
        else
        {
            for (int i = 0; i < waveSlamClips.Length; i++)
                PreloadClip(waveSlamClips[i]);
        }

        EnsureClipOrFallback(ref boostExtendClip, () => SynthesizeExtendChime(isBoost: true));
        EnsureClipOrFallback(ref shieldExtendClip, () => SynthesizeExtendChime(isBoost: false));

        if (hullBumpClips == null || hullBumpClips.Length == 0)
        {
            hullBumpClips = new AudioClip[] { RegisterSynth(SynthesizeHullBumpFallback(0.32f)) };
        }
        else
        {
            for (int i = 0; i < hullBumpClips.Length; i++)
                PreloadClip(hullBumpClips[i]);
        }
        PreloadClip(hullRockScrapeClip);
        PreloadClip(hullHeavyCrunchClip);

        // Layered low-mid harmonic engine body so Speedboat twin-outboard & USV waterjet are loud & felt!
        synthSpeedboatBodyClip = RegisterSynth(SynthesizeSpeedboatEngineLoop(2.0f));
        synthUsvBodyClip = RegisterSynth(SynthesizeUsvWaterjetLoop(2.0f));

        engineSource = CreateSource("EngineLoop", loop: true, volume: 0.52f, priority: 40);
        engineBodySource = CreateSource("EngineBodySubLoop", loop: true, volume: 0.24f, priority: 45);
        seaRushSource = CreateSource("SeaRushLoop", loop: true, volume: 0.12f, priority: 100);
        shieldHumSource = CreateSource("ShieldHumLoop", loop: true, volume: 0f, priority: 105);
        sfxSource = CreateSource("SeaSfxOneShot", loop: false, volume: 0.92f, priority: 60);

        currentAudioVessel = VesselSelectionManager.SelectedVessel;
        ApplyVesselEngineClip(currentAudioVessel);

        seaRushSource.clip = seaRushClip;
        seaRushSource.Play();

        if (shieldHumClip != null)
        {
            shieldHumSource.clip = shieldHumClip;
            shieldHumSource.Play();
        }
    }

    private void EnsureClipOrFallback(ref AudioClip slot, System.Func<AudioClip> synthFactory)
    {
        if (slot != null)
        {
            PreloadClip(slot);
            return;
        }
        slot = RegisterSynth(synthFactory());
    }

    private AudioClip RegisterSynth(AudioClip clip)
    {
        if (clip != null) runtimeSynthesizedClips.Add(clip);
        return clip;
    }

    private static void PreloadClip(AudioClip clip)
    {
        if (clip != null && clip.loadState != AudioDataLoadState.Loaded)
            clip.LoadAudioData();
    }

    private AudioSource CreateSource(string childName, bool loop, float volume, int priority)
    {
        GameObject obj = new GameObject(childName);
        obj.transform.SetParent(transform, false);
        AudioSource src = obj.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.volume = volume;
        src.priority = priority;
        return src;
    }

    private void HandleVesselChanged(VesselType type)
    {
        if (!initialized) return;
        bool changed = currentAudioVessel != type;
        currentAudioVessel = type;
        ApplyVesselEngineClip(type);

        // Instant energetic rev-up kick when switching vessels on Start Menu so player clearly hears the difference!
        if (changed && engineSource != null)
        {
            engineSource.pitch = type == VesselType.USV ? 1.06f : 1.16f;
            engineSource.volume = 0.92f;
            if (engineBodySource != null)
            {
                engineBodySource.pitch = engineSource.pitch;
                engineBodySource.volume = 0.44f;
            }
        }
    }

    private void ApplyVesselEngineClip(VesselType type)
    {
        if (engineSource != null)
        {
            AudioClip targetClip = type == VesselType.USV ? usvEngineClip : speedboatEngineClip;
            if (targetClip != null)
            {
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
        }

        if (engineBodySource != null)
        {
            AudioClip bodyClip = type == VesselType.USV ? synthUsvBodyClip : synthSpeedboatBodyClip;
            if (bodyClip != null)
            {
                if (engineBodySource.clip != bodyClip)
                {
                    engineBodySource.clip = bodyClip;
                    engineBodySource.Play();
                }
                else if (!engineBodySource.isPlaying)
                {
                    engineBodySource.Play();
                }
            }
        }
    }

    private void Update()
    {
        if (!initialized || engineSource == null || seaRushSource == null)
            return;

        if (Time.timeScale <= 0.01f)
        {
            float fade = Time.unscaledDeltaTime * 3.0f;
            engineSource.volume = Mathf.MoveTowards(engineSource.volume, 0f, fade);
            if (engineBodySource != null)
                engineBodySource.volume = Mathf.MoveTowards(engineBodySource.volume, 0f, fade);
            seaRushSource.volume = Mathf.MoveTowards(seaRushSource.volume, 0f, fade);
            if (shieldHumSource != null)
                shieldHumSource.volume = Mathf.MoveTowards(shieldHumSource.volume, 0f, fade);
            return;
        }

        // WebGL autoplay unlock recovery: ensure continuous loops resume once user interacts
        if (engineSource.clip != null && !engineSource.isPlaying)
            engineSource.Play();
        if (engineBodySource != null && engineBodySource.clip != null && !engineBodySource.isPlaying)
            engineBodySource.Play();
        if (seaRushSource.clip != null && !seaRushSource.isPlaying)
            seaRushSource.Play();
        if (shieldHumSource != null && shieldHumSource.clip != null && !shieldHumSource.isPlaying)
            shieldHumSource.Play();

        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (planeController == null) planeController = FindFirstObjectByType<PlaneController>();
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();
        if (shieldController == null) shieldController = FindFirstObjectByType<ShieldController>();

        bool isPlaying = worldMovement != null && worldMovement.IsMovementEnabled;
        bool isUsv = currentAudioVessel == VesselType.USV;
        bool isBoosting = speedPowerUp != null && speedPowerUp.IsActive;
        bool shieldActive = isPlaying && shieldController != null && shieldController.IsActive;

        float speedNorm = isPlaying ? Mathf.Clamp01(worldMovement.WorldSpeed / 22f) : 0f;
        float steerLoad = (isPlaying && planeController != null) ? Mathf.Abs(planeController.Input.x) : 0f;

        float dt = Time.deltaTime;
        float smooth = 1f - Mathf.Exp(-6.5f * dt);

        // 1. Loud, Punchy, Distinct Vessel Engine Acoustics (dual-layered real recording + low-mid body):
        //    - Speedboat (قایق تندرو): throaty twin-outboard roar + responsive RPM sweep on turns & Boost
        //    - USV (شهپاد): deep muscular stealth waterjet/turbine thrust + pressurized jet surge
        float targetEnginePitch;
        float targetEngineVol;
        float targetBodyVol;
        if (!isPlaying)
        {
            targetEnginePitch = isUsv ? 0.88f : 0.80f;
            targetEngineVol = isUsv ? 0.48f : 0.56f;
            targetBodyVol = isUsv ? 0.22f : 0.26f;
        }
        else if (isUsv)
        {
            targetEnginePitch = Mathf.Lerp(0.92f, 1.24f, speedNorm) + steerLoad * 0.06f + (isBoosting ? 0.16f : 0f);
            targetEngineVol = Mathf.Clamp01(0.80f + speedNorm * 0.14f + steerLoad * 0.05f + (isBoosting ? 0.08f : 0f));
            targetBodyVol = Mathf.Clamp01(0.38f + speedNorm * 0.14f + steerLoad * 0.05f + (isBoosting ? 0.08f : 0f));
        }
        else
        {
            targetEnginePitch = Mathf.Lerp(0.86f, 1.46f, speedNorm) + steerLoad * 0.18f + (isBoosting ? 0.24f : 0f);
            targetEngineVol = Mathf.Clamp01(0.88f + speedNorm * 0.10f + steerLoad * 0.05f + (isBoosting ? 0.08f : 0f));
            targetBodyVol = Mathf.Clamp01(0.42f + speedNorm * 0.14f + steerLoad * 0.07f + (isBoosting ? 0.10f : 0f));
        }

        float engineSmooth = 1f - Mathf.Exp((isUsv ? -5.2f : -8.5f) * dt);
        engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetEnginePitch, engineSmooth);
        engineSource.volume = Mathf.Lerp(engineSource.volume, targetEngineVol, smooth);

        if (engineBodySource != null)
        {
            engineBodySource.pitch = Mathf.Lerp(engineBodySource.pitch, targetEnginePitch * (isUsv ? 0.96f : 0.92f), engineSmooth);
            engineBodySource.volume = Mathf.Lerp(engineBodySource.volume, targetBodyVol, smooth);
        }

        // 2. Real ocean surf & hull-rush ambience (kept comfortably below vessel engines so motors shine!)
        float targetSeaVol = isPlaying
            ? ((isUsv ? 0.15f : 0.20f) + speedNorm * (isUsv ? 0.11f : 0.15f) + steerLoad * (isUsv ? 0.03f : 0.08f) + (isBoosting ? 0.05f : 0f))
            : 0.12f;
        float targetSeaPitch = isPlaying
            ? ((isUsv ? 0.96f : 0.88f) + speedNorm * 0.26f + steerLoad * (isUsv ? 0.06f : 0.12f))
            : 0.86f;

        seaRushSource.volume = Mathf.Lerp(seaRushSource.volume, targetSeaVol, smooth);
        seaRushSource.pitch = Mathf.Lerp(seaRushSource.pitch, targetSeaPitch, smooth);

        // 3. Tactical Energy Shield hum (subtle continuous shimmer; pulses faster during final 2.5s warning)
        if (shieldHumSource != null && shieldHumSource.clip != null)
        {
            float targetShieldVol = 0f;
            float targetShieldPitch = 1.0f;
            if (shieldActive)
            {
                bool warning = shieldController.RemainingTime <= 2.5f;
                float warnPulse = warning ? (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 12f))) : 1.0f;
                targetShieldVol = 0.20f * warnPulse;
                targetShieldPitch = warning
                    ? (1.14f + 0.08f * Mathf.Sin(Time.time * 12f))
                    : (0.96f + speedNorm * 0.10f);
            }
            shieldHumSource.volume = Mathf.Lerp(shieldHumSource.volume, targetShieldVol, smooth);
            shieldHumSource.pitch = Mathf.Lerp(shieldHumSource.pitch, targetShieldPitch, smooth);
        }
    }

    public static void PlayWaveSlam(float intensity, bool isUsv)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null || ctrl.waveSlamClips == null || ctrl.waveSlamClips.Length == 0)
            return;

        AudioClip clip = ctrl.waveSlamClips[Random.Range(0, ctrl.waveSlamClips.Length)];
        if (clip == null) return;

        ctrl.sfxSource.pitch = (isUsv ? 1.08f : 0.95f) + Random.Range(-0.08f, 0.08f);
        float vol = Mathf.Lerp(0.38f, isUsv ? 0.62f : 0.86f, Mathf.Clamp01(intensity));
        ctrl.sfxSource.PlayOneShot(clip, vol);
    }

    public static void PlayShieldShatter()
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null || ctrl.shieldShatterClip == null)
            return;

        ctrl.sfxSource.pitch = 1.0f + Random.Range(-0.04f, 0.04f);
        ctrl.sfxSource.PlayOneShot(ctrl.shieldShatterClip, 0.85f);
    }

    public static void PlayAbilityExtend(bool isBoost)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null) return;
        AudioClip clip = isBoost ? ctrl.boostExtendClip : ctrl.shieldExtendClip;
        if (clip != null)
        {
            ctrl.sfxSource.pitch = 1.0f;
            ctrl.sfxSource.PlayOneShot(clip, 0.62f);
        }
    }

    public static void PlayTargetLockPing(bool locked)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null || ctrl.targetLockPingClip == null)
            return;

        if (Time.time < ctrl.nextLockPingAllowedTime)
            return;
        ctrl.nextLockPingAllowedTime = Time.time + 0.65f;

        ctrl.sfxSource.pitch = locked ? 1.15f : 0.94f;
        ctrl.sfxSource.PlayOneShot(ctrl.targetLockPingClip, locked ? 0.55f : 0.36f);
    }

    /// <summary>
    /// Non-lethal hull collision / bump / rocky coastline scrape sound (island deflections, channel bounces).
    /// Rate-limited so continuous grazing sounds natural and physical without audio spam.
    /// </summary>
    public static void PlayHullBump(float intensity, bool isRockScrape, bool isUsv)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null)
            return;

        if (Time.time < ctrl.nextHullBumpAllowedTime)
            return;
        ctrl.nextHullBumpAllowedTime = Time.time + 0.34f;

        float k = Mathf.Clamp01(intensity);
        if (ctrl.hullBumpClips != null && ctrl.hullBumpClips.Length > 0)
        {
            // USV favors metallic hull ring (index 1 if available); Speedboat favors fiberglass/wood hull thud (index 0)
            int idx = (isUsv && ctrl.hullBumpClips.Length > 1) ? 1 : 0;
            if (Random.value < 0.30f) idx = Random.Range(0, ctrl.hullBumpClips.Length);
            AudioClip bump = ctrl.hullBumpClips[idx];
            if (bump != null)
            {
                ctrl.sfxSource.pitch = (isUsv ? 0.92f : 1.04f) + Random.Range(-0.08f, 0.08f);
                ctrl.sfxSource.PlayOneShot(bump, Mathf.Lerp(0.55f, 0.96f, k));
            }
        }

        if (isRockScrape && ctrl.hullRockScrapeClip != null)
        {
            ctrl.sfxSource.pitch = Random.Range(0.92f, 1.10f);
            ctrl.sfxSource.PlayOneShot(ctrl.hullRockScrapeClip, Mathf.Lerp(0.45f, 0.85f, k));
        }

        PlayWaveSlam(k * 0.72f, isUsv);
    }

    /// <summary>Heavy metallic hull impact crunch for Shield-absorbed collisions (non-lethal high-impact hit).</summary>
    public static void PlayHullHeavyImpact(bool isUsv)
    {
        SeaDynamicAudioController ctrl = EnsureInstance();
        if (ctrl == null || ctrl.sfxSource == null)
            return;

        AudioClip clip = ctrl.hullHeavyCrunchClip != null
            ? ctrl.hullHeavyCrunchClip
            : (ctrl.hullBumpClips != null && ctrl.hullBumpClips.Length > 0 ? ctrl.hullBumpClips[0] : null);
        if (clip != null)
        {
            ctrl.sfxSource.pitch = (isUsv ? 0.88f : 0.98f) + Random.Range(-0.05f, 0.05f);
            ctrl.sfxSource.PlayOneShot(clip, 0.95f);
        }
    }

    private static AudioClip SynthesizeHullBumpFallback(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        uint rng = 773311u;
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 14f);
            float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 48f, t / durationSec) * t) * env;
            float noise = NextSignedNoise(ref rng);
            lp += (noise - lp) * 0.20f;
            data[i] = Mathf.Clamp((thud * 0.78f + lp * env * 0.45f), -0.95f, 0.95f);
        }
        AudioClip clip = AudioClip.Create("HullBump_FallbackPCM", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // =========================================================================
    // Fallback Procedural Seamless PCM Synthesizers (used ONLY if asset slot is null)
    // =========================================================================

    private static AudioClip SynthesizeSpeedboatEngineLoop(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        float f0 = 56f;
        float lp = 0f;
        uint rng = 1234567u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float w = 2f * Mathf.PI * f0 * t;
            float cyl = Mathf.Sin(w) * 0.42f + Mathf.Sin(w * 2f + 0.3f) * 0.28f + Mathf.Sin(w * 3f + 0.9f) * 0.14f + Mathf.Sin(w * 1.5f) * 0.16f;
            float burble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4f * t);
            float noise = NextSignedNoise(ref rng);
            lp += (noise - lp) * 0.08f;
            data[i] = Mathf.Clamp((cyl * burble + lp * 0.25f) * 0.62f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("SpeedboatEngine_FallbackPCM", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeUsvWaterjetLoop(float durationSec)
    {
        int n = Mathf.RoundToInt(SampleRate * durationSec);
        float[] data = new float[n];
        float fTurb = 88f;
        float lp1 = 0f, lp2 = 0f;
        uint rng = 89101112u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float w = 2f * Mathf.PI * fTurb * t;
            float hum = Mathf.Sin(w) * 0.34f + Mathf.Sin(w * 2f) * 0.18f + Mathf.Sin(w * 0.5f) * 0.26f;
            float noise = NextSignedNoise(ref rng);
            lp1 += (noise - lp1) * 0.22f;
            lp2 += (lp1 - lp2) * 0.05f;
            float jetHiss = (lp1 - lp2) * 0.95f;
            float mod = 0.92f + 0.08f * Mathf.Sin(2f * Mathf.PI * 2f * t);
            data[i] = Mathf.Clamp((hum * mod + jetHiss * 0.45f) * 0.58f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("UsvWaterjet_FallbackPCM", n, 1, SampleRate, false);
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
            lp1 += (noise - lp1) * 0.26f;
            lp2 += (lp1 - lp2) * 0.035f;
            float waterBand = (lp1 - lp2) * 1.15f + lp2 * 0.55f;
            float swell = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.8f * t);
            data[i] = Mathf.Clamp(waterBand * swell * 0.65f, -0.95f, 0.95f);
        }

        int fade = Mathf.Min(1024, n / 8);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            data[i] = Mathf.Lerp(data[n - fade + i], data[i], a);
        }

        AudioClip clip = AudioClip.Create("SeaHullRush_FallbackPCM", n, 1, SampleRate, false);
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
            float thumpEnv = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t / 0.008f);
            float thumpFreq = Mathf.Lerp(115f, 48f, Mathf.Clamp01(t / 0.12f));
            float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * thumpEnv * 0.68f;
            float splashAttack = Mathf.Clamp01(t / 0.028f);
            float splashDecay = Mathf.Exp(-t * 5.8f) * (1f - norm * 0.35f);
            float noise = NextSignedNoise(ref rng);
            lpSplash += (noise - lpSplash) * Mathf.Lerp(0.45f, 0.16f, norm);
            float hiSplash = lpSplash - hpPrev * 0.55f;
            hpPrev = lpSplash;
            data[i] = Mathf.Clamp(thump + hiSplash * splashAttack * splashDecay * 0.85f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create($"WaveSlam_Fallback_{seed}", n, 1, SampleRate, false);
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

        AudioClip clip = AudioClip.Create(isBoost ? "BoostExtend_Fallback" : "ShieldExtend_Fallback", n, 1, SampleRate, false);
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
