using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Clean, self-contained greyscale Tactical Naval UI for Endless In Sea.
/// Replaces the legacy flying-game UI completely:
/// - Start screen: Vessel selection (USV / Speedboat) with live stat bars, difficulty selector, launch button
/// - Gameplay HUD: Speed, distance, score, mission progress bar, missile warning, shield/boost pills, rudder & roll meter
/// - Pause & End (Game Over / Victory) panels with Restart & Change Vessel actions
/// </summary>
public class SeaUIController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private SaveManager saveManager;
    [SerializeField] private WorldMovementManager worldMovement;
    [SerializeField] private DifficultyManager difficultyManager;
    [SerializeField] private CameraTransitionController cameraTransition;
    [SerializeField] private PlaneController playerController;
    [SerializeField] private ShieldController shieldController;
    [SerializeField] private SpeedPowerUpController speedPowerUpController;
    [SerializeField] private GameAudioController audioController;

    [Header("Root Panels")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private CanvasGroup startCanvasGroup;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject endPanel;

    [Header("Start Panel — Records")]
    [SerializeField] private TMP_Text startBestDistanceText;
    [SerializeField] private TMP_Text startTotalScoreText;

    [Header("Start Panel — Vessel Cards")]
    [SerializeField] private Button usvCardButton;
    [SerializeField] private Image usvCardBg;
    [SerializeField] private Image usvCardAccent;
    [SerializeField] private TMP_Text usvCardTitle;
    [SerializeField] private TMP_Text usvCardSub;

    [SerializeField] private Button speedboatCardButton;
    [SerializeField] private Image speedboatCardBg;
    [SerializeField] private Image speedboatCardAccent;
    [SerializeField] private TMP_Text speedboatCardTitle;
    [SerializeField] private TMP_Text speedboatCardSub;

    [Header("Start Panel — Stat Bars")]
    [SerializeField] private Image speedStatFill;
    [SerializeField] private Image agilityStatFill;
    [SerializeField] private Image stabilityStatFill;
    [SerializeField] private TMP_Text vesselSummaryText;

    [Header("Start Panel — Difficulty")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button normalButton;
    [SerializeField] private Button hardButton;
    [SerializeField] private Image easyBg;
    [SerializeField] private Image normalBg;
    [SerializeField] private Image hardBg;
    [SerializeField] private TMP_Text easyLabel;
    [SerializeField] private TMP_Text normalLabel;
    [SerializeField] private TMP_Text hardLabel;

    [Header("Start Panel — Launch")]
    [SerializeField] private Button launchButton;

    [Header("HUD — Telemetry")]
    [SerializeField] private TMP_Text hudVesselBadge;
    [SerializeField] private TMP_Text hudSpeedValue;
    [SerializeField] private TMP_Text hudDistanceValue;
    [SerializeField] private TMP_Text hudScoreValue;

    [Header("HUD — Mission Progress & Warning")]
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform progressMarker;
    [SerializeField] private float progressTrackWidth = 480f;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject warningBanner;
    [SerializeField] private Image warningBannerBg;

    [Header("HUD — Status Pills & Pause")]
    [SerializeField] private Image shieldPillBg;
    [SerializeField] private TMP_Text shieldPillText;
    [SerializeField] private Image boostPillBg;
    [SerializeField] private TMP_Text boostPillText;
    [SerializeField] private Button pauseButton;

    [Header("HUD — Rudder & Roll Indicator")]
    [SerializeField] private RectTransform rudderNeedle;
    [SerializeField] private float rudderHalfTrack = 110f;
    [SerializeField] private TMP_Text rollAngleText;

    [Header("Pause Panel")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMenuButton;

    [Header("End Panel (Victory / Game Over)")]
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endSubtitleText;
    [SerializeField] private TMP_Text endVesselText;
    [SerializeField] private TMP_Text endDistanceText;
    [SerializeField] private TMP_Text endScoreText;
    [SerializeField] private TMP_Text endBestText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button changeVesselButton;

    // Greyscale palette
    private static readonly Color ActiveFill = new Color(0.90f, 0.91f, 0.93f, 0.98f);
    private static readonly Color InactiveFill = new Color(0.16f, 0.17f, 0.19f, 0.90f);
    private static readonly Color ActiveText = new Color(0.08f, 0.09f, 0.11f, 1f);
    private static readonly Color InactiveText = new Color(0.84f, 0.86f, 0.88f, 1f);
    private static readonly Color ActiveSubText = new Color(0.24f, 0.26f, 0.29f, 1f);
    private static readonly Color InactiveSubText = new Color(0.58f, 0.60f, 0.64f, 1f);
    private static readonly Color AccentOn = new Color(1f, 1f, 1f, 1f);
    private static readonly Color AccentOff = new Color(0.32f, 0.34f, 0.37f, 0.5f);

    private bool isPaused;
    private bool isLaunching;
    private float targetSpeedStat = 0.92f;
    private float targetAgilityStat = 0.95f;
    private float targetStabilityStat = 0.58f;

    private long lastSpeedShown = long.MinValue;
    private long lastDistShown = long.MinValue;
    private int lastSecShown = int.MinValue;
    private int lastRollShown = int.MinValue;

    private Coroutine warningCoroutine;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        ResolveReferences();
        BindButtons();

        isPaused = false;
        isLaunching = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (warningBanner != null) warningBanner.SetActive(false);

        if (GameManager.AutoRestartNextRound)
        {
            SetStartVisible(false);
            SetHudVisible(true);
        }
        else
        {
            SetStartVisible(true);
            SetHudVisible(false);
        }

        UpdateScore(0);
        UpdateShieldVisual(false);
        UpdateBoostVisual(false);
    }

    private void Start()
    {
        RefreshRecords();
        RefreshVesselUI(VesselSelectionManager.SelectedVessel);
        RefreshDifficultyUI();
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += HandleGameStarted;
        GameEvents.GameOver += HandleGameOver;
        GameEvents.Victory += HandleVictory;
        GameEvents.ScoreChanged += UpdateScore;
        GameEvents.ShieldActivated += HandleShieldOn;
        GameEvents.ShieldDeactivated += HandleShieldOff;
        GameEvents.SpeedBoostActivated += HandleBoostOn;
        GameEvents.SpeedBoostDeactivated += HandleBoostOff;
        GameEvents.LaunchMissile += HandleMissileWarning;
        VesselSelectionManager.VesselChanged += RefreshVesselUI;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= HandleGameStarted;
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.Victory -= HandleVictory;
        GameEvents.ScoreChanged -= UpdateScore;
        GameEvents.ShieldActivated -= HandleShieldOn;
        GameEvents.ShieldDeactivated -= HandleShieldOff;
        GameEvents.SpeedBoostActivated -= HandleBoostOn;
        GameEvents.SpeedBoostDeactivated -= HandleBoostOff;
        GameEvents.LaunchMissile -= HandleMissileWarning;
        VesselSelectionManager.VesselChanged -= RefreshVesselUI;
    }

    private void ResolveReferences()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (saveManager == null) saveManager = FindFirstObjectByType<SaveManager>();
        if (worldMovement == null) worldMovement = FindFirstObjectByType<WorldMovementManager>();
        if (difficultyManager == null) difficultyManager = FindFirstObjectByType<DifficultyManager>();
        if (cameraTransition == null) cameraTransition = FindFirstObjectByType<CameraTransitionController>();
        if (playerController == null) playerController = FindFirstObjectByType<PlaneController>();
        if (playerController != null)
        {
            if (shieldController == null) shieldController = playerController.GetComponent<ShieldController>();
            if (speedPowerUpController == null) speedPowerUpController = playerController.GetComponent<SpeedPowerUpController>();
        }
        if (audioController == null) audioController = FindFirstObjectByType<GameAudioController>();
    }

    private void BindButtons()
    {
        if (usvCardButton != null)
            usvCardButton.onClick.AddListener(() => SelectVessel(VesselType.USV));

        if (speedboatCardButton != null)
            speedboatCardButton.onClick.AddListener(() => SelectVessel(VesselType.Speedboat));

        if (easyButton != null)
            easyButton.onClick.AddListener(() => SelectDifficulty(0));

        if (normalButton != null)
            normalButton.onClick.AddListener(() => SelectDifficulty(1));

        if (hardButton != null)
            hardButton.onClick.AddListener(() => SelectDifficulty(2));

        if (launchButton != null)
            launchButton.onClick.AddListener(StartGame);

        if (pauseButton != null)
            pauseButton.onClick.AddListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(() => SetPaused(false));

        if (pauseRestartButton != null)
            pauseRestartButton.onClick.AddListener(OnPlayAgainClicked);

        if (pauseMenuButton != null)
            pauseMenuButton.onClick.AddListener(OnChangeVesselClicked);

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);

        if (changeVesselButton != null)
            changeVesselButton.onClick.AddListener(OnChangeVesselClicked);
    }

    private void Update()
    {
        AnimateStatBars();
        HandleKeyboardShortcuts();

        if (gameManager != null && gameManager.State == GameState.Playing && !isPaused)
        {
            UpdateTelemetry();
        }
    }

    private void HandleKeyboardShortcuts()
    {
        if (Keyboard.current == null || gameManager == null)
            return;

        if (gameManager.State == GameState.Waiting && !isLaunching)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                StartGame();
            }
        }
        else if (gameManager.State == GameState.Playing)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }
    }

    // =========================================================================
    // Actions
    // =========================================================================

    public void StartGame()
    {
        if (isLaunching)
            return;

        isLaunching = true;
        PlayClickSound();

        if (launchButton != null)
            launchButton.interactable = false;

        if (cameraTransition != null)
        {
            cameraTransition.StartGameTransition();
        }
        else if (gameManager != null)
        {
            gameManager.StartGame();
        }
    }

    public void StartAutoRestartGame()
    {
        isLaunching = true;
        SetPaused(false);
        SetStartVisible(false);
        if (endPanel != null) endPanel.SetActive(false);
        SetHudVisible(true);

        if (cameraTransition != null)
            cameraTransition.SnapToGameplay();

        if (gameManager != null)
            gameManager.StartGame();
    }

    private void SelectVessel(VesselType type)
    {
        PlayClickSound();
        if (VesselSelectionManager.Instance != null)
            VesselSelectionManager.Instance.SelectVessel(type);
        else
            RefreshVesselUI(type);
    }

    private void SelectDifficulty(int level)
    {
        PlayClickSound();
        if (difficultyManager != null)
        {
            difficultyManager.SetDifficulty(level);
        }
        else
        {
            PlayerPrefs.SetInt("GameDifficulty", Mathf.Clamp(level, 0, 2));
            PlayerPrefs.Save();
        }
        RefreshDifficultyUI();
    }

    public void TogglePause()
    {
        if (gameManager == null || gameManager.State != GameState.Playing)
            return;

        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel != null)
            pausePanel.SetActive(isPaused);
    }

    private void OnPlayAgainClicked()
    {
        PlayClickSound();
        SetPaused(false);
        if (gameManager != null)
            gameManager.RestartImmediate();
    }

    private void OnChangeVesselClicked()
    {
        PlayClickSound();
        SetPaused(false);
        if (gameManager != null)
            gameManager.ReturnToMenu();
    }

    private void PlayClickSound()
    {
        if (audioController != null)
            audioController.PlayButtonSound();
    }

    // =========================================================================
    // Event Handlers
    // =========================================================================

    private void HandleGameStarted()
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(TransitionToHud());

        RefreshVesselBadge(VesselSelectionManager.SelectedVessel);
    }

    private void HandleGameOver()
    {
        SetPaused(false);
        ShowEndScreen(victory: false);
    }

    private void HandleVictory()
    {
        SetPaused(false);
        ShowEndScreen(victory: true);
    }

    private void ShowEndScreen(bool victory)
    {
        SetHudVisible(false);
        if (warningBanner != null) warningBanner.SetActive(false);
        if (endPanel != null) endPanel.SetActive(true);

        if (endTitleText != null)
            endTitleText.text = victory ? "عملیات موفق" : "شناور منهدم شد";

        if (endSubtitleText != null)
            endSubtitleText.text = victory ? "MISSION ACCOMPLISHED" : "VESSEL DESTROYED";

        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
        if (endVesselText != null)
            endVesselText.text = isUsv ? "شهپاد (USV)" : "قایق تندرو (SPEEDBOAT)";

        int dist = gameManager != null ? Mathf.RoundToInt(gameManager.Distance) : 0;
        int score = gameManager != null ? gameManager.Score : 0;
        int best = saveManager != null ? Mathf.Max(dist, Mathf.RoundToInt(saveManager.GetHighestScore())) : dist;

        if (endDistanceText != null) endDistanceText.text = $"{dist:0000} M";
        if (endScoreText != null) endScoreText.text = $"{score:0000}";
        if (endBestText != null) endBestText.text = $"{best:0000} M";
    }

    private void UpdateScore(int score)
    {
        if (hudScoreValue != null)
            hudScoreValue.text = score.ToString("D4");
    }

    private void HandleShieldOn() => UpdateShieldVisual(true);
    private void HandleShieldOff() => UpdateShieldVisual(false);
    private void HandleBoostOn() => UpdateBoostVisual(true);
    private void HandleBoostOff() => UpdateBoostVisual(false);

    private void HandleMissileWarning()
    {
        if (warningBanner == null)
            return;

        if (warningCoroutine != null)
            StopCoroutine(warningCoroutine);

        warningCoroutine = StartCoroutine(WarningFlashRoutine());
    }

    private IEnumerator WarningFlashRoutine()
    {
        warningBanner.SetActive(true);
        float elapsed = 0f;
        bool bright = false;

        while (elapsed < 2.2f)
        {
            bright = !bright;
            if (warningBannerBg != null)
                warningBannerBg.color = bright
                    ? new Color(0.95f, 0.95f, 0.96f, 0.94f)
                    : new Color(0.18f, 0.19f, 0.21f, 0.94f);

            yield return new WaitForSeconds(0.14f);
            elapsed += 0.14f;
        }

        warningBanner.SetActive(false);
        warningCoroutine = null;
    }

    // =========================================================================
    // Visual Updates
    // =========================================================================

    private void RefreshRecords()
    {
        if (saveManager == null)
            return;

        if (startBestDistanceText != null)
            startBestDistanceText.text = $"BEST  {Mathf.RoundToInt(saveManager.GetHighestScore()):0000} M";

        if (startTotalScoreText != null)
            startTotalScoreText.text = $"SCORE  {saveManager.GetTotalCoin():0000}";
    }

    private void RefreshVesselUI(VesselType selected)
    {
        bool isUsv = selected == VesselType.USV;

        StyleCard(usvCardBg, usvCardAccent, usvCardTitle, usvCardSub, isUsv);
        StyleCard(speedboatCardBg, speedboatCardAccent, speedboatCardTitle, speedboatCardSub, !isUsv);

        if (isUsv)
        {
            targetSpeedStat = 0.72f;
            targetAgilityStat = 0.66f;
            targetStabilityStat = 0.95f;
            if (vesselSummaryText != null)
                vesselSummaryText.text = "USV  •  WAVE-PIERCING HULL  •  STABILIZED LOW ROLL  •  PRECISION WATERJET";
        }
        else
        {
            targetSpeedStat = 0.95f;
            targetAgilityStat = 0.94f;
            targetStabilityStat = 0.56f;
            if (vesselSummaryText != null)
                vesselSummaryText.text = "SPEEDBOAT  •  PLANING V-HULL  •  SHARP INWARD CARVE  •  HYDRO-DRIFT";
        }

        RefreshVesselBadge(selected);
    }

    private void RefreshVesselBadge(VesselType selected)
    {
        if (hudVesselBadge != null)
            hudVesselBadge.text = selected == VesselType.USV ? "شهپاد  |  USV" : "قایق تندرو  |  SPEEDBOAT";
    }

    private void StyleCard(Image bg, Image accent, TMP_Text title, TMP_Text sub, bool active)
    {
        if (bg != null) bg.color = active ? ActiveFill : InactiveFill;
        if (accent != null) accent.color = active ? AccentOn : AccentOff;
        if (title != null) title.color = active ? ActiveText : InactiveText;
        if (sub != null) sub.color = active ? ActiveSubText : InactiveSubText;
    }

    private void RefreshDifficultyUI()
    {
        int diff = (int)DifficultyManager.SelectedDifficulty;
        if (difficultyManager != null)
        {
            difficultyManager.LoadSavedDifficulty();
            diff = (int)difficultyManager.CurrentDifficulty;
        }

        StyleDiffButton(easyBg, easyLabel, diff == 0);
        StyleDiffButton(normalBg, normalLabel, diff == 1);
        StyleDiffButton(hardBg, hardLabel, diff == 2);
    }

    private void StyleDiffButton(Image bg, TMP_Text label, bool active)
    {
        if (bg != null) bg.color = active ? ActiveFill : InactiveFill;
        if (label != null) label.color = active ? ActiveText : InactiveText;
    }

    private void AnimateStatBars()
    {
        float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
        if (speedStatFill != null) speedStatFill.fillAmount = Mathf.Lerp(speedStatFill.fillAmount, targetSpeedStat, k);
        if (agilityStatFill != null) agilityStatFill.fillAmount = Mathf.Lerp(agilityStatFill.fillAmount, targetAgilityStat, k);
        if (stabilityStatFill != null) stabilityStatFill.fillAmount = Mathf.Lerp(stabilityStatFill.fillAmount, targetStabilityStat, k);
    }

    private void UpdateTelemetry()
    {
        // Speed
        if (hudSpeedValue != null && worldMovement != null)
        {
            long spd = (long)System.Math.Round(worldMovement.RealSpeed, System.MidpointRounding.AwayFromZero);
            if (spd != lastSpeedShown)
            {
                lastSpeedShown = spd;
                hudSpeedValue.text = $"{spd:000}";
            }
        }

        // Distance
        if (hudDistanceValue != null && gameManager != null)
        {
            long dist = (long)System.Math.Round(gameManager.Distance, System.MidpointRounding.AwayFromZero);
            if (dist != lastDistShown)
            {
                lastDistShown = dist;
                hudDistanceValue.text = $"{dist:0000}";
            }
        }

        // Mission Progress & Timer
        if (gameManager != null && gameManager.GameDuration > 0.01f)
        {
            float progress = Mathf.Clamp01(1f - (gameManager.RemainingTime / gameManager.GameDuration));
            if (progressFill != null)
                progressFill.fillAmount = progress;

            if (progressMarker != null)
            {
                float x = Mathf.Lerp(-progressTrackWidth * 0.5f, progressTrackWidth * 0.5f, progress);
                progressMarker.anchoredPosition = new Vector2(x, 0f);
            }

            int sec = Mathf.CeilToInt(gameManager.RemainingTime);
            if (sec != lastSecShown && timerText != null)
            {
                lastSecShown = sec;
                timerText.text = $"{sec / 60:00}:{sec % 60:00}";
            }
        }

        // Rudder & Live Hull Heel Angle
        if (playerController != null)
        {
            if (rudderNeedle != null)
            {
                float x = Mathf.Clamp(playerController.Input.x, -1f, 1f) * rudderHalfTrack;
                rudderNeedle.anchoredPosition = new Vector2(x, 0f);
            }

            if (rollAngleText != null)
            {
                int rollInt = Mathf.RoundToInt(-playerController.CurrentRollDeg);
                if (rollInt != lastRollShown)
                {
                    lastRollShown = rollInt;
                    rollAngleText.text = $"HEEL {rollInt:+00;-00;00}°";
                }
            }
        }
    }

    private void UpdateShieldVisual(bool active)
    {
        if (shieldPillBg != null)
            shieldPillBg.color = active ? ActiveFill : new Color(0.15f, 0.16f, 0.18f, 0.65f);
        if (shieldPillText != null)
        {
            shieldPillText.color = active ? ActiveText : new Color(0.55f, 0.57f, 0.60f, 1f);
            shieldPillText.text = active ? "SHIELD  ON" : "SHIELD  OFF";
        }
    }

    private void UpdateBoostVisual(bool active)
    {
        if (boostPillBg != null)
            boostPillBg.color = active ? ActiveFill : new Color(0.15f, 0.16f, 0.18f, 0.65f);
        if (boostPillText != null)
        {
            boostPillText.color = active ? ActiveText : new Color(0.55f, 0.57f, 0.60f, 1f);
            boostPillText.text = active ? "BOOST  ON" : "BOOST  OFF";
        }
    }

    private void SetStartVisible(bool visible)
    {
        if (startPanel != null) startPanel.SetActive(visible);
        if (startCanvasGroup != null)
        {
            startCanvasGroup.alpha = visible ? 1f : 0f;
            startCanvasGroup.interactable = visible;
            startCanvasGroup.blocksRaycasts = visible;
        }
    }

    private void SetHudVisible(bool visible)
    {
        if (hudPanel != null) hudPanel.SetActive(visible);
        if (hudCanvasGroup != null)
        {
            hudCanvasGroup.alpha = visible ? 1f : 0f;
            hudCanvasGroup.interactable = visible;
            hudCanvasGroup.blocksRaycasts = visible;
        }
    }

    private IEnumerator TransitionToHud()
    {
        if (hudPanel != null) hudPanel.SetActive(true);

        float duration = 0.35f;
        float elapsed = 0f;
        float startAlpha = startCanvasGroup != null ? startCanvasGroup.alpha : 0f;

        if (startCanvasGroup != null)
        {
            startCanvasGroup.interactable = false;
            startCanvasGroup.blocksRaycasts = false;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            if (startCanvasGroup != null) startCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            if (hudCanvasGroup != null) hudCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        SetStartVisible(false);
        SetHudVisible(true);
        fadeCoroutine = null;
    }
}
