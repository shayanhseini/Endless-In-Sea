using System;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unified Tactical Naval Combat HUD Feedback Overlay:
/// 1. Subtle screen-edge vignette pulses for Shield pickup/break, Speed Boost surge, and Missile danger.
/// 2. Live directional Missile Threat warning chevron (Left/Right/Ahead) + projected screen diamond.
/// 3. Animated Naval Target-Lock Reticle over the Enemy Carrier during the final approach with alignment guidance.
/// Non-blocking (no GraphicRaycaster), zero-GC per frame, auto-initialized on first play.
/// </summary>
public class SeaCombatHUDFeedback : MonoBehaviour
{
    public static SeaCombatHUDFeedback Instance { get; private set; }

    private Canvas hudCanvas;
    private Image edgeVignetteImg;
    private Image boostRimImg;
    private Image boostAirLinesA;
    private Image boostAirLinesB;
    private float boostAirWeight;
    private float boostAirPunch;

    // Directional Missile Warning UI
    private GameObject missileSidePillObj;
    private RectTransform missileSidePillRt;
    private Image missileSidePillBg;
    private TMP_Text missileSideText;
    private RectTransform missileDiamondRt;
    private Image missileDiamondImg;
    private TMP_Text missileDistText;
    private string lastMissileSideMsg = "";

    // Final Naval Target Lock Reticle UI
    private GameObject targetReticleObj;
    private RectTransform targetReticleRt;
    private RectTransform targetBracketRt;
    private Image targetBracketImg;
    private Image targetCenterDotImg;
    private TMP_Text targetDistLabel;
    private TMP_Text targetStatusLabel;
    private string lastTargetStatusMsg = "";
    private bool wasTargetAligned;

    // Floating Tactical Toast Callout (Launch, Ability Pickup/Extend, Near-Miss, Direct Hit)
    private GameObject toastObj;
    private RectTransform toastRt;
    private CanvasGroup toastCg;
    private Image toastAccentImg;
    private TMP_Text toastLabel;
    private float toastElapsed;
    private float toastDuration = 1.45f;
    private bool toastActive;

    // Stage 2 Shahed-136 Tactical Hull Health Bar (Bottom-Center Glass Pill + Delayed Damage Ghost + Regen Glow)
    private GameObject droneHealthObj;
    private Image droneHealthFillImg;
    private Image droneHealthGhostImg;
    private TMP_Text droneHealthTitleLabel;
    private TMP_Text droneHealthPctLabel;
    private float droneHealthGhostNorm = 1f;
    private int lastDroneHpPct = -1;
    private bool lastDroneRegenState;
    private bool droneHealthVisible;

    // Stage 2 Animated Wings-Pose Visual Guide Card (teaches player to spread arms wide like Shahed-136 wings!)
    private GameObject wingsGuideObj;
    private RectTransform wingsGuideRt;
    private CanvasGroup wingsGuideCg;
    private RectTransform wingsGuideArmsRt;
    private Image wingsGuideProgressFill;
    private Image wingsGuideLeftGlow;
    private Image wingsGuideRightGlow;
    private bool wingsGuideActive;
    private float wingsGuideElapsed;
    private float wingsGuideDuration = 5.2f;

    // Stage 1 Boat Steering-Wheel Throttle Micro-Gauge (auto-appears cleanly ONLY while gassing!)
    private GameObject boatThrottleObj;
    private CanvasGroup boatThrottleCg;
    private Image boatThrottleFillImg;
    private TMP_Text boatThrottlePctLabel;
    private int lastBoatThrottlePct = -1;
    private PlaneController boatControllerRef;

    private Color flashColor;
    private float flashPeakAlpha;
    private float flashElapsed;
    private float flashDuration;
    private bool flashActive;
    private bool finalBayAnnounced;
    private int lastTargetDistInt = -1;

    private Camera mainCam;
    private Transform playerTransform;
    private GameManager gameManager;
    private SpeedPowerUpController speedPowerUp;
    private TMP_FontAsset cachedFont;
    private bool initialized;

    private static readonly Color CyanShield = new Color(0.18f, 0.90f, 1.0f, 1f);
    private static readonly Color GoldBoost = new Color(0.98f, 0.78f, 0.18f, 1f);
    private static readonly Color AlertCrimson = new Color(0.95f, 0.22f, 0.20f, 1f);
    private static readonly Color LockedEmerald = new Color(0.20f, 0.88f, 0.58f, 1f);
    private static readonly Color SlateBg = new Color(0.06f, 0.13f, 0.21f, 0.84f);

    public static SeaCombatHUDFeedback EnsureInstance()
    {
        if (Instance != null) return Instance;
        SeaCombatHUDFeedback existing = FindFirstObjectByType<SeaCombatHUDFeedback>();
        if (existing != null)
        {
            Instance = existing;
            existing.InitializeIfNeeded();
            return existing;
        }
        GameObject go = new GameObject("SeaCombatHUDFeedback");
        SeaCombatHUDFeedback ctrl = go.AddComponent<SeaCombatHUDFeedback>();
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
        GameEvents.GameStarted += OnGameStarted;
        GameEvents.ShieldActivated += OnShieldOn;
        GameEvents.SpeedBoostActivated += OnBoostOn;
        GameEvents.FinalGroundActivated += OnFinalGroundActivated;
        GameEvents.GameOver += OnRoundEnded;
        GameEvents.Victory += OnRoundEnded;
    }

    private void OnDisable()
    {
        GameEvents.GameStarted -= OnGameStarted;
        GameEvents.ShieldActivated -= OnShieldOn;
        GameEvents.SpeedBoostActivated -= OnBoostOn;
        GameEvents.FinalGroundActivated -= OnFinalGroundActivated;
        GameEvents.GameOver -= OnRoundEnded;
        GameEvents.Victory -= OnRoundEnded;
    }

    private void OnGameStarted()
    {
        // Fast attack boats get a crisp launch callout; starter-shield vessels (Almohandes) receive their armor callout from ShieldController
        if (!VesselSelectionManager.GetActiveProfile().hasStarterShield)
            ShowFloatingToast("حرکت!  به سوی نفت‌کش هدف", GoldBoost, 1.30f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnShieldOn() => TriggerEdgeFlash(CyanShield, 0.34f, 0.45f);
    private void OnBoostOn()
    {
        TriggerEdgeFlash(GoldBoost, 0.42f, 0.56f);
        boostAirPunch = 1.0f;
    }
    private void OnFinalGroundActivated(Transform _) => finalBayAnnounced = true;

    private void OnRoundEnded()
    {
        finalBayAnnounced = false;
        wasTargetAligned = false;
        boostAirWeight = 0f;
        boostAirPunch = 0f;
        if (missileSidePillObj != null) missileSidePillObj.SetActive(false);
        if (missileDiamondRt != null) missileDiamondRt.gameObject.SetActive(false);
        if (targetReticleObj != null) targetReticleObj.SetActive(false);
        if (boostRimImg != null) boostRimImg.color = Color.clear;
        if (boostAirLinesA != null) boostAirLinesA.color = Color.clear;
        if (boostAirLinesB != null) boostAirLinesB.color = Color.clear;
        if (droneHealthObj != null && (ShahedStageManager.Instance == null || !ShahedStageManager.Instance.IsAerialStageActive))
        {
            droneHealthObj.SetActive(false);
            droneHealthVisible = false;
        }
        if (boatThrottleObj != null)
        {
            boatThrottleObj.SetActive(false);
            if (boatThrottleCg != null) boatThrottleCg.alpha = 0f;
            lastBoatThrottlePct = -1;
        }
    }

    public static void TriggerDamageFlash(float peakAlpha = 0.42f)
    {
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null) ctrl.TriggerEdgeFlash(AlertCrimson, Mathf.Clamp01(peakAlpha), 0.42f);
    }

    public static void UpdateDroneHealthHud(bool visible, float currentHp, float maxHp, bool isRegenerating)
    {
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null) ctrl.UpdateDroneHealthInternal(visible, currentHp, maxHp, isRegenerating);
    }

    private void UpdateDroneHealthInternal(bool visible, float currentHp, float maxHp, bool isRegenerating)
    {
        InitializeIfNeeded();
        if (droneHealthObj == null) return;

        if (!visible)
        {
            if (droneHealthObj.activeSelf) droneHealthObj.SetActive(false);
            droneHealthVisible = false;
            return;
        }

        if (!droneHealthVisible)
        {
            droneHealthVisible = true;
            droneHealthObj.SetActive(true);
            droneHealthGhostNorm = maxHp > 0.01f ? Mathf.Clamp01(currentHp / maxHp) : 1f;
            lastDroneHpPct = -1;
            lastDroneRegenState = !isRegenerating;
        }

        float norm = maxHp > 0.01f ? Mathf.Clamp01(currentHp / maxHp) : 0f;

        // Delayed ghost bar trails smoothly behind actual HP when damaged, snaps forward when regenerating
        if (norm >= droneHealthGhostNorm)
            droneHealthGhostNorm = norm;
        else
            droneHealthGhostNorm = Mathf.MoveTowards(droneHealthGhostNorm, norm, Time.unscaledDeltaTime * 0.45f);

        if (droneHealthGhostImg != null)
        {
            RectTransform grt = droneHealthGhostImg.rectTransform;
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = new Vector2(droneHealthGhostNorm, 1f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
        }

        Color barColor;
        if (norm > 0.60f)
            barColor = LockedEmerald;
        else if (norm > 0.30f)
            barColor = Color.Lerp(GoldBoost, LockedEmerald, (norm - 0.30f) / 0.30f);
        else
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11f);
            barColor = Color.Lerp(AlertCrimson, new Color(1.0f, 0.55f, 0.30f, 1f), pulse * 0.45f);
        }

        if (isRegenerating)
        {
            float regenPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
            barColor = Color.Lerp(barColor, new Color(0.42f, 1.0f, 0.72f, 1f), 0.28f + regenPulse * 0.24f);
        }

        if (droneHealthFillImg != null)
        {
            RectTransform frt = droneHealthFillImg.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(norm, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            droneHealthFillImg.color = barColor;
        }

        int pct = Mathf.Clamp(Mathf.CeilToInt(norm * 100f), 0, 100);
        if (pct != lastDroneHpPct && droneHealthPctLabel != null)
        {
            lastDroneHpPct = pct;
            droneHealthPctLabel.text = $"{pct}%";
            droneHealthPctLabel.color = norm <= 0.30f ? AlertCrimson : Color.white;
        }

        if (isRegenerating != lastDroneRegenState && droneHealthTitleLabel != null)
        {
            lastDroneRegenState = isRegenerating;
            SetRtlText(droneHealthTitleLabel, isRegenerating ? "در حال ترمیم بدنه +" : "سلامت بدنه شاهد ۱۳۶");
            droneHealthTitleLabel.color = isRegenerating ? LockedEmerald : new Color(0.88f, 0.94f, 1f, 0.94f);
        }
    }

    public static void TriggerShieldBreakFlash()
    {
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null) ctrl.TriggerEdgeFlash(new Color(0.55f, 0.96f, 1f, 1f), 0.58f, 0.56f);
    }

    public static void TriggerAbilityExtendFlash(bool isBoost)
    {
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null)
        {
            ctrl.TriggerEdgeFlash(isBoost ? GoldBoost : CyanShield, 0.34f, 0.40f);
            if (isBoost) ctrl.boostAirPunch = 0.85f;
        }
    }

    public static void ShowFloatingToast(string persianMessage, Color accentColor, float duration = 1.45f)
    {
        if (string.IsNullOrEmpty(persianMessage)) return;
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null) ctrl.ShowToastInternal(persianMessage, accentColor, duration);
    }

    /// <summary>
    /// Displays a crisp, animated center-screen visual guide card showing the player how to spread
    /// both arms wide like Shahed-136 wings (tilt for Left/Right, raise/lower for Up/Down altitude).
    /// </summary>
    public static void ShowDroneWingsGuide(float durationSeconds = 5.2f)
    {
        SeaCombatHUDFeedback ctrl = EnsureInstance();
        if (ctrl != null) ctrl.ShowDroneWingsGuideInternal(durationSeconds);
    }

    public static void HideDroneWingsGuide()
    {
        if (Instance == null) return;
        Instance.wingsGuideActive = false;
        if (Instance.wingsGuideObj != null) Instance.wingsGuideObj.SetActive(false);
        if (Instance.wingsGuideCg != null) Instance.wingsGuideCg.alpha = 0f;
    }

    public static bool IsDroneWingsGuideVisible => Instance != null && Instance.wingsGuideActive;

    private void ShowDroneWingsGuideInternal(float durationSeconds)
    {
        InitializeIfNeeded();
        if (wingsGuideObj == null) return;

        wingsGuideDuration = Mathf.Max(2.2f, durationSeconds);
        wingsGuideElapsed = 0f;
        wingsGuideActive = true;
        wingsGuideObj.SetActive(true);
        if (wingsGuideCg != null) wingsGuideCg.alpha = 0f;
        if (wingsGuideRt != null) wingsGuideRt.localScale = Vector3.one * 0.90f;
    }

    private void ShowToastInternal(string persianMessage, Color accentColor, float duration)
    {
        InitializeIfNeeded();
        if (toastObj == null || toastLabel == null) return;

        SetRtlText(toastLabel, persianMessage);
        toastLabel.color = Color.Lerp(Color.white, accentColor, 0.22f);
        if (toastAccentImg != null) toastAccentImg.color = accentColor;

        toastDuration = Mathf.Max(0.75f, duration);
        toastElapsed = 0f;
        toastActive = true;
        toastObj.SetActive(true);
        if (toastCg != null) toastCg.alpha = 0f;
        if (toastRt != null)
        {
            toastRt.anchoredPosition = new Vector2(0f, 276f);
            toastRt.localScale = Vector3.one * 0.88f;
        }
    }

    public void TriggerEdgeFlash(Color color, float peakAlpha, float duration)
    {
        InitializeIfNeeded();
        flashColor = color;
        flashPeakAlpha = Mathf.Clamp01(peakAlpha);
        flashDuration = Mathf.Max(0.10f, duration);
        flashElapsed = 0f;
        flashActive = true;
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        cachedFont = FindProjectFont();
        gameManager = FindFirstObjectByType<GameManager>();
        speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();
        mainCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        GameObject pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null) playerTransform = pObj.transform;

        hudCanvas = gameObject.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 15; // Above droplets (5), below Webcam PIP (40) & Transition Curtain (999)

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Sprite vignetteSprite = CreateEdgeVignetteSprite(128);
        Sprite diamondSprite = CreateDiamondSprite(64);
        Sprite reticleSprite = CreateTargetBracketSprite(128);
        Sprite dotSprite = CreateCircleSprite(32);
        Sprite alertPillSprite = CreateGlassPillSprite(256, 56, new Color(1.0f, 0.32f, 0.38f, 0.95f));
        Sprite slatePillSprite = CreateGlassPillSprite(256, 48, new Color(0.55f, 0.85f, 1.0f, 0.42f));

        // 1. Edge Flash Vignette + Subtle Boost Rim (radial anime speed lines removed cleanly!)
        edgeVignetteImg = CreateFullscreenImage("EdgeFlashVignette", vignetteSprite, Color.clear);
        boostRimImg = CreateFullscreenImage("BoostShimmerRim", vignetteSprite, Color.clear);
        boostAirLinesA = null;
        boostAirLinesB = null;

        // 2. Directional Missile Warning Pill (moves smoothly Left / Right / Top-Center)
        missileSidePillObj = new GameObject("MissileThreatPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        missileSidePillObj.transform.SetParent(transform, false);
        missileSidePillRt = missileSidePillObj.GetComponent<RectTransform>();
        missileSidePillRt.anchorMin = missileSidePillRt.anchorMax = missileSidePillRt.pivot = new Vector2(0.5f, 0.5f);
        missileSidePillRt.sizeDelta = new Vector2(236f, 44f);
        missileSidePillBg = missileSidePillObj.GetComponent<Image>();
        missileSidePillBg.sprite = alertPillSprite;
        missileSidePillBg.color = new Color(0.65f, 0.10f, 0.14f, 0.94f);
        missileSidePillBg.raycastTarget = false;
        missileSideText = CreateRtlText(missileSidePillObj.transform, "Lbl", "موشک از راست", 19f, Color.white,
            Vector2.zero, new Vector2(220f, 36f), TextAlignmentOptions.Center);
        missileSidePillObj.SetActive(false);

        // Projected Missile Diamond Marker
        GameObject mdObj = new GameObject("MissileDiamond", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        mdObj.transform.SetParent(transform, false);
        missileDiamondRt = mdObj.GetComponent<RectTransform>();
        missileDiamondRt.anchorMin = missileDiamondRt.anchorMax = missileDiamondRt.pivot = new Vector2(0.5f, 0.5f);
        missileDiamondRt.sizeDelta = new Vector2(46f, 46f);
        missileDiamondImg = mdObj.GetComponent<Image>();
        missileDiamondImg.sprite = diamondSprite;
        missileDiamondImg.color = AlertCrimson;
        missileDiamondImg.raycastTarget = false;
        missileDistText = CreatePlainText(mdObj.transform, "Dist", "", 15f, Color.white,
            new Vector2(0f, -34f), new Vector2(96f, 22f), TextAlignmentOptions.Center);
        mdObj.SetActive(false);

        // 3. Final Naval Target Lock Reticle
        targetReticleObj = new GameObject("NavalTargetReticle", typeof(RectTransform));
        targetReticleObj.transform.SetParent(transform, false);
        targetReticleRt = targetReticleObj.GetComponent<RectTransform>();
        targetReticleRt.anchorMin = targetReticleRt.anchorMax = targetReticleRt.pivot = new Vector2(0.5f, 0.5f);
        targetReticleRt.sizeDelta = new Vector2(140f, 140f);

        GameObject brObj = new GameObject("Brackets", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        brObj.transform.SetParent(targetReticleObj.transform, false);
        targetBracketRt = brObj.GetComponent<RectTransform>();
        targetBracketRt.anchorMin = targetBracketRt.anchorMax = targetBracketRt.pivot = new Vector2(0.5f, 0.5f);
        targetBracketRt.sizeDelta = new Vector2(104f, 104f);
        targetBracketImg = brObj.GetComponent<Image>();
        targetBracketImg.sprite = reticleSprite;
        targetBracketImg.color = GoldBoost;
        targetBracketImg.raycastTarget = false;

        GameObject dotObj = new GameObject("CenterDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dotObj.transform.SetParent(targetReticleObj.transform, false);
        RectTransform dRt = dotObj.GetComponent<RectTransform>();
        dRt.anchorMin = dRt.anchorMax = dRt.pivot = new Vector2(0.5f, 0.5f);
        dRt.sizeDelta = new Vector2(10f, 10f);
        targetCenterDotImg = dotObj.GetComponent<Image>();
        targetCenterDotImg.sprite = dotSprite;
        targetCenterDotImg.color = AlertCrimson;
        targetCenterDotImg.raycastTarget = false;

        targetDistLabel = CreatePlainText(targetReticleObj.transform, "TargetDist", "120m", 16f, GoldBoost,
            new Vector2(0f, 66f), new Vector2(120f, 24f), TextAlignmentOptions.Center);

        GameObject pillBgObj = new GameObject("StatusPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pillBgObj.transform.SetParent(targetReticleObj.transform, false);
        RectTransform pRt = pillBgObj.GetComponent<RectTransform>();
        pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0.5f, 0.5f);
        pRt.anchoredPosition = new Vector2(0f, -72f);
        pRt.sizeDelta = new Vector2(204f, 32f);
        Image pillImg = pillBgObj.GetComponent<Image>();
        pillImg.sprite = slatePillSprite;
        pillImg.color = Color.white;
        pillImg.raycastTarget = false;

        targetStatusLabel = CreateRtlText(pillBgObj.transform, "StatusTxt", "هدف را نشانه بگیرید", 15f, GoldBoost,
            Vector2.zero, new Vector2(188f, 26f), TextAlignmentOptions.Center);

        targetReticleObj.SetActive(false);

        // 4. Floating Tactical Glass Toast Callout (cleanly below Top-Center Map Visor, never blocks horizon)
        Sprite toastPillSprite = CreateGlassPillSprite(360, 56, new Color(0.56f, 0.88f, 1.0f, 0.45f));
        toastObj = new GameObject("FloatingTacticalToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        toastObj.transform.SetParent(transform, false);
        toastRt = toastObj.GetComponent<RectTransform>();
        toastRt.anchorMin = toastRt.anchorMax = toastRt.pivot = new Vector2(0.5f, 0.5f);
        toastRt.anchoredPosition = new Vector2(0f, 294f);
        toastRt.sizeDelta = new Vector2(330f, 48f);
        Image toastBg = toastObj.GetComponent<Image>();
        toastBg.sprite = toastPillSprite;
        toastBg.color = Color.white;
        toastBg.raycastTarget = false;
        toastCg = toastObj.GetComponent<CanvasGroup>();
        toastCg.alpha = 0f;
        toastCg.interactable = false;
        toastCg.blocksRaycasts = false;

        GameObject accBar = new GameObject("AccentLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accBar.transform.SetParent(toastObj.transform, false);
        RectTransform accRt = accBar.GetComponent<RectTransform>();
        accRt.anchorMin = new Vector2(0.18f, 0f);
        accRt.anchorMax = new Vector2(0.82f, 0f);
        accRt.pivot = new Vector2(0.5f, 0f);
        accRt.anchoredPosition = new Vector2(0f, 2f);
        accRt.sizeDelta = new Vector2(0f, 3.5f);
        toastAccentImg = accBar.GetComponent<Image>();
        toastAccentImg.color = GoldBoost;
        toastAccentImg.raycastTarget = false;

        toastLabel = CreateRtlText(toastObj.transform, "ToastLabel", "", 21f, Color.white,
            new Vector2(0f, 2f), new Vector2(304f, 36f), TextAlignmentOptions.Center);
        toastObj.SetActive(false);

        // 5. Stage 2 Shahed-136 Tactical Hull Health Bar (Bottom-Center Glass Pill — zero HUD/webcam overlap!)
        Sprite hpPillSprite = CreateGlassPillSprite(396, 62, new Color(0.32f, 0.90f, 0.72f, 0.55f));
        droneHealthObj = new GameObject("ShahedHealthBarHud", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        droneHealthObj.transform.SetParent(transform, false);
        RectTransform hpRt = droneHealthObj.GetComponent<RectTransform>();
        hpRt.anchorMin = hpRt.anchorMax = new Vector2(0.5f, 0f);
        hpRt.pivot = new Vector2(0.5f, 0f);
        hpRt.anchoredPosition = new Vector2(0f, 36f);
        hpRt.sizeDelta = new Vector2(396f, 62f);
        Image hpBg = droneHealthObj.GetComponent<Image>();
        hpBg.sprite = hpPillSprite;
        hpBg.color = Color.white;
        hpBg.raycastTarget = false;

        droneHealthTitleLabel = CreateRtlText(droneHealthObj.transform, "HealthTitle", "سلامت بدنه شاهد ۱۳۶", 16f,
            new Color(0.88f, 0.94f, 1f, 0.94f), new Vector2(54f, 13f), new Vector2(246f, 26f), TextAlignmentOptions.Right);

        GameObject pctGo = new GameObject("HealthPct", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        pctGo.transform.SetParent(droneHealthObj.transform, false);
        RectTransform pctRt = pctGo.GetComponent<RectTransform>();
        pctRt.anchorMin = pctRt.anchorMax = pctRt.pivot = new Vector2(0.5f, 0.5f);
        pctRt.anchoredPosition = new Vector2(-132f, 13f);
        pctRt.sizeDelta = new Vector2(88f, 26f);
        droneHealthPctLabel = pctGo.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) droneHealthPctLabel.font = cachedFont;
        droneHealthPctLabel.fontSize = 17f;
        droneHealthPctLabel.fontStyle = FontStyles.Bold;
        droneHealthPctLabel.alignment = TextAlignmentOptions.Left;
        droneHealthPctLabel.color = Color.white;
        droneHealthPctLabel.raycastTarget = false;
        droneHealthPctLabel.text = "100%";

        // Track background
        GameObject hpTrack = new GameObject("HealthTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpTrack.transform.SetParent(droneHealthObj.transform, false);
        RectTransform trRt = hpTrack.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0f, 0f);
        trRt.anchorMax = new Vector2(1f, 0f);
        trRt.pivot = new Vector2(0.5f, 0f);
        trRt.offsetMin = new Vector2(20f, 11f);
        trRt.offsetMax = new Vector2(-20f, 23f);
        Image trImg = hpTrack.GetComponent<Image>();
        trImg.color = new Color(0.02f, 0.06f, 0.11f, 0.86f);
        trImg.raycastTarget = false;

        // Delayed damage-drain ghost bar
        GameObject hpGhost = new GameObject("HealthGhostFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpGhost.transform.SetParent(hpTrack.transform, false);
        RectTransform gRt = hpGhost.GetComponent<RectTransform>();
        gRt.anchorMin = Vector2.zero;
        gRt.anchorMax = Vector2.one;
        gRt.offsetMin = Vector2.zero;
        gRt.offsetMax = Vector2.zero;
        droneHealthGhostImg = hpGhost.GetComponent<Image>();
        droneHealthGhostImg.color = new Color(1.0f, 0.90f, 0.60f, 0.78f);
        droneHealthGhostImg.raycastTarget = false;

        // Live health fill bar
        GameObject hpFill = new GameObject("HealthFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        hpFill.transform.SetParent(hpTrack.transform, false);
        RectTransform fRt = hpFill.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        droneHealthFillImg = hpFill.GetComponent<Image>();
        droneHealthFillImg.color = LockedEmerald;
        droneHealthFillImg.raycastTarget = false;

        droneHealthObj.SetActive(false);

        // 6. Stage 2 Animated Wings-Pose Guide Overlay Card (clear pilot silhouette + animated wing-arms demo!)
        BuildDroneWingsGuideOverlay();

        // 7. Stage 1 Boat Steering-Wheel Throttle Micro-Gauge (sleek bottom-center glass bar, auto-hides when 0%)
        BuildBoatThrottleGauge();
    }

    private void BuildBoatThrottleGauge()
    {
        Sprite pill = CreateGlassPillSprite(264, 44, new Color(0.98f, 0.72f, 0.18f, 0.62f));
        boatThrottleObj = new GameObject("BoatThrottleGauge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        boatThrottleObj.transform.SetParent(transform, false);
        RectTransform rt = boatThrottleObj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 34f);
        rt.sizeDelta = new Vector2(264f, 44f);

        Image bg = boatThrottleObj.GetComponent<Image>();
        bg.sprite = pill;
        bg.color = Color.white;
        bg.raycastTarget = false;

        boatThrottleCg = boatThrottleObj.GetComponent<CanvasGroup>();
        boatThrottleCg.alpha = 0f;
        boatThrottleCg.interactable = false;
        boatThrottleCg.blocksRaycasts = false;

        CreateRtlText(boatThrottleObj.transform, "ThrottleTitle", "گاز شناور", 14f,
            new Color(0.98f, 0.86f, 0.45f, 0.96f), new Vector2(46f, 8f), new Vector2(140f, 20f), TextAlignmentOptions.Right);

        boatThrottlePctLabel = CreatePlainText(boatThrottleObj.transform, "ThrottlePct", "0%", 14f, Color.white,
            new Vector2(-78f, 8f), new Vector2(72f, 20f), TextAlignmentOptions.Left);

        GameObject track = new GameObject("ThrottleTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        track.transform.SetParent(boatThrottleObj.transform, false);
        RectTransform trRt = track.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0f, 0f);
        trRt.anchorMax = new Vector2(1f, 0f);
        trRt.pivot = new Vector2(0.5f, 0f);
        trRt.offsetMin = new Vector2(18f, 8f);
        trRt.offsetMax = new Vector2(-18f, 16f);
        Image trImg = track.GetComponent<Image>();
        trImg.color = new Color(0.02f, 0.06f, 0.11f, 0.86f);
        trImg.raycastTarget = false;

        GameObject fill = new GameObject("ThrottleFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        RectTransform fRt = fill.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = new Vector2(0f, 1f);
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        boatThrottleFillImg = fill.GetComponent<Image>();
        boatThrottleFillImg.color = GoldBoost;
        boatThrottleFillImg.raycastTarget = false;

        boatThrottleObj.SetActive(false);
    }

    private void BuildDroneWingsGuideOverlay()
    {
        Sprite cardSprite = CreateGlassPillSprite(680, 326, new Color(0.24f, 0.88f, 1.0f, 0.82f));
        wingsGuideObj = new GameObject("ShahedWingsPoseGuide", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        wingsGuideObj.transform.SetParent(transform, false);
        wingsGuideRt = wingsGuideObj.GetComponent<RectTransform>();
        wingsGuideRt.anchorMin = wingsGuideRt.anchorMax = wingsGuideRt.pivot = new Vector2(0.5f, 0.5f);
        wingsGuideRt.anchoredPosition = new Vector2(0f, 48f);
        wingsGuideRt.sizeDelta = new Vector2(680f, 326f);

        Image cardBg = wingsGuideObj.GetComponent<Image>();
        cardBg.sprite = cardSprite;
        cardBg.color = new Color(1f, 1f, 1f, 0.96f);
        cardBg.raycastTarget = false;

        wingsGuideCg = wingsGuideObj.GetComponent<CanvasGroup>();
        wingsGuideCg.alpha = 0f;
        wingsGuideCg.interactable = false;
        wingsGuideCg.blocksRaycasts = false;

        // Top glowing gold accent stripe
        GameObject topStripe = new GameObject("TopAccent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        topStripe.transform.SetParent(wingsGuideObj.transform, false);
        RectTransform tsRt = topStripe.GetComponent<RectTransform>();
        tsRt.anchorMin = new Vector2(0.14f, 1f);
        tsRt.anchorMax = new Vector2(0.86f, 1f);
        tsRt.pivot = new Vector2(0.5f, 1f);
        tsRt.anchoredPosition = new Vector2(0f, -4f);
        tsRt.sizeDelta = new Vector2(0f, 4f);
        Image tsImg = topStripe.GetComponent<Image>();
        tsImg.color = GoldBoost;
        tsImg.raycastTarget = false;

        // Header title
        CreateRtlText(wingsGuideObj.transform, "GuideHeader", "مرحله دوم — هدایت پهپاد شاهد ۱۳۶", 21f, GoldBoost,
            new Vector2(0f, 126f), new Vector2(620f, 34f), TextAlignmentOptions.Center);

        // Center Diagram Container (Pilot torso + animated outstretched wing-arms + glowing motion cues)
        GameObject diagRoot = new GameObject("PoseDiagram", typeof(RectTransform));
        diagRoot.transform.SetParent(wingsGuideObj.transform, false);
        RectTransform dRt = diagRoot.GetComponent<RectTransform>();
        dRt.anchorMin = dRt.anchorMax = dRt.pivot = new Vector2(0.5f, 0.5f);
        dRt.anchoredPosition = new Vector2(0f, 24f);
        dRt.sizeDelta = new Vector2(440f, 146f);

        // Subtle Shahed-136 delta wing backdrop silhouette behind pilot
        GameObject wingBgObj = new GameObject("DeltaWingBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wingBgObj.transform.SetParent(diagRoot.transform, false);
        RectTransform wbRt = wingBgObj.GetComponent<RectTransform>();
        wbRt.anchorMin = wbRt.anchorMax = wbRt.pivot = new Vector2(0.5f, 0.5f);
        wbRt.anchoredPosition = new Vector2(0f, 2f);
        wbRt.sizeDelta = new Vector2(340f, 132f);
        Image wbImg = wingBgObj.GetComponent<Image>();
        wbImg.sprite = CreateShahedSilhouetteSprite(340, 132);
        wbImg.color = new Color(0.22f, 0.86f, 1.0f, 0.24f);
        wbImg.raycastTarget = false;

        // Static Pilot Torso & Head silhouette
        GameObject bodyObj = new GameObject("PilotBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bodyObj.transform.SetParent(diagRoot.transform, false);
        RectTransform bRt = bodyObj.GetComponent<RectTransform>();
        bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = new Vector2(0f, -2f);
        bRt.sizeDelta = new Vector2(140f, 138f);
        Image bImg = bodyObj.GetComponent<Image>();
        bImg.sprite = CreatePilotTorsoSprite(140, 138);
        bImg.color = Color.white;
        bImg.raycastTarget = false;

        // Animated Outstretched Arms (pivoted at shoulder center so they tilt left/right and lift up/down!)
        GameObject armsObj = new GameObject("AnimatedWingArms", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        armsObj.transform.SetParent(diagRoot.transform, false);
        wingsGuideArmsRt = armsObj.GetComponent<RectTransform>();
        wingsGuideArmsRt.anchorMin = wingsGuideArmsRt.anchorMax = wingsGuideArmsRt.pivot = new Vector2(0.5f, 0.5f);
        wingsGuideArmsRt.anchoredPosition = new Vector2(0f, 10f);
        wingsGuideArmsRt.sizeDelta = new Vector2(320f, 76f);
        Image armsImg = armsObj.GetComponent<Image>();
        armsImg.sprite = CreatePilotWingArmsSprite(320, 76);
        armsImg.color = Color.white;
        armsImg.raycastTarget = false;

        // Left / Right wing-tip glow indicators
        Sprite tipDot = CreateCircleSprite(40);
        GameObject lgObj = new GameObject("LeftWingCue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lgObj.transform.SetParent(diagRoot.transform, false);
        RectTransform lgRt = lgObj.GetComponent<RectTransform>();
        lgRt.anchorMin = lgRt.anchorMax = lgRt.pivot = new Vector2(0.5f, 0.5f);
        lgRt.anchoredPosition = new Vector2(-188f, 10f);
        lgRt.sizeDelta = new Vector2(30f, 30f);
        wingsGuideLeftGlow = lgObj.GetComponent<Image>();
        wingsGuideLeftGlow.sprite = tipDot;
        wingsGuideLeftGlow.color = CyanShield;
        wingsGuideLeftGlow.raycastTarget = false;

        GameObject rgObj = new GameObject("RightWingCue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rgObj.transform.SetParent(diagRoot.transform, false);
        RectTransform rgRt = rgObj.GetComponent<RectTransform>();
        rgRt.anchorMin = rgRt.anchorMax = rgRt.pivot = new Vector2(0.5f, 0.5f);
        rgRt.anchoredPosition = new Vector2(188f, 10f);
        rgRt.sizeDelta = new Vector2(30f, 30f);
        wingsGuideRightGlow = rgObj.GetComponent<Image>();
        wingsGuideRightGlow.sprite = tipDot;
        wingsGuideRightGlow.color = GoldBoost;
        wingsGuideRightGlow.raycastTarget = false;

        CreateRtlText(diagRoot.transform, "LeftCueLbl", "چپ", 16f, CyanShield,
            new Vector2(-188f, -20f), new Vector2(72f, 24f), TextAlignmentOptions.Center);
        CreateRtlText(diagRoot.transform, "RightCueLbl", "راست", 16f, GoldBoost,
            new Vector2(188f, -20f), new Vector2(72f, 24f), TextAlignmentOptions.Center);

        // Bold Main Instruction
        CreateRtlText(wingsGuideObj.transform, "GuideMainText", "دست‌های خود را مانند بال‌های پهپاد از دو طرف باز کنید!", 23f, Color.white,
            new Vector2(0f, -74f), new Vector2(640f, 38f), TextAlignmentOptions.Center);

        // Secondary Control Breakdown
        CreateRtlText(wingsGuideObj.transform, "GuideSubText", "کج کردن دست‌ها = چپ و راست   ·   بالا و پایین بردن = ارتفاع", 17f,
            new Color(0.68f, 0.93f, 1.0f, 0.95f), new Vector2(0f, -112f), new Vector2(630f, 30f), TextAlignmentOptions.Center);

        // Bottom smooth countdown progress bar
        GameObject barTrack = new GameObject("GuideTimerTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barTrack.transform.SetParent(wingsGuideObj.transform, false);
        RectTransform btRt = barTrack.GetComponent<RectTransform>();
        btRt.anchorMin = new Vector2(0f, 0f);
        btRt.anchorMax = new Vector2(1f, 0f);
        btRt.pivot = new Vector2(0.5f, 0f);
        btRt.offsetMin = new Vector2(34f, 14f);
        btRt.offsetMax = new Vector2(-34f, 20f);
        Image btImg = barTrack.GetComponent<Image>();
        btImg.color = new Color(0.03f, 0.08f, 0.14f, 0.85f);
        btImg.raycastTarget = false;

        GameObject barFill = new GameObject("GuideTimerFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barFill.transform.SetParent(barTrack.transform, false);
        RectTransform bfRt = barFill.GetComponent<RectTransform>();
        bfRt.anchorMin = Vector2.zero;
        bfRt.anchorMax = Vector2.one;
        bfRt.offsetMin = Vector2.zero;
        bfRt.offsetMax = Vector2.zero;
        wingsGuideProgressFill = barFill.GetComponent<Image>();
        wingsGuideProgressFill.color = CyanShield;
        wingsGuideProgressFill.raycastTarget = false;

        wingsGuideObj.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!initialized) return;

        UpdateEdgeFlashes();
        UpdateFloatingToast();
        UpdateDroneWingsGuide();

        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        bool playing = gameManager != null && gameManager.State == GameState.Playing && Time.timeScale > 0.01f;
        if (!playing)
        {
            if (missileSidePillObj != null && missileSidePillObj.activeSelf) missileSidePillObj.SetActive(false);
            if (missileDiamondRt != null && missileDiamondRt.gameObject.activeSelf) missileDiamondRt.gameObject.SetActive(false);
            if (targetReticleObj != null && targetReticleObj.activeSelf) targetReticleObj.SetActive(false);
            if (boatThrottleObj != null && boatThrottleObj.activeSelf)
            {
                boatThrottleObj.SetActive(false);
                if (boatThrottleCg != null) boatThrottleCg.alpha = 0f;
            }
            if (boostRimImg != null) boostRimImg.color = Color.clear;
            if (boostAirLinesA != null) boostAirLinesA.color = Color.clear;
            if (boostAirLinesB != null) boostAirLinesB.color = Color.clear;
            return;
        }

        if (mainCam == null) mainCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (playerTransform == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) playerTransform = pObj.transform;
        }

        UpdateBoostRim();
        UpdateBoatThrottleGauge();
        UpdateMissileWarning();
        UpdateTargetLockReticle();
    }

    private void UpdateBoatThrottleGauge()
    {
        if (boatThrottleObj == null || boatThrottleCg == null || boatThrottleFillImg == null)
            return;

        bool aerialActive = ShahedStageManager.Instance != null && ShahedStageManager.Instance.IsAerialStageActive;
        if (aerialActive)
        {
            if (boatThrottleObj.activeSelf) boatThrottleObj.SetActive(false);
            return;
        }

        if (boatControllerRef == null)
            boatControllerRef = FindFirstObjectByType<PlaneController>();

        float thr = boatControllerRef != null ? boatControllerRef.CurrentThrottle : 0f;
        float targetAlpha = thr > 0.025f ? 0.96f : 0f;
        if (targetAlpha > 0f && !boatThrottleObj.activeSelf)
            boatThrottleObj.SetActive(true);

        if (!boatThrottleObj.activeSelf)
            return;

        float fadeRate = targetAlpha > boatThrottleCg.alpha ? 12f : 7f;
        boatThrottleCg.alpha = Mathf.Lerp(boatThrottleCg.alpha, targetAlpha, 1f - Mathf.Exp(-fadeRate * Time.unscaledDeltaTime));
        if (targetAlpha <= 0f && boatThrottleCg.alpha < 0.02f)
        {
            boatThrottleCg.alpha = 0f;
            boatThrottleObj.SetActive(false);
            return;
        }

        RectTransform frt = boatThrottleFillImg.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(Mathf.Clamp01(thr), 1f);
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        boatThrottleFillImg.color = Color.Lerp(CyanShield, GoldBoost, Mathf.Clamp01(thr * 1.15f));

        int pct = Mathf.Clamp(Mathf.RoundToInt(thr * 100f), 0, 100);
        if (pct != lastBoatThrottlePct && boatThrottlePctLabel != null)
        {
            lastBoatThrottlePct = pct;
            boatThrottlePctLabel.text = $"{pct}%";
        }
    }

    private void UpdateEdgeFlashes()
    {
        if (edgeVignetteImg == null) return;
        if (!flashActive)
        {
            if (edgeVignetteImg.color.a > 0.001f)
                edgeVignetteImg.color = Color.clear;
            return;
        }

        flashElapsed += Time.unscaledDeltaTime;
        if (flashElapsed >= flashDuration)
        {
            flashActive = false;
            edgeVignetteImg.color = Color.clear;
            return;
        }

        float t = flashElapsed / flashDuration;
        float env = Mathf.Clamp01(t / 0.14f) * Mathf.Pow(1f - t, 1.75f);
        edgeVignetteImg.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashPeakAlpha * env);
    }

    private void UpdateFloatingToast()
    {
        if (!toastActive || toastObj == null || toastRt == null || toastCg == null)
            return;

        toastElapsed += Time.unscaledDeltaTime;
        if (toastElapsed >= toastDuration)
        {
            toastActive = false;
            toastCg.alpha = 0f;
            toastObj.SetActive(false);
            return;
        }

        const float inDur = 0.16f;
        const float outDur = 0.28f;
        float alpha;
        float yPos = 294f;
        float scale = 1f;

        if (toastElapsed < inDur)
        {
            float u = toastElapsed / inDur;
            float ease = 1f - (1f - u) * (1f - u);
            alpha = ease;
            yPos = Mathf.Lerp(276f, 294f, ease);
            scale = Mathf.Lerp(0.88f, 1.02f, ease);
        }
        else if (toastElapsed > toastDuration - outDur)
        {
            float u = Mathf.Clamp01((toastElapsed - (toastDuration - outDur)) / outDur);
            alpha = 1f - u * u;
            yPos = Mathf.Lerp(294f, 308f, u);
            scale = Mathf.Lerp(1.0f, 0.96f, u);
        }
        else
        {
            alpha = 1f;
            scale = Mathf.Lerp(toastRt.localScale.x, 1.0f, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        toastCg.alpha = alpha;
        toastRt.anchoredPosition = new Vector2(0f, yPos);
        toastRt.localScale = new Vector3(scale, scale, 1f);
    }

    private void UpdateDroneWingsGuide()
    {
        if (!wingsGuideActive || wingsGuideObj == null || wingsGuideCg == null)
            return;

        wingsGuideElapsed += Time.unscaledDeltaTime;
        if (wingsGuideElapsed >= wingsGuideDuration)
        {
            wingsGuideActive = false;
            wingsGuideCg.alpha = 0f;
            wingsGuideObj.SetActive(false);
            return;
        }

        float fadeIn = Mathf.Clamp01(wingsGuideElapsed / 0.30f);
        float fadeOut = Mathf.Clamp01((wingsGuideDuration - wingsGuideElapsed) / 0.55f);
        wingsGuideCg.alpha = Mathf.Min(fadeIn, fadeOut);

        if (wingsGuideRt != null)
        {
            float scaleT = Mathf.SmoothStep(0.90f, 1.0f, fadeIn);
            wingsGuideRt.localScale = Vector3.one * scaleT;
        }

        // Smooth live animation demonstrating arms spread wide like Shahed-136 wings:
        // Rolls left/right and lifts up/down cleanly so the player immediately copies the gesture!
        if (wingsGuideArmsRt != null)
        {
            float t = wingsGuideElapsed;
            float rollDeg = Mathf.Sin(t * 2.5f) * 16.5f;
            float liftY = Mathf.Sin(t * 1.45f) * 9.0f;
            wingsGuideArmsRt.localRotation = Quaternion.Euler(0f, 0f, rollDeg);
            wingsGuideArmsRt.anchoredPosition = new Vector2(0f, 10f + liftY);

            if (wingsGuideLeftGlow != null)
            {
                float la = 0.35f + 0.65f * Mathf.Clamp01(rollDeg / 16.5f);
                wingsGuideLeftGlow.color = new Color(CyanShield.r, CyanShield.g, CyanShield.b, la);
            }
            if (wingsGuideRightGlow != null)
            {
                float ra = 0.35f + 0.65f * Mathf.Clamp01(-rollDeg / 16.5f);
                wingsGuideRightGlow.color = new Color(GoldBoost.r, GoldBoost.g, GoldBoost.b, ra);
            }
        }

        if (wingsGuideProgressFill != null)
        {
            float remNorm = Mathf.Clamp01(1f - (wingsGuideElapsed / wingsGuideDuration));
            RectTransform rt = wingsGuideProgressFill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(remNorm, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    private void UpdateBoostRim()
    {
        if (speedPowerUp == null) speedPowerUp = FindFirstObjectByType<SpeedPowerUpController>();
        bool boosting = speedPowerUp != null && speedPowerUp.IsActive;
        float dt = Time.deltaTime;

        if (boostRimImg != null)
        {
            float targetA = boosting ? (0.07f + 0.03f * Mathf.Sin(Time.time * 8f)) : 0f;
            Color cur = boostRimImg.color;
            float nextA = Mathf.Lerp(cur.a, targetA, 1f - Mathf.Exp(-8f * dt));
            boostRimImg.color = new Color(GoldBoost.r, GoldBoost.g, GoldBoost.b, nextA);
        }

        // Animated dual-layer peripheral aerial speed lines zooming outward across the sky/edges during boost!
        float targetAir = boosting ? 1f : 0f;
        boostAirWeight = Mathf.Lerp(boostAirWeight, targetAir, 1f - Mathf.Exp(-(boosting ? 11f : 5.5f) * dt));
        boostAirPunch = Mathf.MoveTowards(boostAirPunch, 0f, dt * 2.2f);

        if (boostAirLinesA != null && boostAirLinesB != null)
        {
            if (boostAirWeight < 0.005f)
            {
                boostAirLinesA.color = Color.clear;
                boostAirLinesB.color = Color.clear;
            }
            else
            {
                float speedScale = 1f + boostAirPunch * 0.45f;
                float phaseA = Mathf.Repeat(Time.time * 2.35f, 1f);
                float phaseB = Mathf.Repeat(Time.time * 2.35f + 0.5f, 1f);

                float scaleA = Mathf.Lerp(0.94f, 1.24f, phaseA);
                float scaleB = Mathf.Lerp(0.94f, 1.24f, phaseB);
                boostAirLinesA.rectTransform.localScale = new Vector3(scaleA, scaleA, 1f);
                boostAirLinesB.rectTransform.localScale = new Vector3(scaleB, scaleB, 1f);

                float envA = Mathf.Sin(phaseA * Mathf.PI);
                float envB = Mathf.Sin(phaseB * Mathf.PI);
                float baseAlpha = Mathf.Clamp01((0.52f + 0.24f * boostAirPunch) * boostAirWeight);

                // Crisp wind-white with sunlit ice-cyan shimmer
                boostAirLinesA.color = new Color(0.94f, 0.99f, 1.0f, baseAlpha * envA * speedScale);
                boostAirLinesB.color = new Color(1.0f, 0.96f, 0.84f, baseAlpha * 0.85f * envB * speedScale);
            }
        }
    }

    private void UpdateMissileWarning()
    {
        Missile closest = null;
        float closestDist = float.MaxValue;
        Vector3 playerPos = playerTransform != null ? playerTransform.position : Vector3.zero;

        for (int i = Missile.ActiveMissiles.Count - 1; i >= 0; i--)
        {
            Missile m = Missile.ActiveMissiles[i];
            if (m == null || !m.gameObject.activeInHierarchy || !m.IsActivelyHoming)
                continue;

            float d = Vector3.Distance(m.transform.position, playerPos);
            if (d < closestDist && d < 185f)
            {
                closestDist = d;
                closest = m;
            }
        }

        if (closest == null)
        {
            if (missileSidePillObj.activeSelf) missileSidePillObj.SetActive(false);
            if (missileDiamondRt.gameObject.activeSelf) missileDiamondRt.gameObject.SetActive(false);
            return;
        }

        // Subtle crimson threat pulse when missile is very close (< 75m)
        if (!flashActive && closestDist < 75f)
        {
            float urgency = 1f - Mathf.Clamp01(closestDist / 75f);
            float pulse = (0.10f + 0.22f * urgency) * Mathf.Abs(Mathf.Sin(Time.time * (6f + urgency * 8f)));
            edgeVignetteImg.color = new Color(AlertCrimson.r, AlertCrimson.g, AlertCrimson.b, pulse);
        }

        // Determine left / center / right directional warning relative to player
        Vector3 curvedMissilePos = SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.EvaluateCurvedWorldPos(closest.transform.position)
            : closest.transform.position;

        float dx = curvedMissilePos.x - playerPos.x;
        string sideMsg;
        Vector2 pillPos;
        if (dx < -2.4f)
        {
            sideMsg = "◀ موشک از چپ!";
            pillPos = new Vector2(-640f, 120f);
        }
        else if (dx > 2.4f)
        {
            sideMsg = "موشک از راست! ▶";
            pillPos = new Vector2(640f, 120f);
        }
        else
        {
            sideMsg = "▲ موشک روبه‌رو!";
            pillPos = new Vector2(0f, 320f);
        }

        missileSidePillObj.SetActive(true);
        missileSidePillRt.anchoredPosition = Vector2.Lerp(missileSidePillRt.anchoredPosition, pillPos, 1f - Mathf.Exp(-12f * Time.deltaTime));
        float blink = 0.68f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 11f));
        missileSidePillBg.color = new Color(0.76f * blink, 0.10f, 0.10f, 0.88f);
        if (sideMsg != lastMissileSideMsg)
        {
            lastMissileSideMsg = sideMsg;
            SetRtlText(missileSideText, sideMsg);
        }

        // Project world missile position onto screen diamond
        if (mainCam != null && TryProjectToCanvas(curvedMissilePos, out Vector2 screenLocal, out bool inFront))
        {
            missileDiamondRt.gameObject.SetActive(inFront);
            if (inFront)
            {
                missileDiamondRt.anchoredPosition = new Vector2(
                    Mathf.Clamp(screenLocal.x, -860f, 860f),
                    Mathf.Clamp(screenLocal.y, -440f, 420f));
                float pulseScale = 0.90f + 0.22f * Mathf.Abs(Mathf.Sin(Time.time * 12f));
                missileDiamondRt.localScale = Vector3.one * pulseScale;
                missileDistText.text = $"{Mathf.RoundToInt(closestDist)}m";
            }
        }
        else
        {
            missileDiamondRt.gameObject.SetActive(false);
        }
    }

    private void UpdateTargetLockReticle()
    {
        Transform targetTf = FinallTarget.ActiveTargetTransform;
        bool inFinalStretch = gameManager != null && (gameManager.CourseProgress >= 0.72f || finalBayAnnounced);
        if (targetTf == null || !targetTf.gameObject.activeInHierarchy || !inFinalStretch || mainCam == null || SeaRocketStrikeController.IsStrikeActive)
        {
            if (targetReticleObj.activeSelf) targetReticleObj.SetActive(false);
            return;
        }

        Vector3 rawAimPos = targetTf.position + Vector3.up * 3.8f;
        Vector3 curvedAimPos = SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.EvaluateCurvedWorldPos(rawAimPos)
            : rawAimPos;

        float dist = playerTransform != null
            ? Mathf.Max(0f, targetTf.position.z - playerTransform.position.z)
            : 100f;

        if (dist < 4f || dist > 380f || !TryProjectToCanvas(curvedAimPos, out Vector2 canvasPos, out bool inFront) || !inFront)
        {
            if (targetReticleObj.activeSelf) targetReticleObj.SetActive(false);
            return;
        }

        targetReticleObj.SetActive(true);
        targetReticleRt.anchoredPosition = new Vector2(
            Mathf.Clamp(canvasPos.x, -820f, 820f),
            Mathf.Clamp(canvasPos.y, -380f, 380f));

        // Alignment check: Broadside-angled Oil Tanker standoff rocket corridor spans +-16.5m
        float playerX = playerTransform != null ? playerTransform.position.x : 0f;
        float deltaX = targetTf.position.x - playerX;
        bool aligned = Mathf.Abs(deltaX) <= 13.5f;

        Color reticleCol = aligned ? LockedEmerald : (Mathf.Abs(deltaX) <= 16.5f ? GoldBoost : AlertCrimson);
        targetBracketImg.color = reticleCol;
        targetCenterDotImg.color = aligned ? LockedEmerald : AlertCrimson;
        targetDistLabel.color = reticleCol;
        int distInt = Mathf.RoundToInt(dist);
        if (distInt != lastTargetDistInt)
        {
            lastTargetDistInt = distInt;
            targetDistLabel.text = $"{distInt}m";
        }

        // Dynamic bracket size snaps tight when locked-on, breathes gently when seeking alignment
        float baseSize = Mathf.Lerp(128f, 82f, Mathf.Clamp01(1f - dist / 240f));
        float animSize = aligned
            ? baseSize * (0.94f + 0.05f * Mathf.Sin(Time.time * 9f))
            : baseSize * (1.12f + 0.08f * Mathf.Sin(Time.time * 5f));
        targetBracketRt.sizeDelta = Vector2.Lerp(targetBracketRt.sizeDelta, new Vector2(animSize, animSize), 1f - Mathf.Exp(-10f * Time.deltaTime));
        targetBracketRt.localRotation = aligned
            ? Quaternion.Lerp(targetBracketRt.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * Time.deltaTime))
            : Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 3f) * 8f);

        string statusMsg;
        if (aligned) statusMsg = dist < 175f ? "قفل موشک · شلیک در ۱۲۰ متر!" : "قفل روی هدف · مستقیم!";
        else if (deltaX > 0f) statusMsg = "فرمون به راست ▶";
        else statusMsg = "◀ فرمون به چپ";

        if (statusMsg != lastTargetStatusMsg)
        {
            lastTargetStatusMsg = statusMsg;
            SetRtlText(targetStatusLabel, statusMsg);
            targetStatusLabel.color = reticleCol;
        }

        if (aligned && !wasTargetAligned)
            SeaDynamicAudioController.PlayTargetLockPing(locked: true);
        wasTargetAligned = aligned;
    }

    private bool TryProjectToCanvas(Vector3 worldPos, out Vector2 canvasLocalPos, out bool inFront)
    {
        Vector3 vp = mainCam.WorldToViewportPoint(worldPos);
        inFront = vp.z > 0.5f;
        RectTransform canvasRt = hudCanvas.transform as RectTransform;
        Vector2 size = canvasRt != null ? canvasRt.rect.size : new Vector2(1920f, 1080f);
        canvasLocalPos = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y);
        return true;
    }

    // ---- UI & Procedural Crisp Vector Sprites ----
    private Image CreateFullscreenImage(string name, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private TMP_Text CreateRtlText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        RTLTextMeshPro rtl = go.GetComponent<RTLTextMeshPro>();
        if (cachedFont != null) rtl.font = cachedFont;
        rtl.Farsi = true;
        rtl.PreserveNumbers = false;
        rtl.FixTags = true;
        rtl.fontSize = size;
        rtl.fontStyle = FontStyles.Bold;
        rtl.alignment = align;
        rtl.color = color;
        rtl.raycastTarget = false;
        rtl.text = text;
        rtl.UpdateText();
        return rtl;
    }

    private TMP_Text CreatePlainText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) tmp.font = cachedFont;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    private static void SetRtlText(TMP_Text target, string value)
    {
        if (target == null) return;
        if (target is RTLTextMeshPro rtl)
        {
            rtl.text = value;
            rtl.UpdateText();
        }
        else target.text = value;
    }

    private static TMP_FontAsset FindProjectFont()
    {
        TMP_Text[] all = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        TMP_FontAsset fallback = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].font == null) continue;
            if (fallback == null) fallback = all[i].font;
            string n = all[i].font.name;
            if (n.IndexOf("Vazir", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Iran", StringComparison.OrdinalIgnoreCase) >= 0)
                return all[i].font;
        }
        return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
    }

    private static Sprite CreateEdgeVignetteSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                float rad = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                float d = Mathf.Max(edge * 0.85f, rad);
                float a = Mathf.Clamp01((d - 0.58f) / 0.42f);
                a = a * a;
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>
    /// Generates a crisp radial ring of tapered aerodynamic wind-streaks strictly around the screen
    /// outer perimeter (center 54% stays 100% transparent so navigation & obstacles remain unobstructed).
    /// </summary>
    private static Sprite CreateRadialSpeedLinesSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;

        // Deterministic varied radial rays around 360 degrees
        const int rayCount = 60;
        float[] rayAngles = new float[rayCount];
        float[] rayStarts = new float[rayCount];
        float[] rayWidths = new float[rayCount];
        float[] rayStrengths = new float[rayCount];
        for (int i = 0; i < rayCount; i++)
        {
            float jitter = Mathf.Sin(i * 12.9898f) * 0.42f;
            rayAngles[i] = ((i + jitter) / rayCount) * (Mathf.PI * 2f);
            float h1 = Mathf.Repeat(Mathf.Sin(i * 78.233f) * 43758.5453f, 1f);
            float h2 = Mathf.Repeat(Mathf.Sin(i * 39.425f + 1.7f) * 24634.6345f, 1f);
            rayStarts[i] = Mathf.Lerp(0.54f, 0.78f, h1);
            rayWidths[i] = Mathf.Lerp(0.0085f, 0.020f, h2);
            rayStrengths[i] = Mathf.Lerp(0.55f, 1.0f, h1 * 0.5f + h2 * 0.5f);
        }

        for (int y = 0; y < size; y++)
        {
            float ny = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r < 0.52f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                float ang = Mathf.Atan2(ny, nx);
                if (ang < 0f) ang += Mathf.PI * 2f;

                // Check nearest bucket & neighbors for fast O(1) generation
                int approx = Mathf.FloorToInt((ang / (Mathf.PI * 2f)) * rayCount) % rayCount;
                float bestA = 0f;
                for (int d = -2; d <= 2; d++)
                {
                    int idx = (approx + d + rayCount) % rayCount;
                    float da = Mathf.Abs(ang - rayAngles[idx]);
                    if (da > Mathf.PI) da = (Mathf.PI * 2f) - da;

                    float halfW = rayWidths[idx] * Mathf.Lerp(0.55f, 1.45f, Mathf.Clamp01((r - 0.52f) / 0.65f));
                    if (da >= halfW) continue;

                    float startR = rayStarts[idx];
                    if (r < startR) continue;

                    float radMask = Mathf.Clamp01((r - startR) / 0.28f);
                    float edgeFade = Mathf.Clamp01(1f - Mathf.Max(0f, r - 1.28f) * 3.5f);
                    float angMask = 1f - (da / halfW);
                    angMask *= angMask;

                    // Slightly stronger across upper sky & side air flanks
                    float skyBias = ny > -0.35f ? 1.0f : 0.72f;
                    float val = angMask * radMask * edgeFade * rayStrengths[idx] * skyBias;
                    if (val > bestA) bestA = val;
                }

                px[y * size + x] = bestA > 0.002f ? new Color(1f, 1f, 1f, Mathf.Clamp01(bestA)) : Color.clear;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateDiamondSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float maxD = size * 0.44f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / maxD;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.84f) * 9.5f);
                float fill = d < 0.76f ? 0.16f : 0f;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(ring, fill));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateTargetBracketSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        int pad = 6;
        int thick = 6;
        int arm = size / 4;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                bool onH = dy >= pad && dy < pad + thick && dx >= pad && dx < pad + arm;
                bool onV = dx >= pad && dx < pad + thick && dy >= pad && dy < pad + arm;
                px[y * size + x] = (onH || onV) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float c = (size - 1) * 0.5f;
        float r = size * 0.44f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01((r - d) * 0.8f + 0.5f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateGlassPillSprite(int w, int h, Color borderCol)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
        float radius = h * 0.24f;
        Color fillBot = new Color(0.05f, 0.12f, 0.20f, 0.88f);
        Color fillTop = new Color(0.09f, 0.19f, 0.29f, 0.88f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(radius, radius);
                float d = Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
                float mask = Mathf.Clamp01(0.75f - d);
                if (mask <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                Color col = Color.Lerp(fillBot, fillTop, v);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.5f) / 1.6f);
                if (rim > 0.01f)
                    col = Color.Lerp(col, borderCol, rim * borderCol.a);
                col.a *= mask;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 1e-5f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>Draws a clean stylized Shahed-136 delta-wing drone silhouette for the pose guide backdrop.</summary>
    private static Sprite CreateShahedSilhouetteSprite(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        float cx = w * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)(h - 1); // 0 bottom, 1 top
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x - cx) / (w * 0.5f); // 0 center, 1 edge
                // Delta wing triangle tapering from wide rear (ny=0.18) to sharp nose (ny=0.92)
                float maxWingX = ny >= 0.16f && ny <= 0.92f ? Mathf.Lerp(0.90f, 0.05f, (ny - 0.16f) / 0.76f) : 0f;
                // Center fuselage spine
                bool inWing = dx <= maxWingX && ny >= 0.16f && ny <= 0.92f;
                // Wingtip vertical fins
                bool inFin = dx >= 0.84f && dx <= 0.92f && ny >= 0.12f && ny <= 0.36f;
                px[y * w + x] = (inWing || inFin) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Draws a clean anti-aliased human pilot head & torso silhouette (arms animated separately!).</summary>
    private static Sprite CreatePilotTorsoSprite(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        Vector2 headC = new Vector2(w * 0.5f, h * 0.78f);
        float headR = h * 0.135f;
        Vector2 torsoTop = new Vector2(w * 0.5f, h * 0.56f);
        Vector2 torsoBot = new Vector2(w * 0.5f, h * 0.22f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dHead = Vector2.Distance(p, headC) - headR;
                // Tapered shoulders-to-waist capsule
                float tTorso = Mathf.Clamp01((p.y - torsoBot.y) / Mathf.Max(1f, torsoTop.y - torsoBot.y));
                float halfW = Mathf.Lerp(w * 0.15f, w * 0.21f, tTorso);
                float dTorso = DistToSegment(p, torsoBot, torsoTop) - halfW;
                // Short neck
                float dNeck = DistToSegment(p, new Vector2(w * 0.5f, h * 0.58f), new Vector2(w * 0.5f, h * 0.67f)) - w * 0.06f;

                float d = Mathf.Min(dHead, Mathf.Min(dTorso, dNeck));
                float a = Mathf.Clamp01(0.8f - d * 0.7f);
                px[y * w + x] = a > 0.005f ? new Color(0.92f, 0.97f, 1.0f, a) : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Draws wide outstretched pilot arms with glowing emerald/cyan hand grips for live wing-roll animation.</summary>
    private static Sprite CreatePilotWingArmsSprite(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        float cy = h * 0.50f;
        Vector2 leftHand = new Vector2(w * 0.10f, cy);
        Vector2 rightHand = new Vector2(w * 0.90f, cy);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dArm = DistToSegment(p, leftHand, rightHand) - (h * 0.135f);
                float dLeftOrb = Vector2.Distance(p, leftHand) - (h * 0.23f);
                float dRightOrb = Vector2.Distance(p, rightHand) - (h * 0.23f);

                float armA = Mathf.Clamp01(0.8f - dArm * 0.7f);
                float orbA = Mathf.Clamp01(0.8f - Mathf.Min(dLeftOrb, dRightOrb) * 0.7f);

                if (orbA > 0.01f)
                {
                    Color orbCol = p.x < w * 0.5f ? CyanShield : GoldBoost;
                    Color baseCol = Color.Lerp(new Color(0.92f, 0.97f, 1.0f, 1f), orbCol, 0.85f);
                    px[y * w + x] = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Max(armA, orbA));
                }
                else if (armA > 0.005f)
                {
                    // Subtle emerald-white wing bar connecting hands
                    px[y * w + x] = new Color(0.32f, 0.94f, 0.72f, armA * 0.96f);
                }
                else
                {
                    px[y * w + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
