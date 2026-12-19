using System;
using System.Collections.Generic;
using DroneVision;
using DroneVision.Core;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Native Unity Computer Vision Steering-Wheel Tracker (runs directly inside Unity Editor & Desktop builds).
/// Uses Unity's built-in WebCamTexture with an adaptive face-calibrated YCbCr/RGB skin + motion + edge
/// integral-image hand detector to track both hands gripping an imaginary steering wheel (فرمون),
/// feeds MediaPipe-compatible landmarks into DroneVisionInput (ILandmarkSource), and renders a sleek
/// mirrored webcam PIP with a live rotating steering wheel overlay and Persian status feedback.
///
/// On WebGL builds, MediaPipe Pose Landmarker handles tracking in the browser template automatically,
/// so this component stays cleanly dormant on WebGL.
///
/// Shortcuts in Play Mode:
///   C : Toggle camera tracking & PIP preview on/off
///   R : Recalibrate steering wheel center & skin tone
///   V : Switch to next webcam device (if multiple cameras exist)
/// </summary>
[DisallowMultipleComponent]
public class SeaWebcamWheelTracker : MonoBehaviour, ILandmarkSource
{
    [Header("Camera Capture")]
    [SerializeField] private bool startCameraAutomatically = true;
    [SerializeField] private int requestedWidth = 320;
    [SerializeField] private int requestedHeight = 180;
    [SerializeField] private int requestedFps = 30;
    [SerializeField] private int preferredCameraIndex = 0;

    [Header("Hand / Wheel Detection Tuning")]
    [Tooltip("Minimum raw skin density (0..1) inside a hand patch to accept a detected hand.")]
    [Range(0.10f, 0.50f)] [SerializeField] private float minHandSkinDensity = 0.21f;
    [Tooltip("Minimum combined skin+motion+edge score inside a hand patch.")]
    [Range(0.05f, 0.40f)] [SerializeField] private float minHandScore = 0.11f;
    [Tooltip("Minimum horizontal separation between left and right hands (fraction of frame width).")]
    [Range(0.08f, 0.30f)] [SerializeField] private float minHandSeparation = 0.13f;

    [Header("In-Unity Preview Overlay")]
    [SerializeField] private bool showPreviewOverlay = true;
    [SerializeField] private Vector2 previewTopLeftOffset = new Vector2(28f, -118f);
    [SerializeField] private Vector2 previewSize = new Vector2(276f, 155f);

    public bool IsCameraRunning =>
#if !UNITY_WEBGL || UNITY_EDITOR
        webCam != null && webCam.isPlaying && trackingEnabled;
#else
        false;
#endif

    public bool HasWebcamHardware { get; private set; }
    public bool TrackingEnabled => trackingEnabled;

    private bool trackingEnabled = true;

#if !UNITY_WEBGL || UNITY_EDITOR
    // Fixed low-res CV processing buffer (16:9, ~8k pixels -> <0.7ms per camera frame on CPU)
    private const int ProcW = 120;
    private const int ProcH = 68;
    private const int ProcCount = ProcW * ProcH;

    private WebCamTexture webCam;
    private WebCamDevice[] devices = Array.Empty<WebCamDevice>();
    private int currentDeviceIndex = -1;

    private Color32[] rawPixels;
    private readonly float[] lumCur = new float[ProcCount];
    private readonly float[] lumPrev = new float[ProcCount];
    private readonly float[] activity = new float[ProcCount];
    private readonly float[] edgeMap = new float[ProcCount];
    private readonly float[] univSkin = new float[ProcCount];
    private readonly float[] cbBuf = new float[ProcCount];
    private readonly float[] crBuf = new float[ProcCount];
    private readonly float[] handScore = new float[ProcCount];
    private readonly float[] satA = new float[(ProcW + 1) * (ProcH + 1)];
    private readonly float[] satB = new float[(ProcW + 1) * (ProcH + 1)];

    private bool hasPrevFrame;
    private float lastProcessTime = -1f;
    private double lastTimestampMs;
    private bool hasNewPose;
    private bool sendEmptyReset;
    private readonly PoseFrame poseFrame = new PoseFrame();

    // Adaptive face model (normalized top-down 0..1 raw camera coords)
    private bool hasFace;
    private float faceX = 0.50f;
    private float faceY = 0.23f;
    private float faceRx = 0.088f;
    private float faceRy = 0.135f;
    private bool hasPersonalSkin;
    private float personalCb = 108f;
    private float personalCr = 150f;
    private float personalY = 130f;

    // Smoothed hand points in raw normalized top-down coords (0..1)
    private bool leftHandDetected;
    private bool rightHandDetected;
    private Vector2 leftHandRaw = new Vector2(0.70f, 0.62f);
    private Vector2 rightHandRaw = new Vector2(0.30f, 0.62f);
    private float leftHandSmoothConf;
    private float rightHandSmoothConf;

    // In-Unity UI Overlay elements (child of DontDestroyOnLoad object so they persist cleanly across scene reloads)
    private GameObject overlayCanvasObj;
    private GameObject pipCardObj;
    private GameObject collapsedBadgeObj;
    private RawImage webcamRawImage;
    private Image borderGlowImage;
    private RectTransform wheelRect;
    private Image wheelImage;
    private RectTransform leftDotRect;
    private Image leftDotImage;
    private RectTransform rightDotRect;
    private Image rightDotImage;
    private Image statusLedImage;
    private TMP_Text statusLabel;
    private TMP_Text angleLabel;
    private RectTransform steerMarkerRect;
    private Image steerMarkerImage;
    private Image steerFillLeft;
    private Image steerFillRight;
    private Image throttleFillUp;
    private Image throttleFillDown;
    private RectTransform throttleMarkerRect;
    private Image throttleMarkerImage;
    private TMP_Text collapsedLabel;
    private TMP_FontAsset cachedFont;
    private string lastStatusText = "";
    private float displayedWheelAngle;

    // Palette matching Endless In Sea Naval UI
    private static readonly Color SlateDark = new Color(0.06f, 0.13f, 0.20f, 0.88f);
    private static readonly Color Emerald = new Color(0.20f, 0.83f, 0.60f, 1f);
    private static readonly Color SignalYellow = new Color(0.97f, 0.79f, 0.19f, 1f);
    private static readonly Color CyanLeft = new Color(0.22f, 0.74f, 0.97f, 1f);
    private static readonly Color AmberRight = new Color(0.98f, 0.68f, 0.18f, 1f);
    private static readonly Color MutedGray = new Color(0.60f, 0.68f, 0.75f, 0.90f);

    private void Start()
    {
        trackingEnabled = startCameraAutomatically;
        BuildOverlayUI();
        if (trackingEnabled)
            StartCamera(preferredCameraIndex);
        else
            RefreshOverlayVisibility();
    }

    private void OnDestroy()
    {
        StopCamera();
    }

    private void OnApplicationQuit()
    {
        StopCamera();
    }

    private void Update()
    {
        HandleShortcuts();

        if (trackingEnabled && webCam != null && webCam.isPlaying && webCam.width >= 32 && webCam.didUpdateThisFrame)
        {
            ProcessCameraFrame();
        }

        UpdateOverlayVisuals();
    }

    private void HandleShortcuts()
    {
        if (Keyboard.current == null) return;

        // Avoid firing shortcuts while player is typing their name into the leaderboard input field
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null &&
            es.currentSelectedGameObject.GetComponent<TMP_InputField>() != null)
            return;

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            ToggleCameraTracking();
        }
        else if (Keyboard.current.rKey.wasPressedThisFrame && trackingEnabled)
        {
            RecalibrateTracker();
        }
        else if (Keyboard.current.vKey.wasPressedThisFrame && trackingEnabled)
        {
            CycleCameraDevice();
        }
    }

    public void ToggleCameraTracking()
    {
        trackingEnabled = !trackingEnabled;
        if (trackingEnabled)
        {
            StartCamera(currentDeviceIndex >= 0 ? currentDeviceIndex : preferredCameraIndex);
        }
        else
        {
            StopCamera();
            leftHandDetected = false;
            rightHandDetected = false;
            sendEmptyReset = true;
        }
        RefreshOverlayVisibility();
    }

    public void RecalibrateTracker()
    {
        hasPersonalSkin = false;
        hasFace = false;
        hasPrevFrame = false;
        Array.Clear(activity, 0, activity.Length);
        if (DroneVisionInput.Instance != null)
            DroneVisionInput.Instance.Recalibrate();
    }

    public void CycleCameraDevice()
    {
        devices = WebCamTexture.devices;
        if (devices == null || devices.Length <= 1) return;
        int next = (currentDeviceIndex + 1) % devices.Length;
        StartCamera(next);
    }

    private void StartCamera(int deviceIndex)
    {
        StopCamera();
        devices = WebCamTexture.devices;
        HasWebcamHardware = devices != null && devices.Length > 0;
        if (!HasWebcamHardware)
        {
            Debug.Log("[SeaWebcamWheelTracker] No webcam detected — keyboard / touch steering remains active.");
            RefreshOverlayVisibility();
            return;
        }

        // Prefer front-facing webcam if deviceIndex is 0
        int chosen = Mathf.Clamp(deviceIndex, 0, devices.Length - 1);
        if (deviceIndex == 0 && devices.Length > 1)
        {
            for (int i = 0; i < devices.Length; i++)
            {
                if (devices[i].isFrontFacing)
                {
                    chosen = i;
                    break;
                }
            }
        }

        currentDeviceIndex = chosen;
        string devName = devices[chosen].name;
        webCam = new WebCamTexture(devName, requestedWidth, requestedHeight, requestedFps);
        webCam.Play();
        hasPrevFrame = false;
        hasFace = false;
        hasPersonalSkin = false;
        Array.Clear(activity, 0, activity.Length);

        if (webcamRawImage != null)
            webcamRawImage.texture = webCam;

        Debug.Log($"[SeaWebcamWheelTracker] Started webcam '{devName}' ({requestedWidth}x{requestedHeight}@{requestedFps}fps).");
        RefreshOverlayVisibility();
    }

    private void StopCamera()
    {
        if (webCam != null)
        {
            if (webCam.isPlaying) webCam.Stop();
            Destroy(webCam);
            webCam = null;
        }
        if (webcamRawImage != null)
            webcamRawImage.texture = null;
    }

    // =========================================================================
    // ILandmarkSource — consumed by DroneVisionInput every Unity frame
    // =========================================================================
    public bool TryGetLatest(List<PoseFrame> poses, out double timestampMs)
    {
        if (sendEmptyReset)
        {
            sendEmptyReset = false;
            lastTimestampMs = Time.unscaledTime * 1000.0 + 3500.0;
            timestampMs = lastTimestampMs;
            poses.Clear();
            return true;
        }

        if (!hasNewPose)
        {
            timestampMs = lastTimestampMs;
            return false;
        }

        hasNewPose = false;
        timestampMs = lastTimestampMs;
        poses.Clear();
        poses.Add(poseFrame);
        return true;
    }

    // =========================================================================
    // Real-time Steering Wheel Computer Vision Pipeline (<0.7ms/frame, zero GC)
    // =========================================================================
    private void ProcessCameraFrame()
    {
        int camW = webCam.width;
        int camH = webCam.height;
        int totalCamPx = camW * camH;
        if (rawPixels == null || rawPixels.Length != totalCamPx)
            rawPixels = new Color32[totalCamPx];

        webCam.GetPixels32(rawPixels);
        bool vMirror = webCam.videoVerticallyMirrored;

        float now = Time.unscaledTime;
        float dt = lastProcessTime > 0f ? Mathf.Clamp(now - lastProcessTime, 0.005f, 0.25f) : 0.033f;
        lastProcessTime = now;

        // 1. Mild Gray-World white balance (keeps skin detection stable under warm/cool lamps)
        float sumR = 1f, sumG = 1f, sumB = 1f;
        int samples = 0;
        for (int y = 0; y < ProcH; y += 2)
        {
            int srcY = vMirror ? (y * camH) / ProcH : camH - 1 - (y * camH) / ProcH;
            int rowOff = srcY * camW;
            for (int x = 0; x < ProcW; x += 2)
            {
                Color32 c = rawPixels[rowOff + (x * camW) / ProcW];
                sumR += c.r;
                sumG += c.g;
                sumB += c.b;
                samples++;
            }
        }
        float avgR = sumR / Math.Max(1, samples);
        float avgG = sumG / Math.Max(1, samples);
        float avgB = sumB / Math.Max(1, samples);
        float avgGray = (avgR + avgG + avgB) / 3f;
        float gainR = Mathf.Clamp(avgGray / Mathf.Max(18f, avgR), 0.84f, 1.20f);
        float gainG = Mathf.Clamp(avgGray / Mathf.Max(18f, avgG), 0.84f, 1.20f);
        float gainB = Mathf.Clamp(avgGray / Mathf.Max(18f, avgB), 0.84f, 1.20f);

        // 2. Downsample to 120x68 top-down buffer + Universal YCbCr/RGB skin + Temporal motion activity
        float decay = Mathf.Exp(-dt / 3.5f);
        for (int y = 0; y < ProcH; y++)
        {
            int srcY = vMirror ? (y * camH) / ProcH : camH - 1 - (y * camH) / ProcH;
            int srcRow = srcY * camW;
            int dstRow = y * ProcW;

            for (int x = 0; x < ProcW; x++)
            {
                Color32 px = rawPixels[srcRow + (x * camW) / ProcW];
                float r = Mathf.Min(255f, px.r * gainR);
                float g = Mathf.Min(255f, px.g * gainG);
                float b = Mathf.Min(255f, px.b * gainB);

                float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                float cb = 128f - 0.168736f * r - 0.331264f * g + 0.500000f * b;
                float cr = 128f + 0.500000f * r - 0.418688f * g - 0.081312f * b;

                int idx = dstRow + x;
                lumCur[idx] = lum;
                cbBuf[idx] = cb;
                crBuf[idx] = cr;

                if (hasPrevFrame)
                {
                    float diff = Mathf.Abs(lum - lumPrev[idx]);
                    float instant = diff > 6f ? Mathf.Clamp01((diff - 6f) / 26f) : 0f;
                    activity[idx] = Mathf.Max(activity[idx] * decay, instant);
                }
                else
                {
                    activity[idx] = 0.35f;
                }
                lumPrev[idx] = lum;

                // Soft dual-space skin likelihood (handles diverse skin tones & rejects yellow walls/white shirts)
                float skin = 0f;
                if (lum > 38f && r > 62f && r > g + 5f && r > b + 10f && (r - Mathf.Min(g, b)) > 14f)
                {
                    float dCb = (cb - 103f) / 22f;
                    float dCr = (cr - 151f) / 18f;
                    float ycbcrScore = Mathf.Exp(-0.5f * (dCb * dCb + dCr * dCr));
                    float sum = r + g + b + 0.001f;
                    float rn = r / sum;
                    float gn = g / sum;
                    if (rn >= 0.355f && rn <= 0.59f && gn >= 0.245f && gn <= 0.395f && ycbcrScore > 0.16f)
                        skin = ycbcrScore;
                }
                univSkin[idx] = skin;
            }
        }
        hasPrevFrame = true;

        // 3. Fast spatial edge energy (suppresses flat beige walls while preserving hand/finger contours)
        for (int y = 1; y < ProcH - 1; y++)
        {
            int row = y * ProcW;
            for (int x = 1; x < ProcW - 1; x++)
            {
                int idx = row + x;
                float gx = Mathf.Abs(lumCur[idx + 1] - lumCur[idx - 1]);
                float gy = Mathf.Abs(lumCur[idx + ProcW] - lumCur[idx - ProcW]);
                edgeMap[idx] = Mathf.Clamp01((gx + gy) / 72f);
            }
        }

        // 4. Upper-center Face detection & Personal Skin Tone Calibration
        BuildIntegralImage(univSkin, satA);
        DetectFaceAndCalibrateSkin(dt);

        // 5. Build Hand Probability Map (Adaptive personal skin + motion + edge, Face & Neck masked out)
        float invFaceRx = 1f / Mathf.Max(0.04f, faceRx * 1.42f);
        float invFaceRy = 1f / Mathf.Max(0.06f, faceRy * 1.50f);
        float neckHalfW = faceRx * 0.68f;
        float neckBottomY = faceY + faceRy * 2.10f;

        for (int y = 0; y < ProcH; y++)
        {
            float ny = (y + 0.5f) / ProcH;
            int row = y * ProcW;
            bool borderY = y < 2 || y >= ProcH - 2;

            for (int x = 0; x < ProcW; x++)
            {
                int idx = row + x;
                if (borderY || x < 2 || x >= ProcW - 2)
                {
                    handScore[idx] = 0f;
                    continue;
                }

                float nx = (x + 0.5f) / ProcW;

                // Exclude face ellipse and neck column so the head is never tracked as a hand
                float fdx = (nx - faceX) * invFaceRx;
                float fdy = (ny - faceY) * invFaceRy;
                if (fdx * fdx + fdy * fdy < 1f)
                {
                    handScore[idx] = 0f;
                    continue;
                }
                if (Mathf.Abs(nx - faceX) < neckHalfW && ny > faceY && ny < neckBottomY)
                {
                    handScore[idx] = 0f;
                    continue;
                }

                float uSkin = univSkin[idx];
                float combinedSkin = uSkin;
                if (hasPersonalSkin && uSkin > 0.08f)
                {
                    float dCb = (cbBuf[idx] - personalCb) / 15f;
                    float dCr = (crBuf[idx] - personalCr) / 15f;
                    float lumRatio = lumCur[idx] / Mathf.Max(45f, personalY);
                    float lumOk = lumRatio >= 0.42f && lumRatio <= 1.75f ? 1f : 0.4f;
                    float pSkin = Mathf.Exp(-0.5f * (dCb * dCb + dCr * dCr)) * lumOk;
                    combinedSkin = 0.62f * pSkin + 0.38f * uSkin;
                }

                // Motion + edge boost lets moving/textured hands dominate static beige backgrounds,
                // while still holding steady when the player pauses with hands on the wheel.
                handScore[idx] = combinedSkin * (0.40f + 1.35f * activity[idx] + 0.38f * edgeMap[idx]);
            }
        }

        // 6. Integral-Image Two-Hand Steering Wheel Peak Extraction
        BuildIntegralImage(handScore, satB);
        ExtractSteeringHands(dt);

        // 7. Pack MediaPipe-compatible 33-landmark PoseFrame for DroneVisionInput
        FillPoseFrame((double)camW / Math.Max(1, camH));
        lastTimestampMs = now * 1000.0;
        hasNewPose = true;
    }

    private void DetectFaceAndCalibrateSkin(float dt)
    {
        const int radX = 7;
        const int radY = 9;
        int minX = Mathf.Max(radX + 1, Mathf.RoundToInt(ProcW * 0.24f));
        int maxX = Mathf.Min(ProcW - radX - 2, Mathf.RoundToInt(ProcW * 0.76f));
        int minY = Mathf.Max(radY + 1, Mathf.RoundToInt(ProcH * 0.06f));
        int maxY = Mathf.Min(ProcH - radY - 2, Mathf.RoundToInt(ProcH * 0.48f));
        float area = (2 * radX + 1) * (2 * radY + 1);

        float bestVal = 0f;
        int bestX = ProcW / 2;
        int bestY = ProcH / 4;

        for (int y = minY; y <= maxY; y += 2)
        {
            float ny = (y + 0.5f) / ProcH;
            for (int x = minX; x <= maxX; x += 2)
            {
                float avg = BoxSum(satA, x - radX, y - radY, x + radX, y + radY) / area;
                if (avg < 0.18f) continue;

                // Mild center & temporal continuity prior
                float nx = (x + 0.5f) / ProcW;
                float centerPrior = 1f - 0.25f * Mathf.Abs(nx - 0.5f);
                float tempPrior = 1f;
                if (hasFace)
                {
                    float dx = nx - faceX;
                    float dy = ny - faceY;
                    tempPrior = 0.80f + 0.25f * Mathf.Exp(-(dx * dx + dy * dy) / 0.03f);
                }

                float score = avg * centerPrior * tempPrior;
                if (score > bestVal)
                {
                    bestVal = score;
                    bestX = x;
                    bestY = y;
                }
            }
        }

        if (bestVal < 0.18f) return;

        // Weighted centroid & personal skin Cb/Cr sampling inside detected face window
        float wSum = 0f, cx = 0f, cy = 0f;
        float cbSum = 0f, crSum = 0f, ySum = 0f;
        int x0 = Mathf.Max(1, bestX - radX - 2);
        int x1 = Mathf.Min(ProcW - 2, bestX + radX + 2);
        int y0 = Mathf.Max(1, bestY - radY - 2);
        int y1 = Mathf.Min(ProcH - 2, bestY + radY + 2);

        for (int y = y0; y <= y1; y++)
        {
            int row = y * ProcW;
            for (int x = x0; x <= x1; x++)
            {
                float s = univSkin[row + x];
                if (s < 0.25f) continue;
                wSum += s;
                cx += s * x;
                cy += s * y;
                cbSum += s * cbBuf[row + x];
                crSum += s * crBuf[row + x];
                ySum += s * lumCur[row + x];
            }
        }

        if (wSum > 6f)
        {
            float nx = (cx / wSum + 0.5f) / ProcW;
            float ny = (cy / wSum + 0.5f) / ProcH;
            float alpha = hasFace ? (1f - Mathf.Exp(-dt * 6f)) : 1f;
            faceX = Mathf.Lerp(faceX, nx, alpha);
            faceY = Mathf.Lerp(faceY, ny, alpha);

            float estRadiusNorm = Mathf.Sqrt(wSum / Mathf.PI) / ProcW;
            float targetRx = Mathf.Clamp(estRadiusNorm * 1.15f, 0.068f, 0.125f);
            float targetRy = Mathf.Clamp(targetRx * 1.55f, 0.105f, 0.195f);
            faceRx = Mathf.Lerp(faceRx, targetRx, alpha * 0.5f);
            faceRy = Mathf.Lerp(faceRy, targetRy, alpha * 0.5f);
            hasFace = true;

            float skinAlpha = hasPersonalSkin ? (1f - Mathf.Exp(-dt * 2f)) : 1f;
            personalCb = Mathf.Lerp(personalCb, cbSum / wSum, skinAlpha);
            personalCr = Mathf.Lerp(personalCr, crSum / wSum, skinAlpha);
            personalY = Mathf.Lerp(personalY, ySum / wSum, skinAlpha);
            hasPersonalSkin = true;
        }
    }

    private void ExtractSteeringHands(float dt)
    {
        const int hr = 4; // 9x9 box (~7.5% width x 13% height)
        float boxArea = (2 * hr + 1) * (2 * hr + 1);

        int yMin = Mathf.Max(hr + 2, Mathf.RoundToInt(ProcH * Mathf.Max(0.10f, faceY - faceRy * 0.45f)));
        int yMax = Mathf.Min(ProcH - hr - 3, Mathf.RoundToInt(ProcH * 0.96f));

        // Raw camera image: Player's LEFT hand is on the +X side (> faceX); RIGHT hand is on the -X side (< faceX).
        int facePx = Mathf.Clamp(Mathf.RoundToInt(faceX * ProcW), hr + 6, ProcW - hr - 7);
        int overlapMargin = 3; // allows steep turns where one hand approaches centerline

        // Search Player's LEFT hand (+X side in raw image)
        int lMinX = Mathf.Clamp(facePx - overlapMargin, hr + 2, ProcW - hr - 3);
        int lMaxX = Mathf.Min(ProcW - hr - 3, Mathf.RoundToInt(ProcW * Mathf.Min(0.96f, faceX + 0.45f)));
        bool lFound = FindBestHandPeak(lMinX, lMaxX, yMin, yMax, hr, boxArea,
            leftHandDetected, leftHandRaw, false, Vector2.zero, out Vector2 lPos, out float lConf);

        // Search Player's RIGHT hand (-X side in raw image), enforcing minimum separation from Left hand
        int rMinX = Mathf.Max(hr + 2, Mathf.RoundToInt(ProcW * Mathf.Max(0.04f, faceX - 0.45f)));
        int rMaxX = Mathf.Clamp(facePx + overlapMargin, hr + 2, ProcW - hr - 3);
        bool rFound = FindBestHandPeak(rMinX, rMaxX, yMin, yMax, hr, boxArea,
            rightHandDetected, rightHandRaw, lFound, lPos, out Vector2 rPos, out float rConf);

        // If Left hand jumped very close to Right hand (edge case), re-verify separation
        if (lFound && rFound && Mathf.Abs(lPos.x - rPos.x) < minHandSeparation * 0.65f &&
            Vector2.Distance(lPos, rPos) < minHandSeparation)
        {
            if (lConf >= rConf) rFound = false;
            else lFound = false;
        }

        float posSmooth = 1f - Mathf.Exp(-dt * 24f);
        if (lFound)
        {
            leftHandRaw = leftHandDetected ? Vector2.Lerp(leftHandRaw, lPos, posSmooth) : lPos;
            leftHandSmoothConf = Mathf.Lerp(leftHandSmoothConf, lConf, 0.5f);
        }
        else
        {
            leftHandSmoothConf *= Mathf.Exp(-dt * 12f);
        }

        if (rFound)
        {
            rightHandRaw = rightHandDetected ? Vector2.Lerp(rightHandRaw, rPos, posSmooth) : rPos;
            rightHandSmoothConf = Mathf.Lerp(rightHandSmoothConf, rConf, 0.5f);
        }
        else
        {
            rightHandSmoothConf *= Mathf.Exp(-dt * 12f);
        }

        leftHandDetected = lFound;
        rightHandDetected = rFound;
    }

    private bool FindBestHandPeak(
        int minX, int maxX, int minY, int maxY, int hr, float boxArea,
        bool hadPrev, Vector2 prevRaw, bool avoidOther, Vector2 otherRaw,
        out Vector2 refinedRaw, out float confidence)
    {
        refinedRaw = prevRaw;
        confidence = 0f;
        if (minX > maxX || minY > maxY) return false;

        float bestRank = 0f;
        float bestRawScore = 0f;
        int bestX = -1, bestY = -1;
        float minSepSq = minHandSeparation * minHandSeparation;

        for (int y = minY; y <= maxY; y += 2)
        {
            float ny = (y + 0.5f) / ProcH;
            for (int x = minX; x <= maxX; x += 2)
            {
                float scoreAvg = BoxSum(satB, x - hr, y - hr, x + hr, y + hr) / boxArea;
                if (scoreAvg < minHandScore) continue;

                float skinAvg = BoxSum(satA, x - hr, y - hr, x + hr, y + hr) / boxArea;
                if (skinAvg < minHandSkinDensity) continue;

                float nx = (x + 0.5f) / ProcW;
                if (avoidOther)
                {
                    float odx = nx - otherRaw.x;
                    float ody = (ny - otherRaw.y) * 0.5625f;
                    if (odx * odx + ody * ody < minSepSq) continue;
                }

                // Gentle spatial continuity prior (prevents flickering onto distant background objects)
                float rank = scoreAvg;
                if (hadPrev)
                {
                    float pdx = nx - prevRaw.x;
                    float pdy = ny - prevRaw.y;
                    rank *= 0.72f + 0.34f * Mathf.Exp(-(pdx * pdx + pdy * pdy) / 0.045f);
                }

                // Slight preference for natural wheel height (chest/abdomen level)
                float idealY = Mathf.Clamp(faceY + faceRy * 2.5f, 0.42f, 0.78f);
                float dyIdeal = ny - idealY;
                rank *= 0.88f + 0.12f * Mathf.Exp(-(dyIdeal * dyIdeal) / 0.10f);

                if (rank > bestRank)
                {
                    bestRank = rank;
                    bestRawScore = scoreAvg;
                    bestX = x;
                    bestY = y;
                }
            }
        }

        if (bestX < 0) return false;

        // Refine exact hand centroid inside tight 13x13 window around peak
        const int refineR = 6;
        int rx0 = Mathf.Max(2, bestX - refineR);
        int rx1 = Mathf.Min(ProcW - 3, bestX + refineR);
        int ry0 = Mathf.Max(2, bestY - refineR);
        int ry1 = Mathf.Min(ProcH - 3, bestY + refineR);

        float wSum = 0f, sx = 0f, sy = 0f;
        for (int y = ry0; y <= ry1; y++)
        {
            int row = y * ProcW;
            for (int x = rx0; x <= rx1; x++)
            {
                float w = handScore[row + x];
                if (w < 0.05f) continue;
                wSum += w;
                sx += w * x;
                sy += w * y;
            }
        }

        if (wSum < 1.5f) return false;

        refinedRaw = new Vector2((sx / wSum + 0.5f) / ProcW, (sy / wSum + 0.5f) / ProcH);
        confidence = bestRawScore;
        return true;
    }

    private void FillPoseFrame(double aspect)
    {
        poseFrame.Aspect = aspect > 0.1 ? aspect : (16.0 / 9.0);
        Landmark[] lm = poseFrame.Landmarks;
        for (int i = 0; i < PoseFrame.Count; i++)
            lm[i] = new Landmark(faceX, 0.5, 0.0);

        // If neither face nor hands are visible, report empty/unvisible pose
        if (!hasFace && !leftHandDetected && !rightHandDetected)
            return;

        double swHalf = Mathf.Clamp(faceRx * 1.65f, 0.095f, 0.175f);
        double shoulderY = Mathf.Clamp(faceY + faceRy * 1.90f, 0.24f, 0.64f);
        double hipY = Mathf.Clamp((float)(shoulderY + faceRy * 3.15f), (float)shoulderY + 0.24f, 0.96f);

        lm[PoseFrame.Nose] = new Landmark(faceX, faceY, hasFace ? 0.96 : 0.72);
        lm[PoseFrame.LShoulder] = new Landmark(Mathf.Clamp01((float)(faceX + swHalf)), shoulderY, 0.95);
        lm[PoseFrame.RShoulder] = new Landmark(Mathf.Clamp01((float)(faceX - swHalf)), shoulderY, 0.95);
        lm[PoseFrame.LHip] = new Landmark(Mathf.Clamp01((float)(faceX + swHalf * 0.80)), hipY, 0.90);
        lm[PoseFrame.RHip] = new Landmark(Mathf.Clamp01((float)(faceX - swHalf * 0.80)), hipY, 0.90);

        if (leftHandDetected)
            lm[PoseFrame.LWrist] = new Landmark(leftHandRaw.x, leftHandRaw.y, 0.95);
        else
            lm[PoseFrame.LWrist] = new Landmark(Mathf.Clamp01((float)(faceX + swHalf)), 0.99, 0.04);

        if (rightHandDetected)
            lm[PoseFrame.RWrist] = new Landmark(rightHandRaw.x, rightHandRaw.y, 0.95);
        else
            lm[PoseFrame.RWrist] = new Landmark(Mathf.Clamp01((float)(faceX - swHalf)), 0.99, 0.04);
    }

    private static void BuildIntegralImage(float[] src, float[] sat)
    {
        int stride = ProcW + 1;
        for (int x = 0; x < stride; x++) sat[x] = 0f;

        for (int y = 0; y < ProcH; y++)
        {
            float rowSum = 0f;
            int srcRow = y * ProcW;
            int satRow = (y + 1) * stride;
            int prevSatRow = y * stride;
            sat[satRow] = 0f;

            for (int x = 0; x < ProcW; x++)
            {
                rowSum += src[srcRow + x];
                sat[satRow + x + 1] = sat[prevSatRow + x + 1] + rowSum;
            }
        }
    }

    private static float BoxSum(float[] sat, int x0, int y0, int x1, int y1)
    {
        int stride = ProcW + 1;
        int ax = x0 < 0 ? 0 : x0;
        int ay = y0 < 0 ? 0 : y0;
        int bx = x1 >= ProcW ? ProcW - 1 : x1;
        int by = y1 >= ProcH ? ProcH - 1 : y1;
        return sat[(by + 1) * stride + (bx + 1)]
             - sat[ay * stride + (bx + 1)]
             - sat[(by + 1) * stride + ax]
             + sat[ay * stride + ax];
    }

    // =========================================================================
    // In-Unity Mirrored Webcam PIP + Rotating Steering Wheel HUD Overlay
    // =========================================================================
    private void BuildOverlayUI()
    {
        if (overlayCanvasObj != null) return;

        cachedFont = FindProjectFont();

        overlayCanvasObj = new GameObject("SeaCV_WheelOverlay",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlayCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = overlayCanvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // Above HUD (0), below TopVision Logo2 transition curtain (999)

        CanvasScaler scaler = overlayCanvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Sprite wheelSprite = CreateSteeringWheelSprite(256);
        Sprite dotSprite = CreateGlowDotSprite(64);
        Sprite roundedSprite = CreateRoundedRectSprite(64, 14);

        // ---- Main Expanded PIP Card (Top-Left below Pause/BestTime bar) ----
        float cardW = previewSize.x + 12f;
        float cardH = previewSize.y + 62f;

        pipCardObj = new GameObject("WebcamWheelPIP", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pipCardObj.transform.SetParent(overlayCanvasObj.transform, false);
        RectTransform cardRt = pipCardObj.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0f, 1f);
        cardRt.anchorMax = new Vector2(0f, 1f);
        cardRt.pivot = new Vector2(0f, 1f);
        cardRt.anchoredPosition = previewTopLeftOffset;
        cardRt.sizeDelta = new Vector2(cardW, cardH);

        Image cardBg = pipCardObj.GetComponent<Image>();
        cardBg.sprite = roundedSprite;
        cardBg.type = Image.Type.Sliced;
        cardBg.color = SlateDark;
        cardBg.raycastTarget = false;

        // Border frame around webcam image
        GameObject borderObj = new GameObject("BorderGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderObj.transform.SetParent(pipCardObj.transform, false);
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = new Vector2(0.5f, 1f);
        borderRt.anchorMax = new Vector2(0.5f, 1f);
        borderRt.pivot = new Vector2(0.5f, 1f);
        borderRt.anchoredPosition = new Vector2(0f, -4f);
        borderRt.sizeDelta = new Vector2(previewSize.x + 4f, previewSize.y + 4f);
        borderGlowImage = borderObj.GetComponent<Image>();
        borderGlowImage.color = new Color(1f, 1f, 1f, 0.35f);
        borderGlowImage.raycastTarget = false;

        // Live Mirrored Webcam Feed
        GameObject camObj = new GameObject("WebcamFeed", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(RectMask2D));
        camObj.transform.SetParent(borderObj.transform, false);
        RectTransform camRt = camObj.GetComponent<RectTransform>();
        camRt.anchorMin = new Vector2(0.5f, 0.5f);
        camRt.anchorMax = new Vector2(0.5f, 0.5f);
        camRt.pivot = new Vector2(0.5f, 0.5f);
        camRt.anchoredPosition = Vector2.zero;
        camRt.sizeDelta = previewSize;
        webcamRawImage = camObj.GetComponent<RawImage>();
        webcamRawImage.uvRect = new Rect(1f, 0f, -1f, 1f); // Mirrored horizontally like a mirror
        webcamRawImage.color = Color.white;
        webcamRawImage.raycastTarget = false;

        // Rotating Steering Wheel Graphic inside Webcam Feed
        GameObject wheelObj = new GameObject("SteeringWheelGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wheelObj.transform.SetParent(camObj.transform, false);
        wheelRect = wheelObj.GetComponent<RectTransform>();
        wheelRect.anchorMin = new Vector2(0.5f, 0.5f);
        wheelRect.anchorMax = new Vector2(0.5f, 0.5f);
        wheelRect.pivot = new Vector2(0.5f, 0.5f);
        wheelRect.anchoredPosition = new Vector2(0f, -12f);
        wheelRect.sizeDelta = new Vector2(114f, 114f);
        wheelImage = wheelObj.GetComponent<Image>();
        wheelImage.sprite = wheelSprite;
        wheelImage.color = new Color(1f, 1f, 1f, 0.45f);
        wheelImage.raycastTarget = false;

        // Left & Right Hand Grip Markers
        leftDotRect = CreateHandDot(camObj.transform, "LeftHandDot", dotSprite, out leftDotImage);
        rightDotRect = CreateHandDot(camObj.transform, "RightHandDot", dotSprite, out rightDotImage);

        // Slim Vertical Throttle Gauge inside left edge of webcam feed (Up = Gas, Down = Brake)
        GameObject tTrack = new GameObject("ThrottleTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tTrack.transform.SetParent(camObj.transform, false);
        RectTransform ttRt = tTrack.GetComponent<RectTransform>();
        ttRt.anchorMin = new Vector2(0f, 0.5f);
        ttRt.anchorMax = new Vector2(0f, 0.5f);
        ttRt.pivot = new Vector2(0f, 0.5f);
        ttRt.anchoredPosition = new Vector2(8f, 0f);
        ttRt.sizeDelta = new Vector2(6f, 108f);
        Image ttImg = tTrack.GetComponent<Image>();
        ttImg.color = new Color(0.05f, 0.11f, 0.18f, 0.72f);
        ttImg.raycastTarget = false;

        GameObject tCenter = new GameObject("CenterMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tCenter.transform.SetParent(tTrack.transform, false);
        RectTransform tcRt = tCenter.GetComponent<RectTransform>();
        tcRt.anchorMin = tcRt.anchorMax = tcRt.pivot = new Vector2(0.5f, 0.5f);
        tcRt.sizeDelta = new Vector2(12f, 2f);
        tCenter.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f);
        tCenter.GetComponent<Image>().raycastTarget = false;

        throttleFillUp = CreateVertHalfFill(tTrack.transform, "ThrottleUp", true, SignalYellow);
        throttleFillDown = CreateVertHalfFill(tTrack.transform, "ThrottleDown", false, CyanLeft);

        GameObject tMarker = new GameObject("ThrottleMarker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tMarker.transform.SetParent(tTrack.transform, false);
        throttleMarkerRect = tMarker.GetComponent<RectTransform>();
        throttleMarkerRect.anchorMin = throttleMarkerRect.anchorMax = throttleMarkerRect.pivot = new Vector2(0.5f, 0.5f);
        throttleMarkerRect.sizeDelta = new Vector2(11f, 11f);
        throttleMarkerImage = tMarker.GetComponent<Image>();
        throttleMarkerImage.sprite = dotSprite;
        throttleMarkerImage.color = Color.white;
        throttleMarkerImage.raycastTarget = false;

        // Tiny Toggle Camera Button in top-right corner of webcam preview
        GameObject toggleBtnObj = new GameObject("ToggleCamBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        toggleBtnObj.transform.SetParent(camObj.transform, false);
        RectTransform tRt = toggleBtnObj.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(1f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(1f, 1f);
        tRt.anchoredPosition = new Vector2(-5f, -5f);
        tRt.sizeDelta = new Vector2(30f, 22f);
        Image tBg = toggleBtnObj.GetComponent<Image>();
        tBg.color = new Color(0.05f, 0.11f, 0.18f, 0.78f);
        Button tBtn = toggleBtnObj.GetComponent<Button>();
        tBtn.transition = Selectable.Transition.None;
        tBtn.onClick.AddListener(ToggleCameraTracking);
        CreatePlainText(toggleBtnObj.transform, "Lbl", "C", 13f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 22f), TextAlignmentOptions.Center);

        // ---- Bottom Status Bar (Row 1: LED + Persian Status + Angle | Row 2: Live Steering Bar) ----
        GameObject ledObj = new GameObject("StatusLed", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ledObj.transform.SetParent(pipCardObj.transform, false);
        RectTransform ledRt = ledObj.GetComponent<RectTransform>();
        ledRt.anchorMin = new Vector2(1f, 0f);
        ledRt.anchorMax = new Vector2(1f, 0f);
        ledRt.pivot = new Vector2(1f, 0f);
        ledRt.anchoredPosition = new Vector2(-10f, 32f);
        ledRt.sizeDelta = new Vector2(12f, 12f);
        statusLedImage = ledObj.GetComponent<Image>();
        statusLedImage.sprite = dotSprite;
        statusLedImage.color = MutedGray;
        statusLedImage.raycastTarget = false;

        statusLabel = CreateRtlText(pipCardObj.transform, "StatusText", "دست‌ها را مثل فرمون بالا بیاورید", 15f,
            Color.white, new Vector2(1f, 0f), new Vector2(-26f, 24f), new Vector2(204f, 26f), TextAlignmentOptions.MidlineRight);

        angleLabel = CreatePlainText(pipCardObj.transform, "AngleText", "0°", 14f,
            SignalYellow, new Vector2(0f, 0f), new Vector2(10f, 24f), new Vector2(46f, 26f), TextAlignmentOptions.MidlineLeft);

        // Live Analog Steering Bar (◀ ────●──── ▶)
        float barW = previewSize.x - 20f;
        GameObject barTrack = new GameObject("SteerTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barTrack.transform.SetParent(pipCardObj.transform, false);
        RectTransform barRt = barTrack.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0.5f, 0f);
        barRt.anchorMax = new Vector2(0.5f, 0f);
        barRt.pivot = new Vector2(0.5f, 0f);
        barRt.anchoredPosition = new Vector2(0f, 10f);
        barRt.sizeDelta = new Vector2(barW, 7f);
        Image trackImg = barTrack.GetComponent<Image>();
        trackImg.color = new Color(1f, 1f, 1f, 0.14f);
        trackImg.raycastTarget = false;

        // Center tick mark
        GameObject centerTick = new GameObject("CenterTick", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        centerTick.transform.SetParent(barTrack.transform, false);
        RectTransform ctRt = centerTick.GetComponent<RectTransform>();
        ctRt.anchorMin = new Vector2(0.5f, 0.5f);
        ctRt.anchorMax = new Vector2(0.5f, 0.5f);
        ctRt.sizeDelta = new Vector2(2f, 13f);
        centerTick.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.45f);
        centerTick.GetComponent<Image>().raycastTarget = false;

        // Left & Right active fill bars
        steerFillLeft = CreateBarHalfFill(barTrack.transform, "FillLeft", true, CyanLeft);
        steerFillRight = CreateBarHalfFill(barTrack.transform, "FillRight", false, AmberRight);

        // Sliding marker dot
        GameObject markerObj = new GameObject("Marker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        markerObj.transform.SetParent(barTrack.transform, false);
        steerMarkerRect = markerObj.GetComponent<RectTransform>();
        steerMarkerRect.anchorMin = new Vector2(0.5f, 0.5f);
        steerMarkerRect.anchorMax = new Vector2(0.5f, 0.5f);
        steerMarkerRect.sizeDelta = new Vector2(14f, 14f);
        steerMarkerImage = markerObj.GetComponent<Image>();
        steerMarkerImage.sprite = dotSprite;
        steerMarkerImage.color = Color.white;
        steerMarkerImage.raycastTarget = false;

        // ---- Collapsed / No-Camera Mini Pill (click or press C to re-enable) ----
        collapsedBadgeObj = new GameObject("CollapsedCamPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        collapsedBadgeObj.transform.SetParent(overlayCanvasObj.transform, false);
        RectTransform cRt = collapsedBadgeObj.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(0f, 1f);
        cRt.pivot = new Vector2(0f, 1f);
        cRt.anchoredPosition = previewTopLeftOffset;
        cRt.sizeDelta = new Vector2(226f, 38f);
        Image cBg = collapsedBadgeObj.GetComponent<Image>();
        cBg.sprite = roundedSprite;
        cBg.type = Image.Type.Sliced;
        cBg.color = SlateDark;
        Button cBtn = collapsedBadgeObj.GetComponent<Button>();
        cBtn.transition = Selectable.Transition.None;
        cBtn.onClick.AddListener(ToggleCameraTracking);

        collapsedLabel = CreateRtlText(collapsedBadgeObj.transform, "CollapsedText", "فرمون دوربین خاموش (C)", 15f,
            MutedGray, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 30f), TextAlignmentOptions.Center);
        collapsedBadgeObj.SetActive(false);

        RefreshOverlayVisibility();
    }

    private void RefreshOverlayVisibility()
    {
        if (overlayCanvasObj == null) return;
        overlayCanvasObj.SetActive(showPreviewOverlay);
        if (!showPreviewOverlay) return;

        bool expanded = trackingEnabled && HasWebcamHardware;
        if (pipCardObj != null) pipCardObj.SetActive(expanded);
        if (collapsedBadgeObj != null)
        {
            collapsedBadgeObj.SetActive(!expanded);
            if (!expanded && collapsedLabel != null)
            {
                string txt = HasWebcamHardware ? "فرمون دوربین خاموش (کلید C)" : "بدون وب‌کم · کنترل کیبورد";
                SetRtlText(collapsedLabel, txt);
            }
        }
    }

    private void UpdateOverlayVisuals()
    {
        if (!showPreviewOverlay || pipCardObj == null || !pipCardObj.activeSelf) return;

        // Keep UV vertical mirroring synced once webcam initializes
        if (webcamRawImage != null && webCam != null && webCam.width >= 32)
        {
            webcamRawImage.uvRect = webCam.videoVerticallyMirrored
                ? new Rect(1f, 1f, -1f, -1f)
                : new Rect(1f, 0f, -1f, 1f);
        }

        DroneVisionInput vision = DroneVisionInput.Instance;
        bool locked = vision != null && vision.IsLocked;
        bool grip = vision != null && vision.WingsOpen;
        float roll = (locked && grip) ? vision.Roll : 0f;
        float throttle = (locked && grip) ? vision.Throttle : 0f;
        float wheelDeg = (vision != null && grip) ? vision.WheelAngleDeg : 0f;
        displayedWheelAngle = Mathf.Lerp(displayedWheelAngle, wheelDeg, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));

        // Choose live state color
        Color accent;
        if (!locked)
            accent = grip ? SignalYellow : MutedGray;
        else if (!grip)
            accent = SignalYellow;
        else if (roll < -0.08f)
            accent = CyanLeft;
        else if (roll > 0.08f)
            accent = AmberRight;
        else
            accent = Emerald;

        if (borderGlowImage != null)
            borderGlowImage.color = Color.Lerp(borderGlowImage.color, accent, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        if (statusLedImage != null)
            statusLedImage.color = accent;

        // Update Hand Grip Dots & Rotating Steering Wheel Graphic on mirrored preview
        float w = previewSize.x;
        float h = previewSize.y;

        if (leftDotRect != null)
        {
            leftDotRect.gameObject.SetActive(leftHandDetected);
            if (leftHandDetected)
            {
                leftDotRect.anchoredPosition = RawToPreviewLocal(leftHandRaw, w, h);
                leftDotImage.color = grip ? accent : SignalYellow;
            }
        }
        if (rightDotRect != null)
        {
            rightDotRect.gameObject.SetActive(rightHandDetected);
            if (rightHandDetected)
            {
                rightDotRect.anchoredPosition = RawToPreviewLocal(rightHandRaw, w, h);
                rightDotImage.color = grip ? accent : SignalYellow;
            }
        }

        if (wheelRect != null && wheelImage != null)
        {
            if (leftHandDetected && rightHandDetected)
            {
                Vector2 lUi = RawToPreviewLocal(leftHandRaw, w, h);
                Vector2 rUi = RawToPreviewLocal(rightHandRaw, w, h);
                Vector2 mid = (lUi + rUi) * 0.5f;
                float dist = Mathf.Clamp(Vector2.Distance(lUi, rUi) * 1.06f, 76f, 148f);

                wheelRect.anchoredPosition = Vector2.Lerp(wheelRect.anchoredPosition, mid, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
                wheelRect.sizeDelta = Vector2.Lerp(wheelRect.sizeDelta, new Vector2(dist, dist), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                // Clockwise turn (RIGHT, +deg) = negative Z rotation in Unity UI
                wheelRect.localRotation = Quaternion.Euler(0f, 0f, -displayedWheelAngle);
                Color wc = accent;
                wc.a = locked ? 0.90f : 0.72f;
                wheelImage.color = wc;
            }
            else
            {
                // Soft pulsing ghost guide steering wheel showing the player where to hold their hands
                float pulse = 0.28f + 0.14f * Mathf.Sin(Time.unscaledTime * 3.2f);
                wheelRect.anchoredPosition = Vector2.Lerp(wheelRect.anchoredPosition, new Vector2(0f, -16f), 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
                wheelRect.sizeDelta = Vector2.Lerp(wheelRect.sizeDelta, new Vector2(114f, 114f), 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
                wheelRect.localRotation = Quaternion.Lerp(wheelRect.localRotation, Quaternion.identity, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
                wheelImage.color = new Color(1f, 1f, 1f, pulse);
            }
        }

        // Update Persian status text (Steering + Throttle)
        string statusMsg;
        if (locked && grip)
        {
            string steerPart = roll < -0.10f ? "چپ" : (roll > 0.10f ? "راست" : "مستقیم");
            if (throttle > 0.14f)
                statusMsg = $"گاز · {steerPart}";
            else if (throttle < -0.14f)
                statusMsg = $"ترمز · {steerPart}";
            else if (roll < -0.10f)
                statusMsg = "فرمون: گردش به چپ";
            else if (roll > 0.10f)
                statusMsg = "فرمون: گردش به راست";
            else
                statusMsg = "فرمون متصل · کروز";
        }
        else if (locked)
        {
            statusMsg = "هر دو دست را روی فرمون نگه دارید";
        }
        else if (grip)
        {
            int pct = vision != null ? Mathf.RoundToInt(vision.LockProgress * 100f) : 0;
            statusMsg = $"در حال قفل روی فرمون... {pct}%";
        }
        else if (leftHandDetected || rightHandDetected)
        {
            statusMsg = "هر دو دست را مثل فرمون بالا بیاورید";
        }
        else
        {
            statusMsg = "دست‌ها را مثل فرمون بالا بیاورید";
        }

        if (statusMsg != lastStatusText && statusLabel != null)
        {
            lastStatusText = statusMsg;
            SetRtlText(statusLabel, statusMsg);
        }

        if (angleLabel != null)
        {
            int degInt = Mathf.RoundToInt(displayedWheelAngle);
            angleLabel.text = grip ? $"{Mathf.Abs(degInt)}°" : "--";
            angleLabel.color = grip ? accent : MutedGray;
        }

        // Update Steering Bar
        float halfBar = (previewSize.x - 20f) * 0.5f;
        if (steerMarkerRect != null)
        {
            steerMarkerRect.anchoredPosition = new Vector2(roll * halfBar, 0f);
            steerMarkerImage.color = accent;
        }
        if (steerFillLeft != null)
            steerFillLeft.rectTransform.sizeDelta = new Vector2(roll < 0f ? (-roll * halfBar) : 0f, 7f);
        if (steerFillRight != null)
            steerFillRight.rectTransform.sizeDelta = new Vector2(roll > 0f ? (roll * halfBar) : 0f, 7f);

        // Update Vertical Throttle Bar
        const float halfThrotBar = 54f;
        Color throtColor = throttle > 0.12f ? SignalYellow : (throttle < -0.12f ? CyanLeft : Emerald);
        if (throttleMarkerRect != null)
        {
            throttleMarkerRect.anchoredPosition = new Vector2(0f, throttle * halfThrotBar);
            throttleMarkerImage.color = grip ? throtColor : MutedGray;
        }
        if (throttleFillUp != null)
            throttleFillUp.rectTransform.sizeDelta = new Vector2(6f, throttle > 0f ? (throttle * halfThrotBar) : 0f);
        if (throttleFillDown != null)
            throttleFillDown.rectTransform.sizeDelta = new Vector2(6f, throttle < 0f ? (-throttle * halfThrotBar) : 0f);
    }

    private static Vector2 RawToPreviewLocal(Vector2 rawTopDown, float boxW, float boxH)
    {
        float mirrorX = 1f - rawTopDown.x;
        return new Vector2((mirrorX - 0.5f) * boxW, (0.5f - rawTopDown.y) * boxH);
    }

    private static RectTransform CreateHandDot(Transform parent, string name, Sprite sprite, out Image img)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(24f, 24f);
        img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = Emerald;
        img.raycastTarget = false;
        go.SetActive(false);
        return rt;
    }

    private static Image CreateBarHalfFill(Transform parent, string name, bool isLeft, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(isLeft ? 1f : 0f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 7f);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image CreateVertHalfFill(Transform parent, string name, bool isUp, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, isUp ? 0f : 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(6f, 0f);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private TMP_Text CreateRtlText(Transform parent, string name, string text, float size, Color color,
        Vector2 anchorPivot, Vector2 pos, Vector2 sizeDelta, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorPivot;
        rt.anchorMax = anchorPivot;
        rt.pivot = anchorPivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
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

    private TMP_Text CreatePlainText(Transform parent, string name, string text, float size, Color color,
        Vector2 anchorPivot, Vector2 pos, Vector2 sizeDelta, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorPivot;
        rt.anchorMax = anchorPivot;
        rt.pivot = anchorPivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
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
        else
        {
            target.text = value;
        }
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

    // ---- Crisp Procedural Vector-Style Sprites (zero external asset dependency) ----
    private static Sprite CreateSteeringWheelSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] cols = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        float rOuter = size * 0.455f;
        float rInner = size * 0.365f;
        float rHub = size * 0.125f;
        float spokeHalfW = size * 0.036f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;
                bool isTopMark = false;

                // Outer steering wheel rim
                float rimA = SmoothStep(rOuter + 1.5f, rOuter - 1.5f, dist) *
                             SmoothStep(rInner - 1.5f, rInner + 1.5f, dist);
                a = Mathf.Max(a, rimA);

                // Top 12-o'clock centering stripe
                if (dy > rInner - 2f && Mathf.Abs(dx) < size * 0.032f && rimA > 0.1f)
                    isTopMark = true;

                // Center hub
                float hubA = SmoothStep(rHub + 1.5f, rHub - 1.5f, dist);
                a = Mathf.Max(a, hubA);

                // 3 ergonomic spokes (left 9 o'clock, right 3 o'clock, bottom 6 o'clock)
                if (dist <= rInner + 2f && dist >= rHub - 2f)
                {
                    // Horizontal spoke (9 to 3 o'clock, slightly angled downward for sporty helm feel)
                    float ySpoke = -Mathf.Abs(dx) * 0.10f;
                    float horizDist = Mathf.Abs(dy - ySpoke);
                    float horizA = SmoothStep(spokeHalfW + 1.5f, spokeHalfW - 1.5f, horizDist);
                    a = Mathf.Max(a, horizA * 0.92f);

                    // Bottom vertical spoke (6 o'clock)
                    if (dy < 0f)
                    {
                        float vertA = SmoothStep(spokeHalfW + 1.5f, spokeHalfW - 1.5f, Mathf.Abs(dx));
                        a = Mathf.Max(a, vertA * 0.92f);
                    }
                }

                // Bright white (tinted via Image.color); 12-o'clock marker slightly brighter/solid
                byte alphaByte = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                if (isTopMark)
                    cols[y * size + x] = new Color32(255, 255, 255, alphaByte);
                else
                    cols[y * size + x] = new Color32(238, 246, 252, alphaByte);
            }
        }
        tex.SetPixels32(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateGlowDotSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] cols = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        float maxR = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / maxR;
                float core = SmoothStep(0.56f, 0.42f, d);
                float halo = Mathf.Clamp01(1f - d) * 0.45f;
                float a = Mathf.Clamp01(Mathf.Max(core, halo));
                cols[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateRoundedRectSprite(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] cols = new Color32[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = SmoothStep(r + 0.8f, r - 0.8f, d);
                cols[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(cols);
        tex.Apply();
        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }
#else
    // On WebGL builds, MediaPipe JS handles the camera & steering-wheel overlay directly
    public bool TryGetLatest(List<PoseFrame> poses, out double timestampMs)
    {
        timestampMs = 0;
        return false;
    }
#endif
}
