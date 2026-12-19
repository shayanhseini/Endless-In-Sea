using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CameraTransitionController : MonoBehaviour
{
    public static bool PendingTopVisionArrival { get; private set; }
    public static bool PendingTopVisionRestartArrival { get; private set; }

    [Header("References")]
    [SerializeField] private Transform gameplayPoint;
    [SerializeField] private PlaneCameraController planeCameraController;
    [SerializeField] private GameManager gameManager;

    [Header("Company Transition Branding")]
    [SerializeField] private Sprite transitionLogoSprite;
    [SerializeField] private Vector2 transitionLogoSize = new Vector2(640f, 250f);

    [Header("Start -> Gameplay Transition")]
    [SerializeField] private float moveDuration = 1.0f;

    [SerializeField, Range(0f, 1f)]
    private float gameStartProgress = 0.5f;

    [Header("Top-Vision Menu & Restart Transition")]
    [SerializeField] private float topVisionHeight = 34f;
    [SerializeField] private float topVisionBackOffset = 5f;
    [SerializeField] private float liftUpDuration = 0.70f;
    [SerializeField] private float exitLogoHoldDuration = 0.28f;
    [SerializeField] private float arrivalLogoHoldDuration = 0.42f;
    [SerializeField] private float descendDuration = 1.12f;

    private Coroutine transitionCoroutine;
    private Vector3 menuWaitPosition;
    private Quaternion menuWaitRotation;
    private bool playMenuArrivalOnStart;
    private bool playRestartArrivalOnStart;

    private CanvasGroup curtainGroup;
    private GameObject curtainCanvasObj;
    private Image logoImage;
    private RectTransform logoRect;
    private CanvasGroup logoGroup;

    public bool IsTransitioning => transitionCoroutine != null || playMenuArrivalOnStart || playRestartArrivalOnStart;

    public static void PrepareTopVisionMenuArrival()
    {
        PendingTopVisionArrival = true;
        PendingTopVisionRestartArrival = false;
    }

    public static void PrepareTopVisionRestartArrival()
    {
        PendingTopVisionRestartArrival = true;
        PendingTopVisionArrival = false;
    }

    private void Awake()
    {
        menuWaitPosition = transform.position;
        menuWaitRotation = transform.rotation;

        if (PendingTopVisionRestartArrival)
        {
            playRestartArrivalOnStart = true;
            SnapToTopVisionWithCurtain();
        }
        else if (PendingTopVisionArrival && !GameManager.AutoRestartNextRound)
        {
            playMenuArrivalOnStart = true;
            SnapToTopVisionWithCurtain();
        }
    }

    private void Start()
    {
        if (playRestartArrivalOnStart)
        {
            PendingTopVisionRestartArrival = false;
            playRestartArrivalOnStart = false;
            transitionCoroutine = StartCoroutine(DescendFromTopVisionToGameplay());
        }
        else if (playMenuArrivalOnStart)
        {
            PendingTopVisionArrival = false;
            playMenuArrivalOnStart = false;
            transitionCoroutine = StartCoroutine(DescendFromTopVisionToMenu());
        }
    }

    private void OnDestroy()
    {
        if (curtainCanvasObj != null)
            Destroy(curtainCanvasObj);
    }

    private void SnapToTopVisionWithCurtain()
    {
        if (planeCameraController != null)
            planeCameraController.enabled = false;

        ComputeTopVisionPose(out Vector3 topPos, out Quaternion topRot);
        transform.SetPositionAndRotation(topPos, topRot);

        EnsureCurtain();
        curtainGroup.alpha = 1f;
        curtainGroup.blocksRaycasts = true;
        SetLogoState(alpha: 1f, scale: 1f, yOffset: 0f);
    }

    public void SnapToGameplay()
    {
        PendingTopVisionArrival = false;
        PendingTopVisionRestartArrival = false;
        playMenuArrivalOnStart = false;
        playRestartArrivalOnStart = false;

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        HideCurtainImmediate();

        if (gameplayPoint != null)
        {
            transform.SetPositionAndRotation(
                gameplayPoint.position,
                gameplayPoint.rotation
            );
        }

        if (planeCameraController != null)
        {
            if (gameplayPoint != null)
            {
                planeCameraController.SetInitialTransform(
                    gameplayPoint.position,
                    gameplayPoint.rotation
                );
            }

            planeCameraController.StopCinematicFollow();
            planeCameraController.enabled = true;
        }
    }

    public void StartGameTransition()
    {
        if (transitionCoroutine != null)
            return;

        if (planeCameraController != null)
            planeCameraController.enabled = false;

        transitionCoroutine = StartCoroutine(MoveToGameplay());
    }

    /// <summary>
    /// Smoothly lifts camera up into Top-Vision over the Persian Gulf, displays TopVision Logo2,
    /// reloads cleanly onto the Start Menu, and descends smoothly from Top-Vision onto the Menu.
    /// </summary>
    public void PlayReturnToMenuTopVision(Action onComplete)
    {
        if (transitionCoroutine != null)
            StopCoroutine(transitionCoroutine);

        if (planeCameraController != null)
        {
            planeCameraController.StopCinematicFollow();
            planeCameraController.enabled = false;
        }

        PrepareTopVisionMenuArrival();
        transitionCoroutine = StartCoroutine(LiftToTopVisionAndReload(onComplete, liftUpDuration, exitLogoHoldDuration));
    }

    /// <summary>
    /// Smoothly lifts camera up into Top-Vision over the Persian Gulf, displays TopVision Logo2,
    /// reloads cleanly, and swoops down from Top-Vision straight into active gameplay!
    /// </summary>
    public void PlayRestartTopVision(Action onComplete)
    {
        if (transitionCoroutine != null)
            StopCoroutine(transitionCoroutine);

        if (planeCameraController != null)
        {
            planeCameraController.StopCinematicFollow();
            planeCameraController.enabled = false;
        }

        PrepareTopVisionRestartArrival();
        transitionCoroutine = StartCoroutine(LiftToTopVisionAndReload(onComplete, liftUpDuration * 0.85f, exitLogoHoldDuration * 0.85f));
    }

    private void ComputeTopVisionPose(out Vector3 topPos, out Quaternion topRot)
    {
        Vector3 focus = new Vector3(0f, SeaWaveField.SeaLevel, -174.4f);
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            focus = new Vector3(playerObj.transform.position.x * 0.5f, SeaWaveField.SeaLevel, playerObj.transform.position.z);
        }

        topPos = focus + new Vector3(0f, topVisionHeight, -topVisionBackOffset);
        Vector3 lookDir = (focus + Vector3.forward * 2.5f - topPos).normalized;
        topRot = Quaternion.LookRotation(lookDir, Vector3.forward);
    }

    private IEnumerator LiftToTopVisionAndReload(Action onComplete, float liftTime, float holdTime)
    {
        EnsureCurtain();
        curtainGroup.alpha = 0f;
        curtainGroup.blocksRaycasts = true;
        SetLogoState(alpha: 0f, scale: 0.90f, yOffset: -14f);

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        ComputeTopVisionPose(out Vector3 targetPos, out Quaternion targetRot);

        Vector3 midControl = Vector3.Lerp(startPos, targetPos, 0.45f) + new Vector3(0f, 6f, -9f);

        float elapsed = 0f;
        while (elapsed < liftTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / liftTime);
            float eased = EaseInOutCubic(t);

            transform.position = EvalQuadraticBezier(startPos, midControl, targetPos, eased);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, eased);

            float fadeT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.42f) / 0.58f));
            curtainGroup.alpha = fadeT;

            float logoT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.50f) / 0.50f));
            SetLogoState(alpha: logoT, scale: Mathf.Lerp(0.90f, 1.0f, logoT), yOffset: Mathf.Lerp(-14f, 0f, logoT));

            yield return null;
        }

        transform.SetPositionAndRotation(targetPos, targetRot);
        curtainGroup.alpha = 1f;
        SetLogoState(alpha: 1f, scale: 1f, yOffset: 0f);

        float hold = 0f;
        while (hold < holdTime)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        transitionCoroutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator DescendFromTopVisionToMenu()
    {
        EnsureCurtain();
        curtainGroup.alpha = 1f;
        curtainGroup.blocksRaycasts = true;
        SetLogoState(alpha: 1f, scale: 1f, yOffset: 0f);

        SeaUIController seaUI = FindFirstObjectByType<SeaUIController>();
        if (seaUI != null)
            seaUI.SetStartMenuArrivalAlpha(0f, interactable: false);

        float hold = 0f;
        while (hold < arrivalLogoHoldDuration)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 targetPos = menuWaitPosition;
        Quaternion targetRot = menuWaitRotation;

        Vector3 midControl = Vector3.Lerp(startPos, targetPos, 0.52f) + new Vector3(11f, 2f, 5f);

        float elapsed = 0f;
        while (elapsed < descendDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / descendDuration);

            float logoFadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.28f));
            SetLogoState(
                alpha: logoFadeOut,
                scale: Mathf.Lerp(1.04f, 1.0f, logoFadeOut),
                yOffset: Mathf.Lerp(18f, 0f, logoFadeOut)
            );

            float curtainAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.34f));
            curtainGroup.alpha = curtainAlpha;
            if (curtainAlpha <= 0.05f)
                curtainGroup.blocksRaycasts = false;

            float moveT = Mathf.Clamp01((t - 0.06f) / 0.94f);
            float eased = SmootherStep(moveT);

            transform.position = EvalQuadraticBezier(startPos, midControl, targetPos, eased);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, eased);

            if (seaUI != null)
            {
                float uiT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.62f) / 0.38f));
                seaUI.SetStartMenuArrivalAlpha(uiT, interactable: uiT >= 0.95f);
            }

            yield return null;
        }

        transform.SetPositionAndRotation(targetPos, targetRot);
        HideCurtainImmediate();

        if (seaUI != null)
            seaUI.SetStartMenuArrivalAlpha(1f, interactable: true);

        transitionCoroutine = null;
    }

    private IEnumerator DescendFromTopVisionToGameplay()
    {
        EnsureCurtain();
        curtainGroup.alpha = 1f;
        curtainGroup.blocksRaycasts = true;
        SetLogoState(alpha: 1f, scale: 1f, yOffset: 0f);

        SeaUIController seaUI = FindFirstObjectByType<SeaUIController>();
        if (seaUI != null)
            seaUI.SetHudArrivalAlpha(0f);

        float hold = 0f;
        float restartHold = arrivalLogoHoldDuration * 0.82f;
        while (hold < restartHold)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 targetPos = gameplayPoint != null ? gameplayPoint.position : menuWaitPosition;
        Quaternion targetRot = gameplayPoint != null ? gameplayPoint.rotation : menuWaitRotation;

        // Clean centered-aft tactical dive from Top-Vision straight behind the vessel!
        Vector3 midControl = Vector3.Lerp(startPos, targetPos, 0.50f) + new Vector3(0f, 3f, -10f);

        float swoopTime = descendDuration * 0.92f;
        float elapsed = 0f;
        bool started = false;

        while (elapsed < swoopTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / swoopTime);

            float logoFadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.28f));
            SetLogoState(
                alpha: logoFadeOut,
                scale: Mathf.Lerp(1.04f, 1.0f, logoFadeOut),
                yOffset: Mathf.Lerp(18f, 0f, logoFadeOut)
            );

            float curtainAlpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.34f));
            curtainGroup.alpha = curtainAlpha;
            if (curtainAlpha <= 0.05f)
                curtainGroup.blocksRaycasts = false;

            float moveT = Mathf.Clamp01((t - 0.05f) / 0.95f);
            float eased = SmootherStep(moveT);

            transform.position = EvalQuadraticBezier(startPos, midControl, targetPos, eased);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, eased);

            if (seaUI != null)
            {
                float hudT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.58f) / 0.42f));
                seaUI.SetHudArrivalAlpha(hudT);
            }

            if (!started && t >= 0.85f)
            {
                started = true;
                if (gameManager != null && gameManager.State == GameState.Waiting)
                    gameManager.StartGame();
            }

            yield return null;
        }

        transform.SetPositionAndRotation(targetPos, targetRot);
        HideCurtainImmediate();

        if (seaUI != null)
            seaUI.SetHudArrivalAlpha(1f);

        if (planeCameraController != null)
        {
            planeCameraController.SetInitialTransform(targetPos, targetRot);
            planeCameraController.StopCinematicFollow();
            planeCameraController.enabled = true;
        }

        if (!started && gameManager != null && gameManager.State == GameState.Waiting)
            gameManager.StartGame();

        transitionCoroutine = null;
    }

    private IEnumerator MoveToGameplay()
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;

        Vector3 targetPosition = gameplayPoint.position;
        Quaternion targetRotation = gameplayPoint.rotation;

        float elapsed = 0f;
        bool gameStarted = false;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / moveDuration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            transform.position = Vector3.Lerp(startPosition, targetPosition, smoothProgress);
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothProgress);

            if (!gameStarted && progress >= gameStartProgress)
            {
                gameStarted = true;
                gameManager.StartGame();
            }

            yield return null;
        }

        transform.SetPositionAndRotation(targetPosition, targetRotation);

        if (planeCameraController != null)
        {
            planeCameraController.SetInitialTransform(targetPosition, targetRotation);
            planeCameraController.enabled = true;
        }

        transitionCoroutine = null;
    }

    private void EnsureCurtain()
    {
        if (curtainGroup != null)
        {
            curtainCanvasObj.SetActive(true);
            return;
        }

        curtainCanvasObj = new GameObject(
            "TopVisionTransitionCurtain",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup)
        );
        Canvas c = curtainCanvasObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 999;

        CanvasScaler scaler = curtainCanvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        curtainGroup = curtainCanvasObj.GetComponent<CanvasGroup>();
        curtainGroup.alpha = 0f;
        curtainGroup.blocksRaycasts = false;

        GameObject bg = new GameObject("SeaCurtainFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(curtainCanvasObj.transform, false);
        RectTransform rt = bg.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = bg.GetComponent<Image>();
        img.color = new Color(0.04f, 0.12f, 0.20f, 1f);
        img.raycastTarget = true;

        if (transitionLogoSprite != null)
        {
            GameObject logoObj = new GameObject("TopVisionLogo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            logoObj.transform.SetParent(curtainCanvasObj.transform, false);

            logoRect = logoObj.GetComponent<RectTransform>();
            logoRect.anchorMin = new Vector2(0.5f, 0.5f);
            logoRect.anchorMax = new Vector2(0.5f, 0.5f);
            logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.anchoredPosition = Vector2.zero;
            logoRect.sizeDelta = transitionLogoSize;

            logoImage = logoObj.GetComponent<Image>();
            logoImage.sprite = transitionLogoSprite;
            logoImage.preserveAspect = true;
            logoImage.color = Color.white;
            logoImage.raycastTarget = false;

            logoGroup = logoObj.GetComponent<CanvasGroup>();
            logoGroup.alpha = 0f;
        }
    }

    private void SetLogoState(float alpha, float scale, float yOffset)
    {
        if (logoGroup != null)
            logoGroup.alpha = Mathf.Clamp01(alpha);
        if (logoRect != null)
        {
            logoRect.localScale = Vector3.one * scale;
            logoRect.anchoredPosition = new Vector2(0f, yOffset);
        }
    }

    private void HideCurtainImmediate()
    {
        if (curtainGroup != null)
        {
            curtainGroup.alpha = 0f;
            curtainGroup.blocksRaycasts = false;
        }
        SetLogoState(0f, 1f, 0f);
        if (curtainCanvasObj != null)
            curtainCanvasObj.SetActive(false);
    }

    private static Vector3 EvalQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1f - t;
        return (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    }

    private static float SmootherStep(float t)
    {
        return t * t * t * (t * (t * 6f - 15f) + 10f);
    }
}
