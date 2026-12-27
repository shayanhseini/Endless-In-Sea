using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Unified Minimal Naval Time-Trial UI Controller for Endless In Sea.
/// Focused purely on meaningful Time-Trial competition: Remaining Time, Course Progress,
/// Speed, non-stacking Shield/Boost timers, and a persistent Top-8 Time-Trial Leaderboard.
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
    [SerializeField] private GameObject recordsPanel;

    [Header("Start Menu — Top Best Time & Leaderboard")]
    [SerializeField] private TMP_Text startBestTimeText;
    [SerializeField] private Button startLeaderboardButton;

    [Header("Start Menu — Vessel Selection (4 Playable Naval Vessels)")]
    [SerializeField] private Button usvCardButton;       // ابومهدی مهندس (Almohandes)
    [SerializeField] private Image usvCardBg;
    [SerializeField] private Image usvCardAccent;
    [SerializeField] private Image usvCardIcon;
    [SerializeField] private TMP_Text usvCardTitle;
    [SerializeField] private TMP_Text usvCardSub;

    [SerializeField] private Button speedboatCardButton; // طارق (Taregh)
    [SerializeField] private Image speedboatCardBg;
    [SerializeField] private Image speedboatCardAccent;
    [SerializeField] private Image speedboatCardIcon;
    [SerializeField] private TMP_Text speedboatCardTitle;
    [SerializeField] private TMP_Text speedboatCardSub;

    [SerializeField] private Button heydarCardButton;    // حیدر ۱۱۰ (Heydar 110)
    [SerializeField] private Image heydarCardBg;
    [SerializeField] private Image heydarCardAccent;
    [SerializeField] private Image heydarCardIcon;
    [SerializeField] private TMP_Text heydarCardTitle;
    [SerializeField] private TMP_Text heydarCardSub;

    [SerializeField] private Button azarakhshCardButton; // آذرخش (Azarakhsh)
    [SerializeField] private Image azarakhshCardBg;
    [SerializeField] private Image azarakhshCardAccent;
    [SerializeField] private Image azarakhshCardIcon;
    [SerializeField] private TMP_Text azarakhshCardTitle;
    [SerializeField] private TMP_Text azarakhshCardSub;

    [Header("Start Menu — Weather Mode (Stormy / Sunny Day)")]
    [SerializeField] private Button weatherStormyButton;
    [SerializeField] private Button weatherSunnyButton;
    [SerializeField] private Image weatherStormyBg;
    [SerializeField] private Image weatherSunnyBg;
    [SerializeField] private TMP_Text weatherStormyLabel;
    [SerializeField] private TMP_Text weatherSunnyLabel;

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
    [SerializeField] private TMP_Text hudBestTimeValue;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Image timerEdgeAccent;

    [Header("HUD — Top-Center Digital Tactical Map & Missile Alert")]
    [SerializeField] private Image missionBannerBg;
    [SerializeField] private GameObject progressGroup;
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform progressMarker;
    [SerializeField] private float progressTrackWidth = 304f;
    [SerializeField] private TMP_Text progressPercentText;
    [SerializeField] private RectTransform mapSweepBar;
    [SerializeField] private RectTransform mapRedPingA;
    [SerializeField] private Image mapRedPingAImg;
    [SerializeField] private RectTransform mapRedPingB;
    [SerializeField] private Image mapRedPingBImg;
    [SerializeField] private RectTransform mapTargetPopup;
    [SerializeField] private Image mapTargetPopupBg;
    [SerializeField] private TMP_Text mapTargetPopupLabel;
    [SerializeField] private GameObject alertGroup;
    [SerializeField] private Image alertBgImage;
    [SerializeField] private Image alertIcon;
    [SerializeField] private TMP_Text alertTitleText;
    [SerializeField] private TMP_Text alertBodyText;

    [Header("HUD — Floating Bottom-Center Active Ability Dock (Shown only while active)")]
    [SerializeField] private GameObject shieldBadge;
    [SerializeField] private Image shieldBadgeBg;
    [SerializeField] private Image shieldBadgeIcon;
    [SerializeField] private TMP_Text shieldTimerLabel;
    [SerializeField] private Image shieldTimerBarFill;

    [SerializeField] private GameObject boostBadge;
    [SerializeField] private Image boostBadgeBg;
    [SerializeField] private Image boostBadgeIcon;
    [SerializeField] private TMP_Text boostTimerLabel;
    [SerializeField] private Image boostTimerBarFill;

    [Header("Pause Panel")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMenuButton;

    [Header("End Panel — Time-Trial Summary")]
    [SerializeField] private Image endTopAccent;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endSubtitleText;
    [SerializeField] private TMP_Text endVesselText;
    [SerializeField] private TMP_Text endElapsedTimeText;
    [SerializeField] private TMP_Text endRemainingTimeText;
    [SerializeField] private TMP_Text endRankText;
    [SerializeField] private GameObject endNameEntryGroup;
    [SerializeField] private TMP_InputField endPlayerNameInput;
    [SerializeField] private Button endSaveNameButton;
    [SerializeField] private TMP_Text endSaveNameFeedback;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button endLeaderboardButton;
    [SerializeField] private Button changeVesselButton;

    [Header("Records / Leaderboard Panel")]
    [SerializeField] private GameObject recordsEmptyState;
    [SerializeField] private GameObject[] recordRows;
    [SerializeField] private Image[] recordRowBgs;
    [SerializeField] private TMP_Text[] recordRankTexts;
    [SerializeField] private TMP_Text[] recordNameTexts;
    [SerializeField] private TMP_Text[] recordVesselTexts;
    [SerializeField] private TMP_Text[] recordElapsedTexts;
    [SerializeField] private TMP_Text[] recordRemainingTexts;
    [SerializeField] private Button recordsCloseButton;
    [SerializeField] private Button recordsClearButton;

    [Header("Hands-Free Kiosk CV Auto-Start & Idle Return")]
    [Tooltip("Automatically starts the mission after landing on the Start Menu even without CV (keep OFF so players can customize vessel, difficulty & weather first).")]
    [SerializeField] private bool enableStartMenuAutoStart = false;
    [SerializeField] private float startMenuAutoStartSeconds = 3f;
    [Tooltip("Allows hands-free vessel cycling via steering wheel on the Start Menu.")]
    [SerializeField] private bool enableHandsFreeCvAutoStart = true;
    [SerializeField] private float cvAutoStartHoldSeconds = 2.2f;
    [SerializeField] private float cvVesselSelectHoldSeconds = 0.65f;
    [SerializeField] private bool enableKioskEndAutoReturn = true;
    [SerializeField] private float kioskDefeatAutoReturnSeconds = 3f;
    [SerializeField] private float kioskVictoryAutoReturnSeconds = 3f;

    // Unified Hormuz Naval Tactical Glass Palette
    private static readonly Color SlateIdle = new Color(0.84f, 0.90f, 0.96f, 0.88f);
    private static readonly Color SlateSelected = Color.white;
    private static readonly Color DiffIdleBg = new Color(1f, 1f, 1f, 0.01f);
    private static readonly Color SignalYellow = new Color(0.97f, 0.78f, 0.20f, 1f);
    private static readonly Color IceCyan = new Color(0.24f, 0.80f, 0.98f, 1f);
    private static readonly Color AlertRed = new Color(0.96f, 0.25f, 0.31f, 1f);
    private static readonly Color PureWhite = Color.white;
    private static readonly Color MutedWhite = new Color(0.74f, 0.84f, 0.92f, 0.85f);
    private static readonly Color SoftWhite = new Color(0.88f, 0.94f, 0.98f, 0.92f);
    private static readonly Color DarkSlateInk = new Color(0.05f, 0.11f, 0.18f, 1f);
    private static readonly Color AccentOff = new Color(0.32f, 0.58f, 0.74f, 0.30f);
    private static readonly Color SilverRank = new Color(0.84f, 0.90f, 0.95f, 1f);
    private static readonly Color BronzeRank = new Color(0.89f, 0.62f, 0.36f, 1f);
    private static readonly Color RowNormalBg = new Color(0.09f, 0.19f, 0.29f, 0.66f);
    private static readonly Color RowHighlightBg = new Color(0.28f, 0.23f, 0.08f, 0.88f);

    private bool isPaused;
    private bool isLaunching;
    private bool isReturningToMenu;
    private int lastSecShown = int.MinValue;
    private int lastPctShown = int.MinValue;
    private int lastMetersShown = int.MinValue;
    private bool lastTargetUrgent;
    private int lastShieldSecShown = int.MinValue;
    private int lastBoostSecShown = int.MinValue;
    private string latestSavedRecordId;

    private ShieldController shieldController;
    private SpeedPowerUpController speedPowerUpController;

    // Runtime RTL Display Mirror for EndPanel PlayerNameInput (prevents reversed Persian text in TMP_InputField)
    private RTLTextMeshPro rtlNameDisplay;
    private RTLTextMeshPro rtlNamePlaceholder;
    private Image nameInputBgImage;

    // Hands-Free Steering-Wheel Auto-Start & Vessel Selection on Start Menu
    private GameObject cvAutoStartPill;
    private Image cvAutoStartBarFill;
    private RTLTextMeshPro cvAutoStartLabel;
    private float startMenuAutoStartRemaining;
    private int lastCvCountdownSec = -1;
    private float cvVesselTiltTimer;
    private int cvVesselTiltDir; // -1 left (Speedboat), +1 right (USV), 0 neutral
    private string lastCvStartLabel = "";

    // Kiosk EndPanel Auto-Return Footer
    private GameObject endKioskPill;
    private Image endKioskBarFill;
    private RTLTextMeshPro endKioskLabel;
    private float endIdleRemaining;
    private float endIdleMax = 3f;
    private string lastEndKioskMsg = "";

    // Ability Chip Elastic Bounce Pop
    private float shieldBounceTimer;
    private float boostBounceTimer;
    private float lastShieldRawRem;
    private float lastBoostRawRem;

    private Coroutine warningCoroutine;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        ResolveReferences();
        BindButtons();

        isPaused = false;
        isLaunching = false;
        isReturningToMenu = false;
        latestSavedRecordId = null;
        startMenuAutoStartRemaining = Mathf.Max(0.5f, startMenuAutoStartSeconds);
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);

        if (GameManager.AutoRestartNextRound)
        {
            SetStartVisible(false);
            if (CameraTransitionController.PendingTopVisionRestartArrival)
            {
                if (hudPanel != null) hudPanel.SetActive(true);
                SetHudArrivalAlpha(0f);
            }
            else
            {
                SetHudVisible(true);
            }
        }
        else if (CameraTransitionController.PendingTopVisionArrival)
        {
            // Keep StartPanel ready but invisible until the Top-Vision descent reveals it smoothly
            if (startPanel != null) startPanel.SetActive(true);
            SetStartMenuArrivalAlpha(0f, interactable: false);
            SetHudVisible(false);
        }
        else
        {
            SetStartVisible(true);
            SetHudVisible(false);
        }

        EnsureBadgeTimerLabels();
        SetupRtlNameInput();
        EnsureCvAutoStartIndicator();
        EnsureEndKioskFooter();
        UpdateShieldVisual(false);
        UpdateBoostVisual(false);
        ResetMissionBanner();
    }

    private void Start()
    {
        RefreshBestTimeDisplays();
        RefreshVesselUI(VesselSelectionManager.SelectedVessel);
        RefreshDifficultyUI();
        RefreshWeatherUI(StormRunAtmosphereController.SelectedWeather);
    }

    private void OnEnable()
    {
        GameEvents.GameStarted += HandleGameStarted;
        GameEvents.GameOver += HandleGameOver;
        GameEvents.Victory += HandleVictory;
        GameEvents.ShieldActivated += HandleShieldOn;
        GameEvents.ShieldDeactivated += HandleShieldOff;
        GameEvents.SpeedBoostActivated += HandleBoostOn;
        GameEvents.SpeedBoostDeactivated += HandleBoostOff;
        GameEvents.LaunchMissile += HandleMissileWarning;
        GameEvents.FinalGroundActivated += HandleTargetInSight;
        VesselSelectionManager.VesselChanged += RefreshVesselUI;
        StormRunAtmosphereController.WeatherChanged += RefreshWeatherUI;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= HandleGameStarted;
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.Victory -= HandleVictory;
        GameEvents.ShieldActivated -= HandleShieldOn;
        GameEvents.ShieldDeactivated -= HandleShieldOff;
        GameEvents.SpeedBoostActivated -= HandleBoostOn;
        GameEvents.SpeedBoostDeactivated -= HandleBoostOff;
        GameEvents.LaunchMissile -= HandleMissileWarning;
        GameEvents.FinalGroundActivated -= HandleTargetInSight;
        VesselSelectionManager.VesselChanged -= RefreshVesselUI;
        StormRunAtmosphereController.WeatherChanged -= RefreshWeatherUI;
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
        if (shieldController == null) shieldController = FindFirstObjectByType<ShieldController>();
        if (speedPowerUpController == null) speedPowerUpController = FindFirstObjectByType<SpeedPowerUpController>();
    }

    private TMP_FontAsset GetSharedFont()
    {
        if (timerText != null && timerText.font != null) return timerText.font;
        if (hudBestTimeValue != null && hudBestTimeValue.font != null) return hudBestTimeValue.font;
        if (startBestTimeText != null && startBestTimeText.font != null) return startBestTimeText.font;
        return null;
    }

    private void EnsureBadgeTimerLabels()
    {
        TMP_FontAsset sharedFont = GetSharedFont();
        if (shieldBadge != null && shieldTimerLabel == null)
        {
            shieldTimerLabel = CreateBadgeTimerLabel(shieldBadge.transform, "ShieldTimer", sharedFont, IceCyan);
        }
        if (boostBadge != null && boostTimerLabel == null)
        {
            boostTimerLabel = CreateBadgeTimerLabel(boostBadge.transform, "BoostTimer", sharedFont, SignalYellow);
        }
    }

    private static TMP_Text CreateBadgeTimerLabel(Transform parent, string name, TMP_FontAsset font, Color color)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.GetComponent<TMP_Text>();

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 8f);
        rt.sizeDelta = new Vector2(76f, 24f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = "";
        return tmp;
    }

    /// <summary>
    /// Replaces the raw unshaped TMP_InputField text visually with a live RTLTextMeshPro mirror
    /// so Persian names ("بازیکن 1" or user-typed Persian/English) always join and flow right-to-left cleanly,
    /// while keeping TMP_InputField's native keyboard/IME buffer untouched for clean saving.
    /// </summary>
    private void SetupRtlNameInput()
    {
        if (endPlayerNameInput == null || endPlayerNameInput.textViewport == null)
            return;

        Transform viewport = endPlayerNameInput.textViewport;
        nameInputBgImage = endPlayerNameInput.GetComponent<Image>();

        TMP_FontAsset sharedFont = endPlayerNameInput.textComponent != null && endPlayerNameInput.textComponent.font != null
            ? endPlayerNameInput.textComponent.font
            : GetSharedFont();

        // Hide the raw unshaped text & LTR caret visually (input buffer still receives all keystrokes)
        if (endPlayerNameInput.textComponent != null)
            endPlayerNameInput.textComponent.color = new Color(1f, 1f, 1f, 0f);
        if (endPlayerNameInput.placeholder != null)
            endPlayerNameInput.placeholder.gameObject.SetActive(false);
        endPlayerNameInput.caretWidth = 0;
        endPlayerNameInput.customCaretColor = true;
        endPlayerNameInput.caretColor = new Color(1f, 1f, 1f, 0f);

        // Create live RTL display text
        Transform existingDisp = viewport.Find("RtlDisplayText");
        if (existingDisp != null)
        {
            rtlNameDisplay = existingDisp.GetComponent<RTLTextMeshPro>();
        }
        else
        {
            GameObject dispGo = new GameObject("RtlDisplayText", typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
            dispGo.transform.SetParent(viewport, false);
            RectTransform rt = dispGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            rtlNameDisplay = dispGo.GetComponent<RTLTextMeshPro>();
            if (sharedFont != null) rtlNameDisplay.font = sharedFont;
            rtlNameDisplay.Farsi = true;
            rtlNameDisplay.PreserveNumbers = false;
            rtlNameDisplay.FixTags = true;
            rtlNameDisplay.fontSize = 22f;
            rtlNameDisplay.fontStyle = FontStyles.Bold;
            rtlNameDisplay.alignment = TextAlignmentOptions.Center;
            rtlNameDisplay.color = PureWhite;
            rtlNameDisplay.raycastTarget = false;
        }

        // Create Persian RTL placeholder
        Transform existingPh = viewport.Find("RtlPlaceholder");
        if (existingPh != null)
        {
            rtlNamePlaceholder = existingPh.GetComponent<RTLTextMeshPro>();
        }
        else
        {
            GameObject phGo = new GameObject("RtlPlaceholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
            phGo.transform.SetParent(viewport, false);
            RectTransform rt = phGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            rtlNamePlaceholder = phGo.GetComponent<RTLTextMeshPro>();
            if (sharedFont != null) rtlNamePlaceholder.font = sharedFont;
            rtlNamePlaceholder.Farsi = true;
            rtlNamePlaceholder.PreserveNumbers = false;
            rtlNamePlaceholder.FixTags = true;
            rtlNamePlaceholder.fontSize = 19f;
            rtlNamePlaceholder.alignment = TextAlignmentOptions.Center;
            rtlNamePlaceholder.color = new Color(0.75f, 0.84f, 0.90f, 0.48f);
            rtlNamePlaceholder.raycastTarget = false;
            rtlNamePlaceholder.text = "نام خود را بنویسید...";
            rtlNamePlaceholder.UpdateText();
        }

        endPlayerNameInput.onValueChanged.RemoveListener(UpdateRtlNameInputDisplay);
        endPlayerNameInput.onValueChanged.AddListener(UpdateRtlNameInputDisplay);
        endPlayerNameInput.onSelect.AddListener(_ => RefreshNameInputFocusTint(true));
        endPlayerNameInput.onDeselect.AddListener(_ => RefreshNameInputFocusTint(false));

        UpdateRtlNameInputDisplay(endPlayerNameInput.text);
    }

    private void UpdateRtlNameInputDisplay(string rawValue)
    {
        bool empty = string.IsNullOrEmpty(rawValue);
        if (rtlNamePlaceholder != null)
            rtlNamePlaceholder.gameObject.SetActive(empty);

        if (rtlNameDisplay != null)
        {
            rtlNameDisplay.gameObject.SetActive(!empty);
            if (!empty)
            {
                rtlNameDisplay.text = rawValue;
                rtlNameDisplay.UpdateText();
            }
        }
    }

    private void RefreshNameInputFocusTint(bool focused)
    {
        if (nameInputBgImage != null)
            nameInputBgImage.color = focused
                ? new Color(0.11f, 0.22f, 0.34f, 0.98f)
                : new Color(0.05f, 0.11f, 0.18f, 0.94f);
    }

    private void EnsureCvAutoStartIndicator()
    {
        if (launchButton == null || cvAutoStartPill != null)
            return;

        Transform parent = launchButton.transform.parent;
        if (parent == null) return;

        TMP_FontAsset sharedFont = GetSharedFont();
        RectTransform lrt = launchButton.GetComponent<RectTransform>();

        cvAutoStartPill = new GameObject("CvAutoStartPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cvAutoStartPill.transform.SetParent(parent, false);
        RectTransform rt = cvAutoStartPill.GetComponent<RectTransform>();
        rt.anchorMin = lrt.anchorMin;
        rt.anchorMax = lrt.anchorMax;
        rt.pivot = lrt.pivot;

        float pillY = lrt.anchoredPosition.y + lrt.sizeDelta.y + 12f;
        float pillW = Mathf.Max(260f, lrt.sizeDelta.x);
        Transform weatherGroup = parent.Find("WeatherSelectorGroup");
        if (weatherGroup != null)
        {
            RectTransform wrt = weatherGroup.GetComponent<RectTransform>();
            if (wrt != null)
            {
                pillY = Mathf.Max(pillY, wrt.anchoredPosition.y + wrt.sizeDelta.y + 14f);
                pillW = Mathf.Max(pillW, wrt.sizeDelta.x);
            }
        }
        rt.anchoredPosition = new Vector2(lrt.anchoredPosition.x, pillY);
        rt.sizeDelta = new Vector2(pillW, 42f);

        Image bg = cvAutoStartPill.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.14f, 0.22f, 0.92f);
        bg.raycastTarget = false;

        GameObject track = new GameObject("FillTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        track.transform.SetParent(cvAutoStartPill.transform, false);
        RectTransform trt = track.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 0f);
        trt.pivot = new Vector2(0.5f, 0f);
        trt.offsetMin = new Vector2(6f, 3f);
        trt.offsetMax = new Vector2(-6f, 8f);
        track.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.16f);
        track.GetComponent<Image>().raycastTarget = false;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform frt = fill.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(1f, 0f);
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        cvAutoStartBarFill = fill.GetComponent<Image>();
        cvAutoStartBarFill.color = SignalYellow;
        cvAutoStartBarFill.raycastTarget = false;

        GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        lblGo.transform.SetParent(cvAutoStartPill.transform, false);
        RectTransform textRt = lblGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8f, 8f);
        textRt.offsetMax = new Vector2(-8f, -2f);
        cvAutoStartLabel = lblGo.GetComponent<RTLTextMeshPro>();
        if (sharedFont != null) cvAutoStartLabel.font = sharedFont;
        cvAutoStartLabel.Farsi = true;
        cvAutoStartLabel.PreserveNumbers = false;
        cvAutoStartLabel.FixTags = true;
        cvAutoStartLabel.fontSize = 16f;
        cvAutoStartLabel.fontStyle = FontStyles.Bold;
        cvAutoStartLabel.alignment = TextAlignmentOptions.Center;
        cvAutoStartLabel.color = SignalYellow;
        cvAutoStartLabel.raycastTarget = false;
        cvAutoStartLabel.text = "شروع خودکار با فرمون...";
        cvAutoStartLabel.UpdateText();

        cvAutoStartPill.SetActive(false);
    }

    private void EnsureEndKioskFooter()
    {
        if (endPanel == null || endKioskPill != null)
            return;

        TMP_FontAsset sharedFont = GetSharedFont();

        endKioskPill = new GameObject("EndKioskFooterPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        endKioskPill.transform.SetParent(endPanel.transform, false);
        RectTransform rt = endKioskPill.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 34f);
        rt.sizeDelta = new Vector2(450f, 44f);

        Image bg = endKioskPill.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.12f, 0.20f, 0.90f);
        bg.raycastTarget = false;

        GameObject track = new GameObject("FillTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        track.transform.SetParent(endKioskPill.transform, false);
        RectTransform trt = track.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 0f);
        trt.pivot = new Vector2(0.5f, 0f);
        trt.offsetMin = new Vector2(8f, 3f);
        trt.offsetMax = new Vector2(-8f, 7f);
        track.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
        track.GetComponent<Image>().raycastTarget = false;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform frt = fill.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        endKioskBarFill = fill.GetComponent<Image>();
        endKioskBarFill.color = IceCyan;
        endKioskBarFill.raycastTarget = false;

        GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        lblGo.transform.SetParent(endKioskPill.transform, false);
        RectTransform textRt = lblGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(12f, 8f);
        textRt.offsetMax = new Vector2(-12f, -2f);
        endKioskLabel = lblGo.GetComponent<RTLTextMeshPro>();
        if (sharedFont != null) endKioskLabel.font = sharedFont;
        endKioskLabel.Farsi = true;
        endKioskLabel.PreserveNumbers = false;
        endKioskLabel.FixTags = true;
        endKioskLabel.fontSize = 16f;
        endKioskLabel.fontStyle = FontStyles.Bold;
        endKioskLabel.alignment = TextAlignmentOptions.Center;
        endKioskLabel.color = SoftWhite;
        endKioskLabel.raycastTarget = false;
        endKioskLabel.text = "";
        endKioskPill.SetActive(false);
    }

    private void UpdateHandsFreeCvAutoStart()
    {
        bool onStartMenu = gameManager != null && gameManager.State == GameState.Waiting
            && !isLaunching
            && (recordsPanel == null || !recordsPanel.activeSelf)
            && (cameraTransition == null || !cameraTransition.IsTransitioning)
            && startPanel != null && startPanel.activeSelf;

        if (!onStartMenu)
        {
            startMenuAutoStartRemaining = Mathf.Max(0.5f, enableStartMenuAutoStart ? startMenuAutoStartSeconds : cvAutoStartHoldSeconds);
            cvVesselTiltTimer = 0f;
            cvVesselTiltDir = 0;
            lastCvCountdownSec = -1;
            lastCvStartLabel = "";
            if (cvAutoStartPill != null && cvAutoStartPill.activeSelf)
                cvAutoStartPill.SetActive(false);
            return;
        }

        // 1. Hands-Free Vessel Selection on Start Menu via Steering Wheel (keeps Horizontal from Shahed CV port)
        DroneVision.DroneVisionInput vision = DroneVision.DroneVisionInput.Instance;
        bool cvActive = enableHandsFreeCvAutoStart && vision != null && vision.IsLocked && vision.WingsOpen;
        if (cvActive)
        {
            float steer = vision.Horizontal;
            if (Mathf.Abs(steer) > 0.45f)
            {
                int dir = steer > 0f ? -1 : 1; // RTL visual order: tilting left advances leftwards through the 4 cards
                if (dir != cvVesselTiltDir)
                {
                    cvVesselTiltDir = dir;
                    cvVesselTiltTimer = 0f;
                }
                cvVesselTiltTimer += Time.unscaledDeltaTime;
                startMenuAutoStartRemaining = Mathf.Max(0.5f, startMenuAutoStartSeconds);

                VesselType previewTarget = VesselSelectionManager.Instance != null
                    ? VesselSelectionManager.Instance.GetNextVesselInOrder(dir)
                    : VesselType.Taregh;

                float tiltProgress = Mathf.Clamp01(cvVesselTiltTimer / Mathf.Max(0.25f, cvVesselSelectHoldSeconds));
                if (cvAutoStartPill != null)
                {
                    if (!cvAutoStartPill.activeSelf) cvAutoStartPill.SetActive(true);
                    if (cvAutoStartBarFill != null)
                    {
                        cvAutoStartBarFill.color = IceCyan;
                        RectTransform frt = cvAutoStartBarFill.rectTransform;
                        frt.anchorMin = new Vector2(1f - tiltProgress, 0f);
                        frt.anchorMax = Vector2.one;
                    }
                    string msg = $"تغییر شناور به {SeaVesselProfile.GetPersianName(previewTarget)}...";
                    if (msg != lastCvStartLabel && cvAutoStartLabel != null)
                    {
                        lastCvStartLabel = msg;
                        cvAutoStartLabel.color = IceCyan;
                        SetText(cvAutoStartLabel, msg);
                    }
                }

                if (cvVesselTiltTimer >= cvVesselSelectHoldSeconds)
                {
                    if (VesselSelectionManager.SelectedVessel != previewTarget)
                        SelectVessel(previewTarget);
                    cvVesselTiltTimer = 0f;
                }
                return;
            }
        }

        cvVesselTiltDir = 0;
        cvVesselTiltTimer = 0f;

        // 2. Automatic Start Menu Launch (only if enableStartMenuAutoStart is explicitly ON, or CV player has hands raised!)
        if (!enableStartMenuAutoStart && !cvActive)
        {
            startMenuAutoStartRemaining = Mathf.Max(0.5f, cvAutoStartHoldSeconds);
            if (cvAutoStartPill != null && cvAutoStartPill.activeSelf)
                cvAutoStartPill.SetActive(false);
            return;
        }

        float totalDuration = enableStartMenuAutoStart
            ? Mathf.Max(0.5f, startMenuAutoStartSeconds)
            : Mathf.Max(0.5f, cvAutoStartHoldSeconds);

        startMenuAutoStartRemaining -= Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(1f - (startMenuAutoStartRemaining / totalDuration));

        if (cvAutoStartPill != null)
        {
            if (!cvAutoStartPill.activeSelf) cvAutoStartPill.SetActive(true);
            if (cvAutoStartBarFill != null)
            {
                cvAutoStartBarFill.color = SignalYellow;
                RectTransform frt = cvAutoStartBarFill.rectTransform;
                frt.anchorMin = new Vector2(1f - progress, 0f);
                frt.anchorMax = Vector2.one;
            }

            int secLeft = Mathf.Max(1, Mathf.CeilToInt(startMenuAutoStartRemaining));
            string msg = $"شروع خودکار تا {secLeft} ثانیه";
            if (secLeft != lastCvCountdownSec || msg != lastCvStartLabel)
            {
                lastCvCountdownSec = secLeft;
                lastCvStartLabel = msg;
                if (cvAutoStartLabel != null)
                {
                    cvAutoStartLabel.color = SignalYellow;
                    SetText(cvAutoStartLabel, msg);
                }
            }
        }

        if (startMenuAutoStartRemaining <= 0f)
        {
            startMenuAutoStartRemaining = totalDuration;
            if (cvAutoStartPill != null) cvAutoStartPill.SetActive(false);
            StartGame();
        }
    }

    private void UpdateEndPanelKioskFlow()
    {
        if (endPanel == null || !endPanel.activeSelf || isReturningToMenu)
        {
            if (endKioskPill != null && endKioskPill.activeSelf)
                endKioskPill.SetActive(false);
            return;
        }

        bool recordsOpen = recordsPanel != null && recordsPanel.activeSelf;
        bool typingName = endPlayerNameInput != null && endPlayerNameInput.isFocused;

        if (recordsOpen || typingName)
        {
            // Pause auto-return while player intentionally enters their name or inspects leaderboard
            endIdleRemaining = endIdleMax;
            if (endKioskPill != null && endKioskPill.activeSelf)
                endKioskPill.SetActive(false);
            return;
        }

        if (!enableKioskEndAutoReturn)
        {
            if (endKioskPill != null && endKioskPill.activeSelf)
                endKioskPill.SetActive(false);
            return;
        }

        // After Victory OR Defeat, automatically return to the Start Menu in 3 seconds
        endIdleRemaining -= Time.unscaledDeltaTime;
        float ratio = Mathf.Clamp01(endIdleRemaining / Mathf.Max(0.5f, endIdleMax));
        int secLeft = Mathf.Max(1, Mathf.CeilToInt(endIdleRemaining));

        if (endKioskPill != null)
        {
            if (!endKioskPill.activeSelf) endKioskPill.SetActive(true);
            if (endKioskBarFill != null)
            {
                endKioskBarFill.color = IceCyan;
                RectTransform frt = endKioskBarFill.rectTransform;
                frt.anchorMin = new Vector2(1f - ratio, 0f);
                frt.anchorMax = Vector2.one;
            }
            string msg = $"بازگشت به منوی شروع تا {secLeft} ثانیه";
            if (msg != lastEndKioskMsg && endKioskLabel != null)
            {
                lastEndKioskMsg = msg;
                endKioskLabel.color = SoftWhite;
                SetText(endKioskLabel, msg);
            }
        }

        if (endIdleRemaining <= 0f)
        {
            OnChangeVesselClicked();
        }
    }

    private void BindButtons()
    {
        if (startLeaderboardButton != null)
            startLeaderboardButton.onClick.AddListener(OpenRecordsPanel);

        if (usvCardButton != null)
            usvCardButton.onClick.AddListener(() => SelectVessel(VesselType.Almohandes));

        if (speedboatCardButton != null)
            speedboatCardButton.onClick.AddListener(() => SelectVessel(VesselType.Taregh));

        if (heydarCardButton != null)
            heydarCardButton.onClick.AddListener(() => SelectVessel(VesselType.Heydar110));

        if (azarakhshCardButton != null)
            azarakhshCardButton.onClick.AddListener(() => SelectVessel(VesselType.Azarakhsh));

        if (easyButton != null)
            easyButton.onClick.AddListener(() => SelectDifficulty(0));

        if (normalButton != null)
            normalButton.onClick.AddListener(() => SelectDifficulty(1));

        if (hardButton != null)
            hardButton.onClick.AddListener(() => SelectDifficulty(2));

        if (weatherStormyButton != null)
            weatherStormyButton.onClick.AddListener(() => SelectWeatherMode(SeaWeatherMode.Stormy));

        if (weatherSunnyButton != null)
            weatherSunnyButton.onClick.AddListener(() => SelectWeatherMode(SeaWeatherMode.SunnyDay));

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

        if (endLeaderboardButton != null)
            endLeaderboardButton.onClick.AddListener(OpenRecordsPanel);

        if (changeVesselButton != null)
            changeVesselButton.onClick.AddListener(OnChangeVesselClicked);

        if (endSaveNameButton != null)
            endSaveNameButton.onClick.AddListener(SaveWinnerPlayerName);

        if (endPlayerNameInput != null)
            endPlayerNameInput.onSubmit.AddListener(_ => SaveWinnerPlayerName());

        if (recordsCloseButton != null)
            recordsCloseButton.onClick.AddListener(CloseRecordsPanel);

        if (recordsClearButton != null)
            recordsClearButton.onClick.AddListener(OnClearRecordsClicked);
    }

    private void Update()
    {
        bool aerialActive = ShahedStageManager.Instance != null && ShahedStageManager.Instance.IsAerialStageActive;

        HandleKeyboardShortcuts();
        if (!aerialActive)
        {
            UpdateHandsFreeCvAutoStart();
            UpdateEndPanelKioskFlow();

            if (gameManager != null && gameManager.State == GameState.Playing && !isPaused)
            {
                UpdateHudLive();
            }
        }
    }

    private void HandleKeyboardShortcuts()
    {
        if (gameManager == null)
            return;

        bool rDown = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        bool escDown = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pDown = Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
        bool startKeyDown = Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
#if ENABLE_LEGACY_INPUT_MANAGER
        rDown |= Input.GetKeyDown(KeyCode.R);
        escDown |= Input.GetKeyDown(KeyCode.Escape);
        pDown |= Input.GetKeyDown(KeyCode.P);
        startKeyDown |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif

        // Booth staff hotkey [R]: immediately unlock current visitor so the next player can acquire cleanly
        var es = UnityEngine.EventSystems.EventSystem.current;
        bool typingInField = es != null && es.currentSelectedGameObject != null
            && es.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        if (!typingInField && rDown && DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.Recalibrate();
        }

        if (recordsPanel != null && recordsPanel.activeSelf)
        {
            if (escDown)
                CloseRecordsPanel();
            return;
        }

        if (ShahedStageManager.Instance != null && ShahedStageManager.Instance.IsAerialStageActive)
            return;

        if (gameManager.State == GameState.Waiting && !isLaunching)
        {
            if (cameraTransition != null && cameraTransition.IsTransitioning)
                return;

            if (startKeyDown)
                StartGame();
        }
        else if (gameManager.State == GameState.Playing)
        {
            if (escDown || pDown)
                TogglePause();
        }
    }

    // =========================================================================
    // Actions
    // =========================================================================

    public void StartGame()
    {
        if (isLaunching) return;

        if (recordsPanel != null) recordsPanel.SetActive(false);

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
        if (recordsPanel != null) recordsPanel.SetActive(false);

        // If arriving via Top-Vision Restart Transition, let CameraTransitionController swoop down
        // cleanly from Top-Vision, fade HUD in, and trigger gameManager.StartGame() on arrival!
        if (cameraTransition != null && (CameraTransitionController.PendingTopVisionRestartArrival || cameraTransition.IsTransitioning))
        {
            if (hudPanel != null) hudPanel.SetActive(true);
            SetHudArrivalAlpha(0f);
            return;
        }

        SetHudVisible(true);

        if (cameraTransition != null)
            cameraTransition.SnapToGameplay();

        if (gameManager != null)
            gameManager.StartGame();
    }

    public void OpenRecordsPanel()
    {
        PlayClickSound();
        SaveWinnerPlayerNameSilent();
        PopulateLeaderboardUI();
        if (recordsPanel != null)
            recordsPanel.SetActive(true);
    }

    public void CloseRecordsPanel()
    {
        PlayClickSound();
        if (recordsPanel != null)
            recordsPanel.SetActive(false);
    }

    private void OnClearRecordsClicked()
    {
        PlayClickSound();
        SeaLeaderboardManager.ClearAllRecords();
        latestSavedRecordId = null;
        RefreshBestTimeDisplays();
        PopulateLeaderboardUI();
    }

    private void SaveWinnerPlayerName()
    {
        PlayClickSound();
        if (SaveWinnerPlayerNameSilent() && endSaveNameFeedback != null)
        {
            SetText(endSaveNameFeedback, "نام در جدول رکوردها ثبت شد");
            endSaveNameFeedback.color = SignalYellow;
        }
    }

    private bool SaveWinnerPlayerNameSilent()
    {
        if (string.IsNullOrEmpty(latestSavedRecordId) || endPlayerNameInput == null)
            return false;

        string typed = endPlayerNameInput.text;
        if (string.IsNullOrWhiteSpace(typed))
            return false;

        bool renamed = SeaLeaderboardManager.RenameRecord(latestSavedRecordId, typed);
        if (renamed) RefreshBestTimeDisplays();
        return renamed;
    }

    private void SelectVessel(VesselType type)
    {
        PlayClickSound();
        startMenuAutoStartRemaining = Mathf.Max(0.5f, startMenuAutoStartSeconds);
        if (VesselSelectionManager.Instance != null)
            VesselSelectionManager.Instance.SelectVessel(type);
        else
            RefreshVesselUI(type);
    }

    private void SelectDifficulty(int level)
    {
        PlayClickSound();
        startMenuAutoStartRemaining = Mathf.Max(0.5f, startMenuAutoStartSeconds);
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
        bool aerialActive = ShahedStageManager.Instance != null && ShahedStageManager.Instance.IsAerialStageActive;
        if (!aerialActive && (gameManager == null || gameManager.State != GameState.Playing))
            return;

        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel != null)
            pausePanel.SetActive(isPaused);
        if (ShahedStageManager.Instance != null)
            ShahedStageManager.Instance.SyncPauseState(isPaused);
    }

    private void OnPlayAgainClicked()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        SaveWinnerPlayerNameSilent();
        PlayClickSound();

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);
        SetHudVisible(false);

        if (DroneVision.DroneVisionInput.Instance != null)
            DroneVision.DroneVisionInput.Instance.SetSteeringWheelMode(true);

        if (cameraTransition != null)
        {
            cameraTransition.PlayRestartTopVision(() =>
            {
                isPaused = false;
                Time.timeScale = 1f;
                if (gameManager != null)
                    gameManager.RestartImmediate();
            });
            return;
        }

        SetPaused(false);
        if (gameManager != null)
            gameManager.RestartImmediate();
    }

    private void OnChangeVesselClicked()
    {
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        SaveWinnerPlayerNameSilent();
        PlayClickSound();

        // Reset active visitor CV lock & restore Boat Steering Wheel mode when returning to Main Menu
        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.SetSteeringWheelMode(true);
            DroneVision.DroneVisionInput.Instance.Recalibrate();
        }

        // Hide active overlays immediately so the Top-Vision aerial lift-up is unobstructed cinema!
        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);
        SetHudVisible(false);

        if (cameraTransition != null)
        {
            cameraTransition.PlayReturnToMenuTopVision(() =>
            {
                isPaused = false;
                Time.timeScale = 1f;
                if (gameManager != null)
                    gameManager.ReturnToMenu();
            });
            return;
        }

        SetPaused(false);
        if (gameManager != null)
            gameManager.ReturnToMenu();
    }

    public void SetStartMenuArrivalAlpha(float alpha, bool interactable)
    {
        if (startPanel != null && !startPanel.activeSelf && alpha > 0f)
            startPanel.SetActive(true);

        if (startCanvasGroup != null)
        {
            startCanvasGroup.alpha = Mathf.Clamp01(alpha);
            startCanvasGroup.interactable = interactable;
            startCanvasGroup.blocksRaycasts = interactable;
        }
    }

    public void SetHudArrivalAlpha(float alpha)
    {
        if (hudPanel != null && !hudPanel.activeSelf && alpha > 0f)
            hudPanel.SetActive(true);

        if (hudCanvasGroup != null)
        {
            hudCanvasGroup.alpha = Mathf.Clamp01(alpha);
            bool ready = alpha >= 0.9f;
            hudCanvasGroup.interactable = ready;
            hudCanvasGroup.blocksRaycasts = ready;
        }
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
        RefreshBestTimeDisplays();
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(TransitionToHud());
    }

    private void HandleGameOver()
    {
        SetPaused(false);
        if (isReturningToMenu) return;
        isReturningToMenu = true;

        bool timedOut = gameManager != null && gameManager.TimedOut;
        bool missed = gameManager != null && gameManager.TargetMissed;
        string lossToast = timedOut
            ? "زمان به پایان رسید · شروع مجدد..."
            : (missed ? "هدف را از دست دادید · شروع مجدد..." : "شناور منهدم شد · شروع مجدد...");
        SeaCombatHUDFeedback.ShowFloatingToast(lossToast, AlertRed, 1.10f);

        StartCoroutine(InstantRestartStage1AfterDefeatRoutine());
    }

    private IEnumerator InstantRestartStage1AfterDefeatRoutine()
    {
        // Short 1.15s pause so the player sees/hears the boat impact explosion, then IMMEDIATELY restart Stage 1 gameplay!
        yield return new WaitForSecondsRealtime(1.15f);

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);
        SetHudVisible(false);

        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.SetSteeringWheelMode(true);
            DroneVision.DroneVisionInput.Instance.SetPaused(false);
        }

        Time.timeScale = 1f;
        if (gameManager != null)
            gameManager.RestartImmediate();
    }

    private void HandleVictory()
    {
        SetPaused(false);
        if (isReturningToMenu) return;

        // Save victory time record silently
        float elapsed = gameManager != null ? gameManager.ElapsedTime : 0f;
        float remaining = gameManager != null ? gameManager.RemainingTime : 0f;
        VesselType vessel = VesselSelectionManager.SelectedVessel;
        GameDifficulty diff = difficultyManager != null ? difficultyManager.CurrentDifficulty : DifficultyManager.SelectedDifficulty;
        string defaultName = SeaLeaderboardManager.GetNextDefaultPlayerName();
        SeaLeaderboardManager.AddRecord(defaultName, elapsed, remaining, vessel, diff, out latestSavedRecordId);
        RefreshBestTimeDisplays();

        isReturningToMenu = true;

        // Rocket-salvo victory already held admiring the burning Oil Tanker explosion;
        // transition directly into Stage 2 (Shahed-136 3D Drone + US AA Warship).
        // Fallback direct-hit victory holds ~3.0s first so the player sees the explosion clearly.
        float transitionDelay = SeaRocketStrikeController.IsStrikeActive ? 0f : 3.0f;
        if (transitionDelay > 0f)
        {
            string winToast = $"ماموریت دریایی موفق! ({SeaLeaderboardManager.FormatTime(elapsed)}) · انتقال به مرحله پهپاد شاهد ۱۳۶...";
            SeaCombatHUDFeedback.ShowFloatingToast(winToast, SignalYellow, 2.8f);
        }

        StartCoroutine(TransitionToShahedStageRoutine(transitionDelay));
    }

    private IEnumerator TransitionToShahedStageRoutine(float delaySeconds)
    {
        if (delaySeconds > 0f)
            yield return new WaitForSecondsRealtime(delaySeconds);

        if (pausePanel != null) pausePanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);

        isPaused = false;
        isReturningToMenu = false;
        Time.timeScale = 1f;

        ShahedStageManager aerialStage = ShahedStageManager.EnsureInstance();
        if (aerialStage != null)
        {
            aerialStage.BeginAerialStageAfterBoatVictory();
            yield break;
        }

        // Safe fallback if aerial stage manager is unavailable
        SetHudVisible(false);
        if (gameManager != null)
            gameManager.RestartImmediate();
    }

    public void SetHudVisibleExternal(bool visible)
    {
        SetStartVisible(false);
        SetHudVisible(visible);
    }

    public void PrepareForAerialStageHud()
    {
        lastSecShown = int.MinValue;
        lastPctShown = int.MinValue;
        lastMetersShown = int.MinValue;
        lastTargetUrgent = false;
        ResetMissionBanner();
        UpdateShieldVisual(false);
        UpdateBoostVisual(false);
    }

    public void UpdateAerialStageHud(
        float remainingTime,
        float progress01,
        float metersLeftFloat,
        float lateralNorm,
        float steerInputX,
        bool shieldActive,
        float shieldRem,
        float shieldDur,
        bool boostActive,
        float boostRem,
        float boostDur)
    {
        if (timerText != null)
        {
            int sec = Mathf.Max(0, Mathf.CeilToInt(remainingTime));
            if (sec != lastSecShown)
            {
                bool hadPrev = lastSecShown != int.MinValue;
                lastSecShown = sec;
                timerText.text = $"{sec / 60:00}:{sec % 60:00}";
                bool urgentTime = sec <= 10;
                timerText.color = urgentTime ? AlertRed : SignalYellow;
                if (timerEdgeAccent != null)
                    timerEdgeAccent.color = urgentTime ? AlertRed : SignalYellow;
                if (hadPrev && urgentTime && sec > 0)
                    SeaDynamicAudioController.PlayCountdownTick(sec <= 3);
            }
        }

        float p = Mathf.Clamp01(progress01);
        if (progressFill != null)
        {
            RectTransform frt = progressFill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(p, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
        }

        if (progressMarker != null)
        {
            float x = Mathf.Lerp(-progressTrackWidth * 0.5f, progressTrackWidth * 0.5f, p);
            progressMarker.anchoredPosition = new Vector2(x, -Mathf.Clamp(lateralNorm, -1f, 1f) * 4.5f);
            progressMarker.localRotation = Quaternion.Euler(0f, 0f, -steerInputX * 14f);
        }

        int pct = Mathf.RoundToInt(p * 100f);
        int metersLeft = Mathf.Max(0, Mathf.RoundToInt(metersLeftFloat));
        if ((pct != lastPctShown || Mathf.Abs(metersLeft - lastMetersShown) >= 5) && progressPercentText != null)
        {
            lastPctShown = pct;
            lastMetersShown = metersLeft;
            progressPercentText.text = $"{metersLeft}m  ·  {pct}%";
        }

        if (mapSweepBar != null)
        {
            float sweepU = Mathf.Repeat(Time.time * 0.36f, 1f);
            mapSweepBar.anchoredPosition = new Vector2(Mathf.Lerp(-208f, 148f, sweepU), -11f);
        }

        float pingSpeed = p >= 0.78f ? 1.45f : 0.82f;
        AnimateRedPing(mapRedPingA, mapRedPingAImg, Mathf.Repeat(Time.time * pingSpeed, 1f));
        AnimateRedPing(mapRedPingB, mapRedPingBImg, Mathf.Repeat(Time.time * pingSpeed + 0.5f, 1f));

        if (mapTargetPopup != null)
        {
            bool urgent = p >= 0.78f;
            if (urgent != lastTargetUrgent && mapTargetPopupLabel != null)
            {
                lastTargetUrgent = urgent;
                SetText(mapTargetPopupLabel, urgent ? "شیرجه!" : "نفت‌کش");
            }
        }

        if (shieldBadge != null && shieldBadge.activeSelf != shieldActive)
            UpdateShieldVisual(shieldActive);
        if (boostBadge != null && boostBadge.activeSelf != boostActive)
            UpdateBoostVisual(boostActive);

        if (shieldActive)
        {
            int sSec = Mathf.Max(1, Mathf.CeilToInt(shieldRem));
            if (sSec != lastShieldSecShown && shieldTimerLabel != null)
            {
                lastShieldSecShown = sSec;
                shieldTimerLabel.text = $"{sSec}s";
            }
            if (shieldTimerBarFill != null)
            {
                RectTransform brt = shieldTimerBarFill.rectTransform;
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = new Vector2(Mathf.Clamp01(shieldRem / Mathf.Max(0.1f, shieldDur)), 1f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
            }
        }

        if (boostActive)
        {
            int bSec = Mathf.Max(1, Mathf.CeilToInt(boostRem));
            if (bSec != lastBoostSecShown && boostTimerLabel != null)
            {
                lastBoostSecShown = bSec;
                boostTimerLabel.text = $"{bSec}s";
            }
            if (boostTimerBarFill != null)
            {
                RectTransform brt = boostTimerBarFill.rectTransform;
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = new Vector2(Mathf.Clamp01(boostRem / Mathf.Max(0.1f, boostDur)), 1f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
            }
        }

        AnimateAbilityChipBounce(shieldBadge, ref shieldBounceTimer);
        AnimateAbilityChipBounce(boostBadge, ref boostBounceTimer);
    }

    private IEnumerator ReturnToMenuAfterDelayRoutine(float delaySeconds)
    {
        if (delaySeconds > 0f)
            yield return new WaitForSecondsRealtime(delaySeconds);

        OnChangeVesselClicked();
    }

    private void ShowEndScreen(bool victory)
    {
        SetHudVisible(false);
        if (endPanel != null) endPanel.SetActive(true);

        // Arm Kiosk 3-Second Auto-Return to Start Menu cleanly
        endIdleMax = victory ? kioskVictoryAutoReturnSeconds : kioskDefeatAutoReturnSeconds;
        endIdleRemaining = endIdleMax;
        lastEndKioskMsg = "";

        if (endTopAccent != null)
            endTopAccent.color = victory ? SignalYellow : AlertRed;

        bool timedOut = !victory && gameManager != null && gameManager.TimedOut;
        bool missed = !victory && gameManager != null && gameManager.TargetMissed;

        if (endTitleText != null)
        {
            endTitleText.color = victory ? SignalYellow : AlertRed;
            string lossTitle = timedOut ? "زمان به پایان رسید" : (missed ? "هدف را از دست دادید!" : "شناور منهدم شد");
            SetText(endTitleText, victory ? "ماموریت موفق!" : lossTitle);
        }

        if (endSubtitleText != null)
        {
            string lossSub = timedOut
                ? "پیش از اتمام وقت به هدف نرسیدید"
                : (missed ? "از کنار نفت‌کش هدف عبور کردید" : "برخورد با مانع دریایی");
            SetText(endSubtitleText, victory ? "با موفقیت به نفت‌کش هدف کوبیدید" : lossSub);
        }

        VesselType vessel = VesselSelectionManager.SelectedVessel;
        if (endVesselText != null)
            SetText(endVesselText, $"شناور: {SeaVesselProfile.GetPersianName(vessel)}");

        float elapsed = gameManager != null ? gameManager.ElapsedTime : 0f;
        float remaining = gameManager != null ? gameManager.RemainingTime : 0f;

        if (endElapsedTimeText != null)
            endElapsedTimeText.text = SeaLeaderboardManager.FormatTime(elapsed);

        if (endRemainingTimeText != null)
        {
            endRemainingTimeText.text = victory ? SeaLeaderboardManager.FormatTime(remaining) : "00:00.0";
            endRemainingTimeText.color = victory ? SignalYellow : MutedWhite;
        }

        latestSavedRecordId = null;
        if (victory)
        {
            string defaultName = SeaLeaderboardManager.GetNextDefaultPlayerName();
            GameDifficulty diff = difficultyManager != null ? difficultyManager.CurrentDifficulty : DifficultyManager.SelectedDifficulty;
            int rank = SeaLeaderboardManager.AddRecord(defaultName, elapsed, remaining, vessel, diff, out latestSavedRecordId);
            RefreshBestTimeDisplays();

            if (endRankText != null)
            {
                if (rank == 1)
                {
                    SetText(endRankText, "رکورد اول!");
                    endRankText.color = SignalYellow;
                }
                else if (rank > 0)
                {
                    SetText(endRankText, $"رتبه {rank}");
                    endRankText.color = PureWhite;
                }
                else
                {
                    SetText(endRankText, "تکمیل شد");
                    endRankText.color = SoftWhite;
                }
            }

            if (endNameEntryGroup != null)
                endNameEntryGroup.SetActive(rank > 0);

            if (endPlayerNameInput != null)
            {
                endPlayerNameInput.SetTextWithoutNotify(defaultName);
                UpdateRtlNameInputDisplay(defaultName);
                RefreshNameInputFocusTint(false);
            }

            if (endSaveNameFeedback != null)
            {
                SetText(endSaveNameFeedback, "نام خود را وارد کنید (اختیاری)");
                endSaveNameFeedback.color = MutedWhite;
            }
        }
        else
        {
            if (endRankText != null)
            {
                TimeRecordBestLabel(endRankText);
                endRankText.color = SoftWhite;
            }
            if (endNameEntryGroup != null)
                endNameEntryGroup.SetActive(false);
        }
    }

    private static void TimeRecordBestLabel(TMP_Text target)
    {
        var best = SeaLeaderboardManager.GetBestRecord();
        SetText(target, best != null ? SeaLeaderboardManager.FormatTime(best.completionTime) : "--:--");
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

    private void HandleTargetInSight(Transform _)
    {
        if (missionBannerBg == null) return;
        if (warningCoroutine != null) StopCoroutine(warningCoroutine);
        warningCoroutine = StartCoroutine(TargetInSightRoutine());
    }

    private IEnumerator TargetInSightRoutine()
    {
        if (progressGroup != null) progressGroup.SetActive(false);
        if (alertGroup != null) alertGroup.SetActive(true);
        if (alertBgImage != null) alertBgImage.color = new Color(0.14f, 0.34f, 0.48f, 0.96f);
        if (alertIcon != null) alertIcon.color = SignalYellow;
        if (alertTitleText != null)
        {
            alertTitleText.color = SignalYellow;
            SetText(alertTitleText, "نفت‌کش هدف در دیدرس:");
        }
        if (alertBodyText != null) SetText(alertBodyText, "مستقیم به هدف بکوبید!");

        yield return new WaitForSeconds(2.2f);
        ResetMissionBanner();
        warningCoroutine = null;
    }

    private void ResetMissionBanner()
    {
        if (missionBannerBg != null) missionBannerBg.color = Color.clear;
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
            if (alertBgImage != null)
                alertBgImage.color = flash
                    ? new Color(0.76f, 0.14f, 0.18f, 0.96f)
                    : new Color(0.36f, 0.08f, 0.12f, 0.92f);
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
    // Live Visual Updates & Leaderboard Rendering
    // =========================================================================

    private void RefreshBestTimeDisplays()
    {
        var best = SeaLeaderboardManager.GetBestRecord();
        string formatted = best != null ? SeaLeaderboardManager.FormatTime(best.completionTime) : "--:--";

        if (startBestTimeText != null)
            startBestTimeText.text = formatted;

        if (hudBestTimeValue != null)
            hudBestTimeValue.text = formatted;
    }

    private void PopulateLeaderboardUI()
    {
        IReadOnlyList<SeaLeaderboardManager.TimeRecordEntry> records = SeaLeaderboardManager.GetRecords();
        bool hasAny = records != null && records.Count > 0;

        if (recordsEmptyState != null)
            recordsEmptyState.SetActive(!hasAny);

        if (recordRows == null) return;

        for (int i = 0; i < recordRows.Length; i++)
        {
            if (recordRows[i] == null) continue;

            if (!hasAny || i >= records.Count)
            {
                recordRows[i].SetActive(false);
                continue;
            }

            recordRows[i].SetActive(true);
            var rec = records[i];
            bool isLatest = !string.IsNullOrEmpty(latestSavedRecordId) && rec.id == latestSavedRecordId;

            if (recordRowBgs != null && i < recordRowBgs.Length && recordRowBgs[i] != null)
                recordRowBgs[i].color = isLatest ? RowHighlightBg : RowNormalBg;

            Color rankColor = i == 0 ? SignalYellow : (i == 1 ? SilverRank : (i == 2 ? BronzeRank : SoftWhite));

            if (recordRankTexts != null && i < recordRankTexts.Length && recordRankTexts[i] != null)
            {
                recordRankTexts[i].text = $"#{i + 1}";
                recordRankTexts[i].color = rankColor;
            }

            if (recordNameTexts != null && i < recordNameTexts.Length && recordNameTexts[i] != null)
            {
                SetText(recordNameTexts[i], rec.playerName);
                recordNameTexts[i].color = isLatest ? SignalYellow : PureWhite;
            }

            if (recordVesselTexts != null && i < recordVesselTexts.Length && recordVesselTexts[i] != null)
            {
                SetText(recordVesselTexts[i], SeaLeaderboardManager.GetVesselPersianName(rec.vesselType));
            }

            if (recordElapsedTexts != null && i < recordElapsedTexts.Length && recordElapsedTexts[i] != null)
            {
                recordElapsedTexts[i].text = SeaLeaderboardManager.FormatTime(rec.completionTime);
            }

            if (recordRemainingTexts != null && i < recordRemainingTexts.Length && recordRemainingTexts[i] != null)
            {
                recordRemainingTexts[i].text = "+" + SeaLeaderboardManager.FormatTime(rec.remainingTime);
            }
        }
    }

    private void RefreshVesselUI(VesselType selected)
    {
        StyleVesselCard(usvCardBg, usvCardAccent, usvCardIcon, usvCardTitle, usvCardSub, selected == VesselType.Almohandes);
        StyleVesselCard(speedboatCardBg, speedboatCardAccent, speedboatCardIcon, speedboatCardTitle, speedboatCardSub, selected == VesselType.Taregh);
        StyleVesselCard(heydarCardBg, heydarCardAccent, heydarCardIcon, heydarCardTitle, heydarCardSub, selected == VesselType.Heydar110);
        StyleVesselCard(azarakhshCardBg, azarakhshCardAccent, azarakhshCardIcon, azarakhshCardTitle, azarakhshCardSub, selected == VesselType.Azarakhsh);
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
        if (bg != null) bg.color = active ? SignalYellow : DiffIdleBg;
        if (label != null) label.color = active ? DarkSlateInk : SoftWhite;
    }

    private void SelectWeatherMode(SeaWeatherMode mode)
    {
        PlayClickSound();
        startMenuAutoStartRemaining = Mathf.Max(0.5f, startMenuAutoStartSeconds);
        StormRunAtmosphereController atm = StormRunAtmosphereController.EnsureInstance();
        if (atm != null)
        {
            atm.SetWeatherMode(mode, savePref: true);
        }
        RefreshWeatherUI(mode);
    }

    private void RefreshWeatherUI(SeaWeatherMode mode)
    {
        StyleDiffPill(weatherStormyBg, weatherStormyLabel, mode == SeaWeatherMode.Stormy);
        StyleDiffPill(weatherSunnyBg, weatherSunnyLabel, mode == SeaWeatherMode.SunnyDay);
    }

    private void UpdateHudLive()
    {
        if (gameManager != null)
        {
            if (timerText != null)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(gameManager.RemainingTime));
                if (sec != lastSecShown)
                {
                    bool hadPreviousSec = lastSecShown != int.MinValue;
                    lastSecShown = sec;
                    timerText.text = $"{sec / 60:00}:{sec % 60:00}";
                    bool urgentTime = sec <= 10;
                    timerText.color = urgentTime ? AlertRed : SignalYellow;
                    if (timerEdgeAccent != null)
                        timerEdgeAccent.color = urgentTime ? AlertRed : SignalYellow;

                    if (hadPreviousSec && urgentTime && sec > 0)
                        SeaDynamicAudioController.PlayCountdownTick(sec <= 3);
                }
            }

            // Real physical course progress on the Digital Green Tactical Map (blue route + pulsing red target popup)
            float progress = gameManager.CourseProgress;
            if (progressFill != null)
            {
                RectTransform frt = progressFill.rectTransform;
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
            }

            if (progressMarker != null)
            {
                float x = Mathf.Lerp(-progressTrackWidth * 0.5f, progressTrackWidth * 0.5f, progress);
                // Subtly mirror player's lateral position in the strait onto the digital map track
                float lateralNorm = playerController != null
                    ? Mathf.Clamp(playerController.transform.position.x / 10.5f, -1f, 1f)
                    : 0f;
                float yOffset = -lateralNorm * 4.5f;
                progressMarker.anchoredPosition = new Vector2(x, yOffset);
                float headingTilt = playerController != null ? -playerController.Input.x * 12f : 0f;
                progressMarker.localRotation = Quaternion.Euler(0f, 0f, headingTilt);
            }

            int pct = Mathf.RoundToInt(progress * 100f);
            int metersLeft = Mathf.Max(0, Mathf.RoundToInt((1f - progress) * 856f));
            if ((pct != lastPctShown || Mathf.Abs(metersLeft - lastMetersShown) >= 5) && progressPercentText != null)
            {
                lastPctShown = pct;
                lastMetersShown = metersLeft;
                progressPercentText.text = $"{metersLeft}m  ·  {pct}%";
            }

            // Whisper-subtle feathered radar shimmer gliding strictly along the lower chart lane (zero overlap with text)
            if (mapSweepBar != null)
            {
                float sweepU = Mathf.Repeat(Time.time * 0.32f, 1f);
                mapSweepBar.anchoredPosition = new Vector2(Mathf.Lerp(-208f, 148f, sweepU), -11f);
            }

            // Dual Expanding Red Radar Shockwave Ping Rings around the Target
            float pingSpeed = progress >= 0.75f ? 1.35f : 0.78f;
            AnimateRedPing(mapRedPingA, mapRedPingAImg, Mathf.Repeat(Time.time * pingSpeed, 1f));
            AnimateRedPing(mapRedPingB, mapRedPingBImg, Mathf.Repeat(Time.time * pingSpeed + 0.5f, 1f));

            // Sleek Translucent Crimson Target Tag ("هدف" -> urgent "حمله!" on final approach)
            if (mapTargetPopup != null)
            {
                bool urgent = progress >= 0.75f;
                float pulseSpeed = urgent ? 8.5f : 4.0f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
                float sc = Mathf.Lerp(0.98f, urgent ? 1.06f : 1.03f, pulse);
                mapTargetPopup.localScale = new Vector3(sc, sc, 1f);

                if (mapTargetPopupBg != null)
                {
                    mapTargetPopupBg.color = Color.Lerp(
                        new Color(0.86f, 0.86f, 0.88f, 0.94f),
                        new Color(1.0f, 1.0f, 1.0f, 1.0f),
                        pulse * (urgent ? 1.0f : 0.65f));
                }

                if (urgent != lastTargetUrgent && mapTargetPopupLabel != null)
                {
                    lastTargetUrgent = urgent;
                    SetText(mapTargetPopupLabel, urgent ? "حمله!" : "هدف");
                }
            }
        }

        // Live draining progress bars & countdowns on Bottom-Center Floating Active-Ability Chips
        if (shieldController != null && shieldController.IsActive)
        {
            float rem = shieldController.RemainingTime;
            if (rem > lastShieldRawRem + 0.45f)
                shieldBounceTimer = 0.28f;
            lastShieldRawRem = rem;

            int sec = Mathf.Max(1, Mathf.CeilToInt(rem));
            if (sec != lastShieldSecShown && shieldTimerLabel != null)
            {
                lastShieldSecShown = sec;
                shieldTimerLabel.text = $"{sec}s";
            }
            if (shieldTimerBarFill != null)
            {
                float ratio = Mathf.Clamp01(rem / Mathf.Max(0.1f, shieldController.Duration));
                RectTransform brt = shieldTimerBarFill.rectTransform;
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = new Vector2(ratio, 1f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
            }
        }
        else
        {
            lastShieldRawRem = 0f;
        }

        if (speedPowerUpController != null && speedPowerUpController.IsActive)
        {
            float rem = speedPowerUpController.RemainingTime;
            if (rem > lastBoostRawRem + 0.45f)
                boostBounceTimer = 0.28f;
            lastBoostRawRem = rem;

            int sec = Mathf.Max(1, Mathf.CeilToInt(rem));
            if (sec != lastBoostSecShown && boostTimerLabel != null)
            {
                lastBoostSecShown = sec;
                boostTimerLabel.text = $"{sec}s";
            }
            if (boostTimerBarFill != null)
            {
                float ratio = Mathf.Clamp01(rem / Mathf.Max(0.1f, speedPowerUpController.Duration));
                RectTransform brt = boostTimerBarFill.rectTransform;
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = new Vector2(ratio, 1f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
            }
        }
        else
        {
            lastBoostRawRem = 0f;
        }

        AnimateAbilityChipBounce(shieldBadge, ref shieldBounceTimer);
        AnimateAbilityChipBounce(boostBadge, ref boostBounceTimer);
    }

    private static void AnimateAbilityChipBounce(GameObject badge, ref float timer)
    {
        if (badge == null || !badge.activeSelf) return;
        if (timer <= 0f)
        {
            badge.transform.localScale = Vector3.one;
            return;
        }

        timer = Mathf.Max(0f, timer - Time.unscaledDeltaTime);
        float t = 1f - (timer / 0.28f);
        float sc = 1f + 0.18f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
        badge.transform.localScale = new Vector3(sc, sc, 1f);
    }

    private static void AnimateRedPing(RectTransform rt, Image img, float phase)
    {
        if (rt == null || img == null) return;
        float sc = Mathf.Lerp(0.45f, 1.55f, phase);
        rt.localScale = new Vector3(sc, sc, 1f);
        float a = Mathf.Pow(1f - phase, 1.65f) * 0.82f;
        img.color = new Color(1.0f, 0.22f, 0.28f, a);
    }

    private void UpdateShieldVisual(bool active)
    {
        lastShieldSecShown = int.MinValue;
        if (shieldBadge != null) shieldBadge.SetActive(active);
        if (shieldBadgeBg != null) shieldBadgeBg.color = Color.white;
        if (shieldBadgeIcon != null) shieldBadgeIcon.color = active ? IceCyan : SoftWhite;
        if (!active && shieldTimerLabel != null) shieldTimerLabel.text = "";
        if (active) shieldBounceTimer = 0.28f;
        LayoutActiveAbilityDock();
    }

    private void UpdateBoostVisual(bool active)
    {
        lastBoostSecShown = int.MinValue;
        if (boostBadge != null) boostBadge.SetActive(active);
        if (boostBadgeBg != null) boostBadgeBg.color = Color.white;
        if (boostBadgeIcon != null) boostBadgeIcon.color = active ? SignalYellow : SoftWhite;
        if (!active && boostTimerLabel != null) boostTimerLabel.text = "";
        if (active) boostBounceTimer = 0.28f;
        LayoutActiveAbilityDock();
    }

    /// <summary>Keeps bottom-center floating power-up chips symmetrically centered (1 chip dead-center, 2 chips side-by-side).</summary>
    private void LayoutActiveAbilityDock()
    {
        bool shieldOn = shieldBadge != null && shieldBadge.activeSelf;
        bool boostOn = boostBadge != null && boostBadge.activeSelf;
        const float yPos = 30f;

        if (shieldOn && boostOn)
        {
            shieldBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(114f, yPos);
            boostBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(-114f, yPos);
        }
        else if (shieldOn)
        {
            shieldBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPos);
        }
        else if (boostOn)
        {
            boostBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPos);
        }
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
        float startHudAlpha = hudCanvasGroup != null ? hudCanvasGroup.alpha : 0f;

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
            if (hudCanvasGroup != null) hudCanvasGroup.alpha = Mathf.Lerp(startHudAlpha, 1f, t);
            yield return null;
        }

        SetStartVisible(false);
        SetHudVisible(true);
        fadeCoroutine = null;
    }
}
