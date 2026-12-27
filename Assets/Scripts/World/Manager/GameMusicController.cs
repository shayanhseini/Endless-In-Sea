using System.Collections;
using UnityEngine;

public class GameMusicController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource waitingSource;
    [SerializeField] private AudioSource gameSource;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)]
    private float waitingVolume = 0.48f;

    [SerializeField, Range(0f, 1f)]
    private float gameVolume = 0.74f;

    [Header("Crossfade & Pause Ducking")]
    [SerializeField] private float fadeDuration = 1.0f;
    [SerializeField, Range(0.05f, 1f)] private float pauseDuckFactor = 0.32f;

    private Coroutine crossfadeCoroutine;
    private bool inGameplayState;

    private void Awake()
    {
        inGameplayState = false;

        if (waitingSource != null && waitingSource.clip != null)
        {
            if (waitingSource.clip.loadState != AudioDataLoadState.Loaded)
                waitingSource.clip.LoadAudioData();
            waitingSource.volume = waitingVolume;
            waitingSource.loop = true;
            waitingSource.Play();
        }

        if (gameSource != null && gameSource.clip != null)
        {
            if (gameSource.clip.loadState != AudioDataLoadState.Loaded)
                gameSource.clip.LoadAudioData();
            gameSource.volume = 0f;
            gameSource.loop = true;
            gameSource.Stop();
        }
    }

    private void Update()
    {
        AudioSource active = inGameplayState ? gameSource : waitingSource;
        float baseTargetVol = inGameplayState ? gameVolume : waitingVolume;
        bool isPaused = Time.timeScale <= 0.01f;

        if (active == null || active.clip == null)
            return;

        if (isPaused)
        {
            // Smoothly duck background music while Pause Menu is open instead of hard cutting or staying loud
            if (crossfadeCoroutine == null && active.isPlaying)
            {
                float duckedVol = baseTargetVol * pauseDuckFactor;
                active.volume = Mathf.MoveTowards(active.volume, duckedVol, Time.unscaledDeltaTime * 2.2f);
            }
            return;
        }

        // WebGL autoplay unlock recovery: ensure whichever track belongs to the current state actually plays
        // once the user interacts with the page (browsers block Play() called during Awake before click).
        if (!active.isPlaying)
            active.Play();

        if (crossfadeCoroutine == null && Mathf.Abs(active.volume - baseTargetVol) > 0.004f)
        {
            active.volume = Mathf.MoveTowards(active.volume, baseTargetVol, Time.unscaledDeltaTime * 2.4f);
        }
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += SwitchToGameMusic;
        GameEvents.GameOver += SwitchToWaitingMusic;
        GameEvents.Victory += OnStage1VictoryMusic;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= SwitchToGameMusic;
        GameEvents.GameOver -= SwitchToWaitingMusic;
        GameEvents.Victory -= OnStage1VictoryMusic;
    }

    private void OnStage1VictoryMusic()
    {
        // Keep epic gameplay music rolling seamlessly into Stage 2 (Shahed-136 mission)!
        if (!inGameplayState)
            SwitchToGameMusic();
    }

    public void SwitchToGameMusic()
    {
        inGameplayState = true;
        Crossfade(waitingSource, gameSource, waitingVolume, gameVolume);
    }

    public void SwitchToWaitingMusic()
    {
        inGameplayState = false;
        Crossfade(gameSource, waitingSource, gameVolume, waitingVolume);
    }

    private void Crossfade(AudioSource from, AudioSource to, float fromVolume, float toVolume)
    {
        if (crossfadeCoroutine != null)
            StopCoroutine(crossfadeCoroutine);

        crossfadeCoroutine = StartCoroutine(CrossfadeCoroutine(from, to, fromVolume, toVolume));
    }

    private IEnumerator CrossfadeCoroutine(AudioSource from, AudioSource to, float fromVolume, float toVolume)
    {
        if (to != null && to.clip != null)
        {
            if (to.clip.loadState != AudioDataLoadState.Loaded)
                to.clip.LoadAudioData();
            to.loop = true;
            if (!to.isPlaying)
                to.Play();
        }

        float startFromVolume = from != null ? from.volume : 0f;
        float startToVolume = to != null ? to.volume : 0f;
        float elapsed = 0f;
        float dur = Mathf.Max(0.1f, fadeDuration);

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));

            if (from != null) from.volume = Mathf.Lerp(startFromVolume, 0f, t);
            if (to != null) to.volume = Mathf.Lerp(startToVolume, toVolume, t);

            yield return null;
        }

        if (from != null)
        {
            from.volume = 0f;
            from.Stop();
        }

        if (to != null)
        {
            to.volume = toVolume;
            if (!to.isPlaying && to.clip != null)
                to.Play();
        }

        crossfadeCoroutine = null;
    }
}
