// WebGL Adaptive Quality Guardian (Crisp Visuals + Silky Native requestAnimationFrame Pacing):
//   - Uses Application.targetFrameRate = -1 on WebGL so Emscripten syncs cleanly with browser
//     requestAnimationFrame() instead of jittery timer throttling.
//   - Preserves 100% razor-sharp native resolution (renderScale = 1.0), FXAA, HDRI reflections,
//     2800m horizon distance, and ACES post-processing on desktop at all times.
//   - Only trims shadow distance gracefully if average FPS drops below ~32 FPS for sustained seconds,
//     and automatically recovers back up when frames become smooth again!
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class WebGLAdaptiveQuality : MonoBehaviour
{
    private const float SlowFrameMs = 31f;       // slower than ~32 FPS sustained counts as slow
    private const float FastFrameMs = 19.5f;     // faster than ~51 FPS allows stepping back up
    private const float SlowForSeconds = 4.0f;   // sustained slow window before trimming shadows
    private const float FastForSeconds = 5.0f;   // sustained smooth window before restoring quality
    private const float WarmUpSeconds = 6.0f;    // ignore initial WebGL shader compilation hitches
    private const float SettleSeconds = 2.5f;    // settle after each step
    private const int MaxLevel = 3;

    public static int Level { get; private set; }

    private UniversalRenderPipelineAsset urp;
    private float authoredShadowDistance = 28f;
    private float averageMs;
    private float slowFor;
    private float fastFor;
    private float waitFor = WarmUpSeconds;
    private Camera appliedCamera;
    private float camCheckTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        var go = new GameObject(nameof(WebGLAdaptiveQuality));
        DontDestroyOnLoad(go);
        go.AddComponent<WebGLAdaptiveQuality>();
#endif
    }

    private void Start()
    {
        // On WebGL, targetFrameRate = -1 lets Unity sync directly to browser requestAnimationFrame()
        // for silky-smooth frame pacing without Emscripten setTimeout stutter!
        Application.targetFrameRate = -1;

        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            authoredShadowDistance = Mathf.Max(urp.shadowDistance, 25f);
        }

        if (Application.isMobilePlatform)
            SetLevel(1, "mobile");
        else
            SetLevel(0, "webgl-desktop-crisp");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        camCheckTimer += dt;
        if (camCheckTimer > 0.5f || appliedCamera == null)
        {
            camCheckTimer = 0f;
            Camera cam = Camera.main;
            if (cam != null && cam != appliedCamera)
                ApplyCamera(cam);
        }

        if (dt > 0.25f)
            return;

        float ms = dt * 1000f;
        averageMs = averageMs <= 0f ? ms : averageMs + (ms - averageMs) * 0.05f;

        if (waitFor > 0f)
        {
            waitFor -= dt;
            return;
        }

        if (averageMs > SlowFrameMs && Level < MaxLevel)
        {
            fastFor = 0f;
            slowFor += dt;
            if (slowFor >= SlowForSeconds)
                SetLevel(Level + 1, $"{averageMs:F0} ms/frame");
        }
        else if (averageMs < FastFrameMs && Level > (Application.isMobilePlatform ? 1 : 0))
        {
            slowFor = 0f;
            fastFor += dt;
            if (fastFor >= FastForSeconds)
                SetLevel(Level - 1, $"recovered {averageMs:F0} ms/frame");
        }
        else
        {
            slowFor = 0f;
            fastFor = 0f;
        }
    }

    private void SetLevel(int level, string reason)
    {
        Level = Mathf.Clamp(level, 0, MaxLevel);
        slowFor = 0f;
        fastFor = 0f;
        waitFor = SettleSeconds;

        if (urp != null)
        {
            // Keep 100% razor-sharp native resolution on desktop at all levels;
            // only lightly scale on low-end mobile phones at Level 3.
            urp.renderScale = (Application.isMobilePlatform && Level >= 3) ? 0.90f : 1.0f;

            switch (Level)
            {
                case 0:
                    urp.shadowDistance = authoredShadowDistance;
                    break;
                case 1:
                    urp.shadowDistance = Mathf.Min(authoredShadowDistance, 20f);
                    break;
                case 2:
                    urp.shadowDistance = Mathf.Min(authoredShadowDistance, 14f);
                    break;
                default:
                    urp.shadowDistance = 0f;
                    break;
            }
        }

        appliedCamera = null;
        Debug.Log($"[AdaptiveQuality] level {Level} ({reason})");
    }

    private void ApplyCamera(Camera cam)
    {
        appliedCamera = cam;
        if (cam == null)
            return;

        var data = cam.GetUniversalAdditionalCameraData();
        if (data == null)
            return;

        // Preserve full Persian Gulf horizon view distance (2800m)
        if (cam.farClipPlane < 2800f)
            cam.farClipPlane = 2800f;

        // Zero-copy WebGL2 GPU win: no shader requires fullscreen color/depth texture copy
        data.requiresColorOption = CameraOverrideOption.Off;
        data.requiresDepthOption = CameraOverrideOption.Off;

        // Preserve crisp FXAA, ACES post-processing & sunlit shadows
        data.renderPostProcessing = true;
        data.renderShadows = (Level < 3);
        if (data.antialiasing == AntialiasingMode.TemporalAntiAliasing || data.antialiasing == AntialiasingMode.None)
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
    }
}
