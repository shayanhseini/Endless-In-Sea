using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Next-Gen Photorealistic Camera-Lens Sea-Spray Controller (v3 Real-Time Refraction).
/// Renders inside URP's Transparent pass via ScreenSpaceCamera Canvas + Custom/URP_CameraLensDroplet shader,
/// sampling _CameraOpaqueTexture to optically refract & softly blur the live Persian Gulf ocean, sunlight,
/// and boat directly through every water bead on the camera glass:
/// - Organic non-circular refracting water beads with RGB chromatic dispersion, dark meniscus rim,
///   lower focused caustic crescent, and razor-sharp sunlit specular pinpoints
/// - Stick-slip gravity sliding physics that leave behind glistening wet rivulet streaks on the glass
/// - Localized fine micro-spray beads & fleeting wet-bokeh mist haze on wave slams, boosts & hull scrapes
/// Strictly preserves the central sightline so mines, buoys & enemy warship are never obstructed.
/// </summary>
public class CameraWaterSplashController : MonoBehaviour
{
    public static CameraWaterSplashController Instance { get; private set; }

    [Header("URP Optical Refraction Material (Assets/GreyscaleSea/Materials/CameraLensDroplet.mat)")]
    [SerializeField] private Material dropletRefractionMaterial;

    private const int DropletPoolSize = 56;
    private const int StreakPoolSize = 28;
    private const int MistPoolSize = 5;

    private struct LensDroplet
    {
        public RectTransform rect;
        public Image image;
        public bool active;
        public bool isHeavy;
        public float age;
        public float lifetime;
        public float baseSize;
        public float slideSpeed;
        public float peakAlpha;
        public float stickDelay;
        public float slipFreq;
        public float slipPhase;
        public float maxStretch;
        public float shapeSeed;
        public float refractPower;
        public float lastStreakY;
        public Vector2 pos;
    }

    private struct WetStreak
    {
        public RectTransform rect;
        public Image image;
        public bool active;
        public float age;
        public float lifetime;
        public float width;
        public float height;
        public float peakAlpha;
        public float seed;
    }

    private struct MistPuff
    {
        public RectTransform rect;
        public Image image;
        public bool active;
        public float age;
        public float lifetime;
        public float baseSize;
        public float peakAlpha;
        public float seed;
        public Vector2 pos;
    }

    private Canvas splashCanvas;
    private Material activeMat;
    private Sprite unitQuadSprite;
    private Texture2D unitQuadTex;
    private bool usingRefractionShader;

    private readonly LensDroplet[] droplets = new LensDroplet[DropletPoolSize];
    private readonly WetStreak[] streaks = new WetStreak[StreakPoolSize];
    private readonly MistPuff[] mistPuffs = new MistPuff[MistPoolSize];
    private int nextDropIdx;
    private int nextStreakIdx;
    private int nextMistIdx;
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
        if (unitQuadTex != null) Destroy(unitQuadTex);
        if (activeMat != null && activeMat != dropletRefractionMaterial) Destroy(activeMat);
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        // Clean 4x4 white unit sprite so UV 0..1 drives our analytical SDF refraction shader cleanly
        unitQuadTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] white = new Color[16];
        for (int i = 0; i < 16; i++) white[i] = Color.white;
        unitQuadTex.SetPixels(white);
        unitQuadTex.Apply();
        unitQuadSprite = Sprite.Create(unitQuadTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);

        // Resolve real-time URP Optical Refraction shader material
        if (dropletRefractionMaterial != null)
        {
            activeMat = dropletRefractionMaterial;
            usingRefractionShader = true;
        }
        else
        {
            Shader sh = Shader.Find("Custom/URP_CameraLensDroplet");
            if (sh != null)
            {
                activeMat = new Material(sh);
                activeMat.name = "CameraLensDroplet_Runtime";
                usingRefractionShader = true;
            }
        }

        splashCanvas = GetComponent<Canvas>();
        if (splashCanvas == null) splashCanvas = gameObject.AddComponent<Canvas>();

        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (usingRefractionShader && cam != null)
        {
            // ScreenSpaceCamera renders inside URP Transparent pass where _CameraOpaqueTexture is live!
            splashCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            splashCanvas.worldCamera = cam;
            splashCanvas.planeDistance = Mathf.Max(cam.nearClipPlane + 0.18f, 0.50f);
            splashCanvas.sortingOrder = 5;
        }
        else
        {
            splashCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            splashCanvas.sortingOrder = 5;
        }

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 1. Fleeting translucent wet mist haze layer (rendered behind beads & streaks)
        for (int i = 0; i < MistPoolSize; i++)
        {
            GameObject mGo = CreateQuad($"Mist_{i}");
            Image img = mGo.GetComponent<Image>();
            mistPuffs[i] = new MistPuff { rect = mGo.GetComponent<RectTransform>(), image = img, active = false };
        }

        // 2. Wet sliding rivulet streaks layer (left behind heavy sliding beads!)
        for (int i = 0; i < StreakPoolSize; i++)
        {
            GameObject sGo = CreateQuad($"Streak_{i:00}");
            Image img = sGo.GetComponent<Image>();
            streaks[i] = new WetStreak { rect = sGo.GetComponent<RectTransform>(), image = img, active = false };
        }

        // 3. Organic optical refracting water beads layer
        for (int i = 0; i < DropletPoolSize; i++)
        {
            GameObject dGo = CreateQuad($"Drop_{i:00}");
            Image img = dGo.GetComponent<Image>();
            droplets[i] = new LensDroplet { rect = dGo.GetComponent<RectTransform>(), image = img, active = false };
        }
    }

    private GameObject CreateQuad(string objName)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        Image img = go.GetComponent<Image>();
        img.sprite = unitQuadSprite;
        if (activeMat != null) img.material = activeMat;
        img.raycastTarget = false;
        img.color = Color.clear;
        go.SetActive(false);
        return go;
    }

    private void HandleSpeedBoostSplash()
    {
        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
        TriggerWaveSplash(isUsv ? 0.58f : 0.88f, isUsv, 0f);
    }

    /// <summary>
    /// Spawns a localized photographic refracting sea-spray cluster on the camera glass.
    /// </summary>
    public static void TriggerWaveSplash(float intensity, bool isUsv, float lateralBias = 0f)
    {
        CameraWaterSplashController ctrl = EnsureInstance();
        if (ctrl == null) return;
        ctrl.SpawnSprayCluster(Mathf.Clamp01(intensity), isUsv, Mathf.Clamp(lateralBias, -1f, 1f));
    }

    private void SpawnSprayCluster(float intensity, bool isUsv, float lateralBias)
    {
        InitializeIfNeeded();

        // Keep worldCamera locked if camera was recreated
        if (usingRefractionShader && splashCanvas != null && splashCanvas.worldCamera == null)
        {
            Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                splashCanvas.worldCamera = cam;
                splashCanvas.planeDistance = Mathf.Max(cam.nearClipPlane + 0.18f, 0.50f);
            }
        }

        int clusterCount = (!isUsv && intensity > 0.62f) ? 2 : 1;

        for (int c = 0; c < clusterCount; c++)
        {
            Vector2 center = PickEdgeSplashCenter(lateralBias, forceOpposite: c == 1);

            // 1. Fleeting wet bokeh mist haze where sea spray slaps the lens
            SpawnMistBloom(center, intensity, isUsv);

            // 2. 2-3 heavy refracting water beads that cling, then slide downward leaving wet glass streaks
            int heavyCount = isUsv ? (intensity > 0.65f ? 2 : 1) : (intensity > 0.50f ? 3 : 2);
            for (int b = 0; b < heavyCount; b++)
            {
                Vector2 offset = new Vector2(Random.Range(-105f, 105f), Random.Range(-65f, 80f));
                float sz = isUsv
                    ? Random.Range(20f, 32f) * (0.85f + 0.28f * intensity)
                    : Random.Range(24f, 40f) * (0.85f + 0.30f * intensity);
                SpawnSingleDrop(center + offset, sz, isHeavy: true, isUsv: isUsv, intensity: intensity);
            }

            // 3. 7-15 crisp micro-mist spray beads scattered organically around the impact arc
            int microCount = Mathf.RoundToInt(Mathf.Lerp(isUsv ? 5 : 7, isUsv ? 10 : 16, intensity));
            for (int m = 0; m < microCount; m++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Mathf.Pow(Random.value, 0.68f) * Random.Range(42f, 210f);
                Vector2 pos = center + new Vector2(Mathf.Cos(ang) * dist * 1.25f, Mathf.Sin(ang) * dist * 0.90f);
                if (IsInsideClearSightline(pos)) continue;

                float sz = Random.Range(7f, 17f);
                SpawnSingleDrop(pos, sz, isHeavy: false, isUsv: isUsv, intensity: intensity);
            }
        }
    }

    private void SpawnMistBloom(Vector2 pos, float intensity, bool isUsv)
    {
        ref MistPuff p = ref mistPuffs[nextMistIdx];
        nextMistIdx = (nextMistIdx + 1) % MistPoolSize;

        p.active = true;
        p.age = 0f;
        p.lifetime = Random.Range(0.42f, 0.62f);
        p.baseSize = Random.Range(190f, 290f) * (isUsv ? 0.80f : 1.05f);
        p.peakAlpha = (isUsv ? 0.28f : 0.42f) * (0.65f + 0.35f * intensity);
        p.seed = Random.value;
        p.pos = pos;

        p.rect.anchoredPosition = pos;
        p.rect.sizeDelta = new Vector2(p.baseSize * 0.8f, p.baseSize * 0.62f);
        p.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        p.image.color = EncodeShaderColor(p.seed, 0.65f, mode: 0.90f, alpha: 0f);
        p.rect.gameObject.SetActive(true);
    }

    private void SpawnSingleDrop(Vector2 pos, float size, bool isHeavy, bool isUsv, float intensity)
    {
        if (IsInsideClearSightline(pos)) return;
        pos.x = Mathf.Clamp(pos.x, -920f, 920f);
        pos.y = Mathf.Clamp(pos.y, -500f, 465f);

        ref LensDroplet d = ref droplets[nextDropIdx];
        nextDropIdx = (nextDropIdx + 1) % DropletPoolSize;

        d.active = true;
        d.isHeavy = isHeavy;
        d.age = 0f;
        d.baseSize = size;
        d.pos = pos;
        d.lastStreakY = pos.y;
        d.shapeSeed = Random.value;

        if (!isHeavy)
        {
            d.lifetime = Random.Range(0.95f, 1.75f);
            d.slideSpeed = Random.Range(2f, 8f);
            d.stickDelay = Random.Range(0.45f, 0.95f);
            d.peakAlpha = isUsv ? Random.Range(0.68f, 0.86f) : Random.Range(0.75f, 0.94f);
            d.refractPower = Random.Range(0.45f, 0.72f);
            d.maxStretch = Random.Range(1.04f, 1.12f);
        }
        else
        {
            d.lifetime = Random.Range(1.90f, 2.95f);
            d.slideSpeed = Random.Range(32f, 68f) * (size / 30f);
            d.stickDelay = Random.Range(0.16f, 0.42f);
            d.peakAlpha = Mathf.Clamp01((isUsv ? Random.Range(0.84f, 0.96f) : Random.Range(0.88f, 1.0f)) * (0.88f + 0.12f * intensity));
            d.refractPower = Random.Range(0.78f, 1.0f);
            d.maxStretch = Random.Range(1.24f, 1.52f);
        }

        d.slipFreq = Random.Range(2.6f, 5.4f);
        d.slipPhase = Random.Range(0f, Mathf.PI * 2f);

        d.rect.anchoredPosition = pos;
        d.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-10f, 10f));
        d.rect.sizeDelta = new Vector2(size * 0.55f, size * 0.55f);
        d.image.color = EncodeShaderColor(d.shapeSeed, d.refractPower, mode: 0.10f, alpha: 0f);
        d.rect.gameObject.SetActive(true);
    }

    private void SpawnWetStreak(Vector2 pos, float dropWidth, float trailHeight, float alphaScale)
    {
        ref WetStreak s = ref streaks[nextStreakIdx];
        nextStreakIdx = (nextStreakIdx + 1) % StreakPoolSize;

        s.active = true;
        s.age = 0f;
        s.lifetime = Random.Range(0.55f, 0.88f);
        s.width = Mathf.Clamp(dropWidth * 0.56f, 7f, 18f);
        s.height = Mathf.Clamp(trailHeight, 22f, 68f);
        s.peakAlpha = Mathf.Clamp01(0.46f * alphaScale);
        s.seed = Random.value;

        s.rect.anchoredPosition = pos;
        s.rect.localRotation = Quaternion.identity;
        s.rect.sizeDelta = new Vector2(s.width, s.height);
        s.image.color = EncodeShaderColor(s.seed, 0.55f, mode: 0.55f, alpha: s.peakAlpha);
        s.rect.gameObject.SetActive(true);
    }

    private static Color EncodeShaderColor(float seed, float refractPower, float mode, float alpha)
    {
        return new Color(Mathf.Clamp01(seed), Mathf.Clamp01(refractPower), Mathf.Clamp01(mode), Mathf.Clamp01(alpha));
    }

    private static bool IsInsideClearSightline(Vector2 pos)
    {
        return Mathf.Abs(pos.x) < 390f && pos.y > -165f && pos.y < 265f;
    }

    private static Vector2 PickEdgeSplashCenter(float lateralBias, bool forceOpposite)
    {
        float side;
        if (Mathf.Abs(lateralBias) > 0.15f)
            side = forceOpposite ? Mathf.Sign(lateralBias) : -Mathf.Sign(lateralBias);
        else
            side = (Random.value > 0.5f ? 1f : -1f) * (forceOpposite ? -1f : 1f);

        float x = side * Random.Range(460f, 830f);
        float y = Random.Range(-390f, 210f);
        return new Vector2(x, y);
    }

    public void ClearAllDroplets()
    {
        for (int i = 0; i < DropletPoolSize; i++)
        {
            if (droplets[i].active)
            {
                droplets[i].active = false;
                if (droplets[i].rect != null) droplets[i].rect.gameObject.SetActive(false);
            }
        }
        for (int i = 0; i < StreakPoolSize; i++)
        {
            if (streaks[i].active)
            {
                streaks[i].active = false;
                if (streaks[i].rect != null) streaks[i].rect.gameObject.SetActive(false);
            }
        }
        for (int i = 0; i < MistPoolSize; i++)
        {
            if (mistPuffs[i].active)
            {
                mistPuffs[i].active = false;
                if (mistPuffs[i].rect != null) mistPuffs[i].rect.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // 1. Update fleeting translucent wet mist blooms
        for (int i = 0; i < MistPoolSize; i++)
        {
            if (!mistPuffs[i].active) continue;
            ref MistPuff p = ref mistPuffs[i];
            p.age += dt;
            if (p.age >= p.lifetime)
            {
                p.active = false;
                p.rect.gameObject.SetActive(false);
                continue;
            }
            float norm = p.age / p.lifetime;
            float env = Mathf.Clamp01(p.age / 0.05f) * Mathf.Pow(1f - norm, 1.85f);
            float expand = Mathf.Lerp(0.76f, 1.38f, norm);
            p.pos.y -= 20f * dt;
            p.rect.anchoredPosition = p.pos;
            p.rect.sizeDelta = new Vector2(p.baseSize * expand, p.baseSize * expand * 0.82f);
            p.image.color = EncodeShaderColor(p.seed, 0.65f, mode: 0.90f, alpha: p.peakAlpha * env);
        }

        // 2. Update glistening wet rivulet streaks left behind sliding heavy beads
        for (int i = 0; i < StreakPoolSize; i++)
        {
            if (!streaks[i].active) continue;
            ref WetStreak s = ref streaks[i];
            s.age += dt;
            if (s.age >= s.lifetime)
            {
                s.active = false;
                s.rect.gameObject.SetActive(false);
                continue;
            }
            float norm = s.age / s.lifetime;
            float fade = (1f - norm) * (1f - norm);
            s.rect.sizeDelta = new Vector2(s.width * Mathf.Lerp(0.55f, 1f, fade), s.height);
            s.image.color = EncodeShaderColor(s.seed, 0.55f * fade, mode: 0.55f, alpha: s.peakAlpha * fade);
        }

        // 3. Update real-refraction organic water beads with stick-slip physics & streak spawning
        for (int i = 0; i < DropletPoolSize; i++)
        {
            if (!droplets[i].active) continue;
            ref LensDroplet d = ref droplets[i];
            d.age += dt;
            if (d.age >= d.lifetime)
            {
                d.active = false;
                d.rect.gameObject.SetActive(false);
                continue;
            }

            float norm = d.age / d.lifetime;
            float splatT = Mathf.Clamp01(d.age / 0.06f);
            float scaleIn = Mathf.Lerp(0.44f, 1f, 1f - (1f - splatT) * (1f - splatT));

            float slideFactor = 0f;
            if (d.age > d.stickDelay)
            {
                float moveAge = d.age - d.stickDelay;
                float slipWave = 0.50f + 0.50f * Mathf.Sin(moveAge * d.slipFreq + d.slipPhase);
                slideFactor = Mathf.Clamp01(moveAge / 0.30f) * slipWave;
                d.pos.y -= d.slideSpeed * slideFactor * dt;
                d.pos.x += Mathf.Sin(moveAge * 3.4f + d.slipPhase) * 2.8f * dt;
                d.rect.anchoredPosition = d.pos;

                // Spawn a subtle wet glass rivulet streak behind heavy sliding droplets!
                if (d.isHeavy && norm < 0.72f && (d.lastStreakY - d.pos.y) >= 18f)
                {
                    float trailStep = d.lastStreakY - d.pos.y;
                    SpawnWetStreak(new Vector2(d.pos.x, d.pos.y + trailStep * 0.75f), d.baseSize, trailStep * 1.9f, 1f - norm);
                    d.lastStreakY = d.pos.y;
                }
            }

            float fadeOut = norm > 0.58f ? 1f - SmoothStep(0f, 1f, (norm - 0.58f) / 0.42f) : 1f;
            float fadeIn = Mathf.Clamp01(d.age / 0.04f);
            float alpha = d.peakAlpha * fadeIn * fadeOut;

            float shrinkEnd = Mathf.Lerp(0.68f, 1f, fadeOut);
            float w = d.baseSize * scaleIn * shrinkEnd;
            float stretch = Mathf.Lerp(1f, d.maxStretch, slideFactor);
            d.rect.sizeDelta = new Vector2(w, w * stretch);
            d.image.color = EncodeShaderColor(d.shapeSeed, d.refractPower * fadeOut, mode: 0.10f, alpha: alpha);
        }
    }

    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
}
