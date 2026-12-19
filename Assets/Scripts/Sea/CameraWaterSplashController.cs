using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen-space camera lens water droplets triggered physically whenever the Speedboat or USV
/// slams down into wave troughs, carves hard through chop, or surges on Speed Boost.
/// Renders translucent glassy refraction droplets around the outer lens perimeter (keeping center
/// sightline 100% clear) that slowly streak downward under gravity and evaporate cleanly.
/// Zero per-frame GC allocations; auto-initializes on first splash.
/// </summary>
public class CameraWaterSplashController : MonoBehaviour
{
    public static CameraWaterSplashController Instance { get; private set; }

    private const int PoolSize = 26;

    private struct LensDroplet
    {
        public RectTransform rect;
        public Image image;
        public bool active;
        public float age;
        public float lifetime;
        public float baseSize;
        public float slideSpeed;
        public float peakAlpha;
        public float aspectStretch;
        public Vector2 pos;
    }

    private Canvas splashCanvas;
    private Sprite[] dropletSprites;
    private readonly LensDroplet[] pool = new LensDroplet[PoolSize];
    private int nextPoolIndex;
    private bool initialized;

    public static CameraWaterSplashController EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        CameraWaterSplashController existing = FindFirstObjectByType<CameraWaterSplashController>();
        if (existing != null)
        {
            Instance = existing;
            existing.InitializeIfNeeded();
            return existing;
        }

        GameObject go = new GameObject("CameraWaterSplashOverlay");
        CameraWaterSplashController ctrl = go.AddComponent<CameraWaterSplashController>();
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
        GameEvents.SpeedBoostActivated += HandleSpeedBoostSplash;
        GameEvents.GameOver += ClearAllDroplets;
        GameEvents.Victory += ClearAllDroplets;
    }

    private void OnDisable()
    {
        GameEvents.SpeedBoostActivated -= HandleSpeedBoostSplash;
        GameEvents.GameOver -= ClearAllDroplets;
        GameEvents.Victory -= ClearAllDroplets;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (dropletSprites != null)
        {
            for (int i = 0; i < dropletSprites.Length; i++)
            {
                if (dropletSprites[i] != null && dropletSprites[i].texture != null)
                    Destroy(dropletSprites[i].texture);
            }
        }
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        splashCanvas = gameObject.AddComponent<Canvas>();
        splashCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        splashCanvas.sortingOrder = 5; // Above world, cleanly below HUD panels & webcam PIP (40) & TopVision curtain (999)

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dropletSprites = new Sprite[]
        {
            CreateGlassDropletSprite(96, elongated: false),
            CreateGlassDropletSprite(96, elongated: true)
        };

        for (int i = 0; i < PoolSize; i++)
        {
            GameObject dGo = new GameObject($"Drop_{i:00}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dGo.transform.SetParent(transform, false);
            RectTransform rt = dGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Image img = dGo.GetComponent<Image>();
            img.sprite = dropletSprites[i % dropletSprites.Length];
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            dGo.SetActive(false);

            pool[i] = new LensDroplet
            {
                rect = rt,
                image = img,
                active = false
            };
        }
    }

    private void HandleSpeedBoostSplash()
    {
        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
        TriggerWaveSplash(isUsv ? 0.55f : 0.85f, isUsv, 0f);
    }

    /// <summary>
    /// Spawns a burst of realistic water droplets on the camera lens.
    /// Speedboat slams spawn fuller, livelier bursts; USV wave-piercing spawns finer subtle spray.
    /// </summary>
    public static void TriggerWaveSplash(float intensity, bool isUsv, float lateralBias = 0f)
    {
        CameraWaterSplashController ctrl = EnsureInstance();
        if (ctrl == null) return;
        ctrl.SpawnBurst(Mathf.Clamp01(intensity), isUsv, Mathf.Clamp(lateralBias, -1f, 1f));
    }

    private void SpawnBurst(float intensity, bool isUsv, float lateralBias)
    {
        InitializeIfNeeded();

        int minDrops = isUsv ? 2 : 3;
        int maxDrops = isUsv ? 4 : 7;
        int count = Mathf.RoundToInt(Mathf.Lerp(minDrops, maxDrops, intensity));

        for (int i = 0; i < count; i++)
        {
            ref LensDroplet d = ref pool[nextPoolIndex];
            nextPoolIndex = (nextPoolIndex + 1) % PoolSize;

            // Keep center 36% sightline clear so mines, buoys & carrier are ALWAYS 100% readable!
            Vector2 pos = PickPerimeterLensPosition(lateralBias);
            float sizeBase = isUsv
                ? Random.Range(24f, 54f) * (0.80f + 0.30f * intensity)
                : Random.Range(32f, 76f) * (0.85f + 0.38f * intensity);

            d.active = true;
            d.age = 0f;
            d.lifetime = Random.Range(1.45f, 2.55f);
            d.baseSize = sizeBase;
            d.slideSpeed = Random.Range(14f, 38f) * (sizeBase / 52f);
            d.peakAlpha = isUsv ? Random.Range(0.42f, 0.62f) : Random.Range(0.50f, 0.74f);
            d.aspectStretch = Random.Range(1.06f, 1.24f);
            d.pos = pos;

            d.image.sprite = dropletSprites[Random.value > 0.45f ? 0 : 1];
            d.rect.anchoredPosition = pos;
            d.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-10f, 10f));
            d.rect.sizeDelta = new Vector2(sizeBase * 0.45f, sizeBase * 0.45f);
            d.image.color = new Color(0.92f, 0.98f, 1f, 0f);
            d.rect.gameObject.SetActive(true);
        }
    }

    private static Vector2 PickPerimeterLensPosition(float lateralBias)
    {
        // Bias toward bottom & sides (where real boat bow spray hits a chase camera!)
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float x = Random.Range(-880f, 880f);
            if (Mathf.Abs(lateralBias) > 0.15f && Random.value < 0.65f)
            {
                // Spray hits slightly heavier on the outside/leeward lens edge during a sharp carve
                float side = -Mathf.Sign(lateralBias);
                x = side * Random.Range(260f, 880f);
            }
            float y = Random.Range(-450f, 340f);

            // Reject dead-center corridor (|x| < 340 and y in [-140, +220])
            if (Mathf.Abs(x) < 340f && y > -140f && y < 220f)
                continue;

            return new Vector2(x, y);
        }
        return new Vector2(Random.value > 0.5f ? Random.Range(420f, 840f) : Random.Range(-840f, -420f), Random.Range(-390f, 120f));
    }

    public void ClearAllDroplets()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            if (pool[i].active)
            {
                pool[i].active = false;
                if (pool[i].rect != null)
                    pool[i].rect.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        for (int i = 0; i < PoolSize; i++)
        {
            if (!pool[i].active) continue;

            ref LensDroplet d = ref pool[i];
            d.age += dt;
            if (d.age >= d.lifetime)
            {
                d.active = false;
                d.rect.gameObject.SetActive(false);
                continue;
            }

            float norm = d.age / d.lifetime;

            // Phase 1 (0..0.09s): snappy impact splat onto lens
            float splatT = Mathf.Clamp01(d.age / 0.09f);
            float scaleIn = Mathf.Lerp(0.38f, 1f, 1f - (1f - splatT) * (1f - splatT));

            // Phase 2: gentle gravity streak downward across glass
            float gravityFactor = Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(d.age / 0.65f));
            d.pos.y -= d.slideSpeed * gravityFactor * dt;
            d.rect.anchoredPosition = d.pos;

            // Phase 3 (final 35% of life): smooth evaporation / wipe-away fade
            float fadeOut = norm > 0.62f ? 1f - Mathf.SmoothStep(0f, 1f, (norm - 0.62f) / 0.38f) : 1f;
            float fadeIn = Mathf.Clamp01(d.age / 0.06f);
            float alpha = d.peakAlpha * fadeIn * fadeOut;

            float shrinkEnd = Mathf.Lerp(0.76f, 1f, fadeOut);
            float w = d.baseSize * scaleIn * shrinkEnd;
            float stretch = Mathf.Lerp(1f, d.aspectStretch, gravityFactor);
            d.rect.sizeDelta = new Vector2(w, w * stretch);
            d.image.color = new Color(0.92f, 0.98f, 1f, alpha);
        }
    }

    /// <summary>
    /// Generates a crisp glassy refraction water-droplet texture:
    /// bright sun specular arc top-left, subtle cool refraction rim bottom-right, translucent shimmering body.
    /// </summary>
    private static Sprite CreateGlassDropletSprite(int size, bool elongated)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float invR = 1f / (size * 0.44f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) * invR;
                float ny = (y - half) * invR;

                // Subtle organic teardrop taper at top when elongated
                if (elongated)
                {
                    float taper = ny > 0f ? (1f + ny * 0.24f) : (1f - Mathf.Abs(ny) * 0.06f);
                    nx *= taper * 1.12f;
                }

                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 1.04f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                // Smooth outer droplet silhouette
                float mask = 1f - SmoothStep(0.90f, 1.02f, r);

                // Fresnel-style glassy rim (clearer inside, brighter refracted edge)
                float rim = SmoothStep(0.55f, 0.95f, r);

                // Crisp sunlit specular crescent at top-left (nx < 0, ny > 0)
                float specDx = nx + 0.34f;
                float specDy = ny - 0.36f;
                float specDist = Mathf.Sqrt(specDx * specDx + specDy * specDy);
                float specDot = Mathf.Exp(-specDist * specDist * 16f);

                // Secondary caustic bounce at bottom-right (light refracting through water drop!)
                float caustDx = nx - 0.24f;
                float caustDy = ny + 0.42f;
                float caustDist = Mathf.Sqrt(caustDx * caustDx + caustDy * caustDy);
                float caustic = Mathf.Exp(-caustDist * caustDist * 7.5f) * 0.65f;

                // Subtle shadow edge along lower-right underside for genuine 3D thickness on glass
                float lowerShadow = Mathf.Clamp01((-ny + nx * 0.4f) * 0.5f) * rim;

                float lum = Mathf.Clamp01(0.68f + specDot * 0.65f + caustic * 0.38f - lowerShadow * 0.38f);
                float alpha = mask * Mathf.Clamp01(0.14f + rim * 0.42f + specDot * 0.78f + caustic * 0.35f);

                // Crisp azure-white glass tint
                px[y * size + x] = new Color(
                    Mathf.Clamp01(lum * 0.94f + specDot * 0.25f),
                    Mathf.Clamp01(lum * 0.99f + specDot * 0.20f),
                    Mathf.Clamp01(lum * 1.04f + caustic * 0.12f),
                    alpha
                );
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
}
