using System.Collections;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Unified Minimal Naval UI Controller for Endless In Sea.
/// Shares one cohesive visual language across Start Menu, Gameplay HUD, Pause, and Mission End:
/// matte sea-slate translucent slanted pills, crisp flat white icons, and warm signal-yellow highlights.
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
    [SerializeField] private GameAudioController audioController;

    [Header("Root Panels")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private CanvasGroup startCanvasGroup;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject endPanel;

    [Header("Start Menu — Top Records")]
    [SerializeField] private TMP_Text startBestDistanceText;
    [SerializeField] private TMP_Text startTotalScoreText;

    [Header("Start Menu — Vessel Selection")]
    [SerializeField] private Button usvCardButton;
    [SerializeField] private Image usvCardBg;
    [SerializeField] private Image usvCardAccent;
    [SerializeField] private Image usvCardIcon;
    [SerializeField] private TMP_Text usvCardTitle;
    [SerializeField] private TMP_Text usvCardSub;

    [SerializeField] private Button speedboatCardButton;
    [SerializeField] private Image speedboatCardBg;
    [SerializeField] private Image speedboatCardAccent;
    [SerializeField] private Image speedboatCardIcon;
    [SerializeField] private TMP_Text speedboatCardTitle;
    [SerializeField] private TMP_Text speedboatCardSub;

    [Header("Start Menu — Difficulty & Launch")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button normalButton;
    [SerializeField] private Button hardButton;
    [SerializeField] private Image easyBg;
    [SerializeField] private Image normalBg;
    [SerializeField] private Image hardBg;
    [SerializeField] private TMP_Text easyLabel;
    [SerializeField] private TMP_Text normalLabel;
    [SerializeField] private TMP_Text hardLabel;
    [SerializeField] private Button launchButton;

    [Header("HUD — Top Bar")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private TMP_Text hudScoreValue;
    [SerializeField] private TMP_Text timerText;

    [Header("HUD — Top-Center Target Progress & Missile Alert")]
    [SerializeField] private Image missionBannerBg;
    [SerializeField] private GameObject progressGroup;
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform progressMarker;
    [SerializeField] private float progressTrackWidth = 390f;
    [SerializeField] private TMP_Text progressPercentText;
    [SerializeField] private GameObject alertGroup;
    [SerializeField] private Image alertIcon;
    [SerializeField] private TMP_Text alertTitleText;
    [SerializeField] private TMP_Text alertBodyText;

    [Header("HUD — Bottom-Right Speedometer & Badges")]
    [SerializeField] private RectTransform speedoNeedle;
    [SerializeField] private TMP_Text hudSpeedValue;
    [SerializeField] private float speedoMaxKmh = 260f;
    [SerializeField] private float speedoMinAngle = 128f;
    [SerializeField] private float speedoMaxAngle = -128f;

    [SerializeField] private GameObject shieldBadge;
    [SerializeField] private Image shieldBadgeBg;
    [SerializeField] private Image shieldBadgeIcon;
    [SerializeField] private GameObject boostBadge;
    [SerializeField] private Image boostBadgeBg;
    [SerializeField] private Image boostBadgeIcon;

    [Header("HUD — Bottom-Left Steering Pad")]
    [SerializeField] private Image steerLeftHighlight;
    [SerializeField] private Image steerRightHighlight;

    [Header("Pause Panel")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMenuButton;

    [Header("End Panel")]
    [SerializeField] private Image endTopAccent;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endSubtitleText;
    [SerializeField] private TMP_Text endVesselText;
    [SerializeField] private TMP_Text endDistanceText;
    [SerializeField] private TMP_Text endScoreText;
    [SerializeField] private TMP_Text endBestText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button changeVesselButton;

    // Unified Maritime Reference Palette (Matte Sea-Slate + Pure White + Warm Signal Yellow)
    private static readonly Color SlateIdle = new Color(0.09f, 0.18f, 0.27f, 0.80f);
    private static readonly Color SlateSelected = new Color(0.14f, 0.27f, 0.40f, 0.94f);
    private static readonly Color SignalYellow = new Color(0.97f, 0.79f, 0.19f, 1f);
    private static readonly Color AlertRed = new Color(0.90f, 0.22f, 0.20f, 1f);
    private static readonly Color PureWhite = Color.white;
    private static readonly Color MutedWhite = new Color(0.76f, 0.84f, 0.90f, 0.88f);
    private static readonly Color SoftWhite = new Color(0.88f, 0.93f, 0.97f, 0.92f);
    private static readonly Color DarkSlateInk = new Color(0.07f, 0.13f, 0.19f, 1f);
    private static readonly Color AccentOff = new Color(1f, 1f, 1f, 0.10f);

    private bool isPaused;
    private bool isLaunching;
    private float currentNeedleAngle;
    private long lastSpeedShown = long.MinValue;
    private int lastSecShown = int.MinValue;
    private int lastPctShown = int.MinValue;

    private Coroutine warningCoroutine;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        ResolveReferences();
        BindButtons();

        isPaused = false;
        isLaunching = false;
        currentNeedleAngle = speedoMinAngle;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);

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
        ResetMissionBanner();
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
        HandleKeyboardShortcuts();

        if (gameManager != null && gameManager.State == GameState.Playing && !isPaused)
        {
            UpdateHudLive();
        }
    }

    private void HandleKeyboardShortcuts()
    {
        if (Keyboard.current == null || gameManager == null)
            return;

        if (gameManager.State == GameState.Waiting && !isLaunching)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
                StartGame();
        }
        else if (gameManager.State == GameState.Playing)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
                TogglePause();
        }
    }

    // =========================================================================
    // Actions
    // =========================================================================

    public void StartGame()
    {
        if (isLaunching) return;

        isLaunching = true;
        PlayClickSound();

        if (launchButton != null)
            launchButton.interactable = false;

        if (cameraTransition != null)
            cameraTransition.StartGameTransition();
        else if (gameManager != null)
            gameManager.StartGame();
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
    // Events
    // =========================================================================

    private void HandleGameStarted()
    {
        ResetMissionBanner();
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(TransitionToHud());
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
        if (endPanel != null) endPanel.SetActive(true);

        if (endTopAccent != null)
            endTopAccent.color = victory ? SignalYellow : AlertRed;

        if (endTitleText != null)
        {
            endTitleText.color = victory ? SignalYellow : AlertRed;
            SetText(endTitleText, victory ? "ماموریت موفق" : "شناور منهدم شد");
        }

        if (endSubtitleText != null)
            SetText(endSubtitleText, victory ? "با موفقیت به انتهای مسیر رسیدید" : "ارتباط با شناور قطع شد");

        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
        if (endVesselText != null)
            SetText(endVesselText, isUsv ? "شناور: شهپاد" : "شناور: قایق تندرو");

        int dist = gameManager != null ? Mathf.RoundToInt(gameManager.Distance) : 0;
        int score = gameManager != null ? gameManager.Score : 0;
        int best = saveManager != null ? Mathf.Max(dist, Mathf.RoundToInt(saveManager.GetHighestScore())) : dist;

        if (endDistanceText != null) SetText(endDistanceText, $"{dist} متر");
        if (endScoreText != null) SetText(endScoreText, $"{score}");
        if (endBestText != null) SetText(endBestText, $"{best} متر");
    }

    private void UpdateScore(int score)
    {
        if (hudScoreValue != null)
            SetText(hudScoreValue, score.ToString());
    }

    private void HandleShieldOn() => UpdateShieldVisual(true);
    private void HandleShieldOff() => UpdateShieldVisual(false);
    private void HandleBoostOn() => UpdateBoostVisual(true);
    private void HandleBoostOff() => UpdateBoostVisual(false);

    private void HandleMissileWarning()
    {
        if (missionBannerBg == null) return;
        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
        warningCoroutine = StartCoroutine(MissileAlertRoutine());
    }

    private void ResetMissionBanner()
    {
        if (missionBannerBg != null) missionBannerBg.color = new Color(0.08f, 0.16f, 0.24f, 0.78f);
        if (progressGroup != null) progressGroup.SetActive(true);
        if (alertGroup != null) alertGroup.SetActive(false);
    }

    private IEnumerator MissileAlertRoutine()
    {
        if (progressGroup != null) progressGroup.SetActive(false);
        if (alertGroup != null) alertGroup.SetActive(true);
        if (alertTitleText != null) SetText(alertTitleText, "هشدار:");
        if (alertBodyText != null) SetText(alertBodyText, "موشک دشمن شلیک شد!");

        float elapsed = 0f;
        bool flash = false;
        while (elapsed < 2.2f)
        {
            flash = !flash;
            if (missionBannerBg != null)
                missionBannerBg.color = flash
                    ? new Color(0.75f, 0.12f, 0.12f, 0.88f)
                    : new Color(0.28f, 0.08f, 0.10f, 0.80f);
            if (alertIcon != null)
                alertIcon.color = flash ? PureWhite : SignalYellow;
            if (alertTitleText != null)
                alertTitleText.color = flash ? PureWhite : SignalYellow;

            yield return new WaitForSeconds(0.16f);
            elapsed += 0.16f;
        }

        ResetMissionBanner();
        warningCoroutine = null;
    }

    // =========================================================================
    // Live Visual Updates
    // =========================================================================

    private void RefreshRecords()
    {
        if (saveManager == null) return;

        int bestDist = Mathf.RoundToInt(saveManager.GetHighestScore());
        int totalScore = saveManager.GetTotalCoin();

        if (startBestDistanceText != null)
            SetText(startBestDistanceText, $"{bestDist} متر");

        if (startTotalScoreText != null)
            SetText(startTotalScoreText, totalScore.ToString());
    }

    private void RefreshVesselUI(VesselType selected)
    {
        bool isUsv = selected == VesselType.USV;

        StyleVesselCard(usvCardBg, usvCardAccent, usvCardIcon, usvCardTitle, usvCardSub, isUsv);
        StyleVesselCard(speedboatCardBg, speedboatCardAccent, speedboatCardIcon, speedboatCardTitle, speedboatCardSub, !isUsv);
    }

    private void StyleVesselCard(Image bg, Image accent, Image icon, TMP_Text title, TMP_Text sub, bool active)
    {
        if (bg != null) bg.color = active ? SlateSelected : SlateIdle;
        if (accent != null) accent.color = active ? SignalYellow : AccentOff;
        if (icon != null) icon.color = active ? SignalYellow : MutedWhite;
        if (title != null) title.color = active ? SignalYellow : PureWhite;
        if (sub != null) sub.color = active ? PureWhite : MutedWhite;
    }

    private void RefreshDifficultyUI()
    {
        int diff = (int)DifficultyManager.SelectedDifficulty;
        if (difficultyManager != null)
        {
            difficultyManager.LoadSavedDifficulty();
            diff = (int)difficultyManager.CurrentDifficulty;
        }

        StyleDiffPill(easyBg, easyLabel, diff == 0);
        StyleDiffPill(normalBg, normalLabel, diff == 1);
        StyleDiffPill(hardBg, hardLabel, diff == 2);
    }

    private void StyleDiffPill(Image bg, TMP_Text label, bool active)
    {
        if (bg != null) bg.color = active ? SignalYellow : SlateIdle;
        if (label != null) label.color = active ? DarkSlateInk : PureWhite;
    }

    private void UpdateHudLive()
    {
        if (worldMovement != null)
        {
            float spd = Mathf.Max(0f, worldMovement.RealSpeed);
            long shown = (long)System.Math.Round(spd, System.MidpointRounding.AwayFromZero);
            if (shown != lastSpeedShown && hudSpeedValue != null)
            {
                lastSpeedShown = shown;
                hudSpeedValue.text = shown.ToString();
            }

            if (speedoNeedle != null)
            {
                float norm = Mathf.Clamp01(spd / Mathf.Max(1f, speedoMaxKmh));
                float targetAngle = Mathf.Lerp(speedoMinAngle, speedoMaxAngle, norm);
                currentNeedleAngle = Mathf.Lerp(currentNeedleAngle, targetAngle, 1f - Mathf.Exp(-8f * Time.deltaTime));
                speedoNeedle.localRotation = Quaternion.Euler(0f, 0f, currentNeedleAngle);
            }
        }

        if (gameManager != null)
        {
            if (timerText != null)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(gameManager.RemainingTime));
                if (sec != lastSecShown)
                {
                    lastSecShown = sec;
                    timerText.text = $"{sec / 60:00}:{sec % 60:00}";
                }
            }

            if (gameManager.GameDuration > 0.01f)
            {
                float progress = Mathf.Clamp01(1f - (gameManager.RemainingTime / gameManager.GameDuration));
                if (progressFill != null)
                    progressFill.fillAmount = progress;

                if (progressMarker != null)
                {
                    float x = Mathf.Lerp(-progressTrackWidth * 0.5f, progressTrackWidth * 0.5f, progress);
                    progressMarker.anchoredPosition = new Vector2(x, 0f);
                }

                int pct = Mathf.RoundToInt(progress * 100f);
                if (pct != lastPctShown && progressPercentText != null)
                {
                    lastPctShown = pct;
                    SetText(progressPercentText, $"{pct}%");
                }
            }
        }

        if (playerController != null)
        {
            float hx = playerController.Input.x;
            if (steerLeftHighlight != null)
                steerLeftHighlight.color = hx < -0.15f ? SignalYellow : SoftWhite;
            if (steerRightHighlight != null)
                steerRightHighlight.color = hx > 0.15f ? SignalYellow : SoftWhite;
        }
    }

    private void UpdateShieldVisual(bool active)
    {
        if (shieldBadge != null) shieldBadge.SetActive(active);
        if (shieldBadgeBg != null) shieldBadgeBg.color = active ? new Color(0.10f, 0.24f, 0.34f, 0.88f) : SlateIdle;
        if (shieldBadgeIcon != null) shieldBadgeIcon.color = active ? PureWhite : SoftWhite;
    }

    private void UpdateBoostVisual(bool active)
    {
        if (boostBadge != null) boostBadge.SetActive(active);
        if (boostBadgeBg != null) boostBadgeBg.color = active ? new Color(0.28f, 0.22f, 0.08f, 0.88f) : SlateIdle;
        if (boostBadgeIcon != null) boostBadgeIcon.color = active ? SignalYellow : SoftWhite;
    }

    private static void SetText(TMP_Text target, string value)
    {
        if (target == null) return;
        if (target is RTLTextMeshPro rtl)
        {
            rtl.text = value;
            rtl.UpdateText();
        }
        else
        {
            target.text = value;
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

        float duration = 0.30f;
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
