// WebGL 60 FPS Adaptive Quality Guardian:
// Starts smooth & crisp (renderScale 0.92, shadows 22m, FXAA) and gracefully steps down
// only when average frame time drops below ~46 FPS so even integrated GPUs & phones stay silky smooth!
//   Level 0: renderScale 0.92, shadowDistance 22m, FXAA
//   Level 1: renderScale 0.85, shadowDistance 14m, FXAA  (phones start here)
//   Level 2: renderScale 0.80, real-time shadows OFF, FXAA
//   Level 3: renderScale 0.72, shadows OFF, AA OFF (post-processing ACES preserved)
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class WebGLAdaptiveQuality : MonoBehaviour
{
    private const float SlowFrameMs = 21.5f;   // slower than ~46 FPS triggers smooth step-down
    private const float SlowForSeconds = 1.8f; // responsive 1.8s detection window
    private const float WarmUpSeconds = 2.2f;  // brief load-hitch ignore
    private const float SettleSeconds = 1.6f;  // settle after each step
    private const int MaxLevel = 3;

    public static int Level { get; private set; }

    private UniversalRenderPipelineAsset urp;
    private float authoredShadowDistance = 22f;
    private float averageMs;
    private float slowFor;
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
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            authoredShadowDistance = Mathf.Min(urp.shadowDistance, 22f);
            urp.msaaSampleCount = 1;
        }

        if (Application.isMobilePlatform)
            SetLevel(1, "mobile");
        else
            SetLevel(0, "webgl-desktop");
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
        averageMs = averageMs <= 0f ? ms : averageMs + (ms - averageMs) * 0.08f;

        if (waitFor > 0f)
        {
            waitFor -= dt;
            return;
        }
        if (Level >= MaxLevel)
            return;

        if (averageMs > SlowFrameMs)
        {
            slowFor += dt;
            if (slowFor >= SlowForSeconds)
                SetLevel(Level + 1, $"{averageMs:F0} ms/frame");
        }
        else
        {
            slowFor = 0f;
        }
    }

    private void SetLevel(int level, string reason)
    {
        Level = Mathf.Clamp(level, 0, MaxLevel);
        slowFor = 0f;
        waitFor = SettleSeconds;

        if (urp != null)
        {
            switch (Level)
            {
                case 0:
                    urp.renderScale = 0.92f;
                    urp.shadowDistance = Mathf.Min(authoredShadowDistance, 22f);
                    break;
                case 1:
                    urp.renderScale = 0.85f;
                    urp.shadowDistance = Mathf.Min(authoredShadowDistance, 14f);
                    break;
                case 2:
                    urp.renderScale = 0.80f;
                    urp.shadowDistance = 0f;
                    break;
                default:
                    urp.renderScale = 0.72f;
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

        data.requiresColorOption = CameraOverrideOption.Off;
        data.requiresDepthOption = CameraOverrideOption.Off;
        data.renderPostProcessing = true;
        data.renderShadows = (Level < 2);
        data.antialiasing = (Level < 3) ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
    }
}
