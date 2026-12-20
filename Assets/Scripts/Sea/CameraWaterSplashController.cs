using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Photographic Screen-Space Camera Lens Sea-Spray Controller (v2 Overhaul).
/// Instead of artificial large uniform circles, spawns authentic localized spray clusters:
/// - Ultra-transparent organic irregular glass refraction droplets (4 non-circular meniscus silhouettes
///   with nearly clear centers, dark-edge refraction shadow, subtle bottom caustic & pinpoint sky glint)
/// - Fine micro-mist spray specks (5..13px) clustered naturally around each splash impact
/// - A fleeting translucent sea-mist haze bloom that rapidly blows away off the glass in ~0.4s
/// - Realistic surface-tension stick-slip sliding physics (tiny beads cling; heavier drops slip-streak downward)
/// Keeps the central 42% sightline strictly clear so mines, buoys & target ship are never obscured.
/// </summary>
public class CameraWaterSplashController : MonoBehaviour
{
    public static CameraWaterSplashController Instance { get; private set; }

    private const int DropletPoolSize = 48;
    private const int MistPoolSize = 4;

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
        public float stickDelay;
        public float slipFreq;
        public float slipPhase;
        public float maxStretch;
        public Vector2 pos;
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
        public Vector2 pos;
    }

    private Canvas splashCanvas;
    private Sprite[] organicDropSprites;
    private Sprite mistBloomSprite;
    private readonly LensDroplet[] droplets = new LensDroplet[DropletPoolSize];
    private readonly MistPuff[] mistPuffs = new MistPuff[MistPoolSize];
    private int nextDropIdx;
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
        if (organicDropSprites != null)
        {
            for (int i = 0; i < organicDropSprites.Length; i++)
            {
                if (organicDropSprites[i] != null && organicDropSprites[i].texture != null)
                    Destroy(organicDropSprites[i].texture);
            }
        }
        if (mistBloomSprite != null && mistBloomSprite.texture != null)
            Destroy(mistBloomSprite.texture);
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;
        initialized = true;

        splashCanvas = gameObject.AddComponent<Canvas>();
        splashCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        splashCanvas.sortingOrder = 5;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 4 distinct organic non-circular glass-refraction droplet silhouettes
        organicDropSprites = new Sprite[]
        {
            CreateOrganicGlassDroplet(64, seed: 1.1f, elongation: 1.00f),
            CreateOrganicGlassDroplet(64, seed: 2.7f, elongation: 1.12f),
            CreateOrganicGlassDroplet(64, seed: 4.3f, elongation: 1.05f),
            CreateOrganicGlassDroplet(64, seed: 6.1f, elongation: 1.22f)
        };
        mistBloomSprite = CreateFleetingMistBloom(96);

        // Mist bloom pool (rendered behind droplets)
        for (int i = 0; i < MistPoolSize; i++)
        {
            GameObject mGo = new GameObject($"Mist_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            mGo.transform.SetParent(transform, false);
            RectTransform rt = mGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            Image img = mGo.GetComponent<Image>();
            img.sprite = mistBloomSprite;
            img.raycastTarget = false;
            img.color = Color.clear;
            mGo.SetActive(false);
            mistPuffs[i] = new MistPuff { rect = rt, image = img, active = false };
        }

        // Droplet pool (micro-mist specks + medium organic beads)
        for (int i = 0; i < DropletPoolSize; i++)
        {
            GameObject dGo = new GameObject($"Drop_{i:00}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dGo.transform.SetParent(transform, false);
            RectTransform rt = dGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            Image img = dGo.GetComponent<Image>();
            img.sprite = organicDropSprites[i % organicDropSprites.Length];
            img.raycastTarget = false;
            img.color = Color.clear;
            dGo.SetActive(false);
            droplets[i] = new LensDroplet { rect = rt, image = img, active = false };
        }
    }

    private void HandleSpeedBoostSplash()
    {
        bool isUsv = VesselSelectionManager.SelectedVessel == VesselType.USV;
        TriggerWaveSplash(isUsv ? 0.52f : 0.80f, isUsv, 0f);
    }

    /// <summary>
    /// Spawns a localized photographic sea-spray splash cluster on the outer lens glass.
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

        // Pick 1 localized impact cluster (or 2 on heavy Speedboat slams) around bottom-left / bottom-right glass
        int clusterCount = (!isUsv && intensity > 0.68f) ? 2 : 1;

        for (int c = 0; c < clusterCount; c++)
        {
            Vector2 center = PickEdgeSplashCenter(lateralBias, forceOpposite: c == 1);

            // 1. Fleeting translucent mist haze where spray hits glass (clears rapidly in wind!)
            SpawnMistBloom(center, intensity, isUsv);

            // 2. 1-2 medium refracting organic water beads (subtle, never giant opaque circles!)
            int mainBeads = isUsv ? 1 : (intensity > 0.55f ? 2 : 1);
            for (int b = 0; b < mainBeads; b++)
            {
                Vector2 offset = new Vector2(Random.Range(-75f, 75f), Random.Range(-55f, 55f));
                float sz = isUsv
                    ? Random.Range(14f, 23f) * (0.85f + 0.25f * intensity)
                    : Random.Range(18f, 31f) * (0.85f + 0.30f * intensity);
                SpawnSingleDrop(center + offset, sz, isMicro: false, isUsv: isUsv, intensity: intensity);
            }

            // 3. 6-12 fine micro-mist spray droplets scattered naturally around the splash zone!
            int microCount = Mathf.RoundToInt(Mathf.Lerp(isUsv ? 4 : 6, isUsv ? 8 : 13, intensity));
            for (int m = 0; m < microCount; m++)
            {
                // Gaussian-like scatter around splash center
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Mathf.Pow(Random.value, 0.7f) * Random.Range(38f, 185f);
                Vector2 pos = center + new Vector2(Mathf.Cos(ang) * dist * 1.25f, Mathf.Sin(ang) * dist * 0.85f);
                if (IsInsideClearSightline(pos)) continue;

                float sz = Random.Range(5f, 13.5f);
                SpawnSingleDrop(pos, sz, isMicro: true, isUsv: isUsv, intensity: intensity);
            }
        }
    }

    private void SpawnMistBloom(Vector2 pos, float intensity, bool isUsv)
    {
        ref MistPuff p = ref mistPuffs[nextMistIdx];
        nextMistIdx = (nextMistIdx + 1) % MistPoolSize;

        p.active = true;
        p.age = 0f;
        p.lifetime = Random.Range(0.36f, 0.54f);
        p.baseSize = Random.Range(150f, 240f) * (isUsv ? 0.78f : 1.0f);
        p.peakAlpha = (isUsv ? 0.055f : 0.085f) * (0.65f + 0.35f * intensity);
        p.pos = pos;

        p.rect.anchoredPosition = pos;
        p.rect.sizeDelta = new Vector2(p.baseSize * 0.7f, p.baseSize * 0.55f);
        p.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        p.image.color = new Color(0.88f, 0.96f, 1f, 0f);
        p.rect.gameObject.SetActive(true);
    }

    private void SpawnSingleDrop(Vector2 pos, float size, bool isMicro, bool isUsv, float intensity)
    {
        if (IsInsideClearSightline(pos)) return;
        pos.x = Mathf.Clamp(pos.x, -920f, 920f);
        pos.y = Mathf.Clamp(pos.y, -510f, 470f);

        ref LensDroplet d = ref droplets[nextDropIdx];
        nextDropIdx = (nextDropIdx + 1) % DropletPoolSize;

        d.active = true;
        d.age = 0f;
        d.baseSize = size;
        d.pos = pos;

        if (isMicro)
        {
            // Micro sea-spray clings via surface tension & evaporates briskly
            d.lifetime = Random.Range(0.85f, 1.55f);
            d.slideSpeed = Random.Range(1.5f, 6.5f);
            d.stickDelay = Random.Range(0.4f, 0.9f);
            d.peakAlpha = isUsv ? Random.Range(0.32f, 0.50f) : Random.Range(0.38f, 0.58f);
            d.maxStretch = Random.Range(1.02f, 1.09f);
        }
        else
        {
            // Larger glass beads pause briefly then slip-slide down with gravity
            d.lifetime = Random.Range(1.55f, 2.45f);
            d.slideSpeed = Random.Range(18f, 42f) * (size / 24f);
            d.stickDelay = Random.Range(0.18f, 0.45f);
            d.peakAlpha = (isUsv ? Random.Range(0.48f, 0.64f) : Random.Range(0.54f, 0.72f)) * (0.85f + 0.15f * intensity);
            d.maxStretch = Random.Range(1.16f, 1.38f);
        }

        d.slipFreq = Random.Range(2.4f, 5.2f);
        d.slipPhase = Random.Range(0f, Mathf.PI * 2f);

        d.image.sprite = organicDropSprites[Random.Range(0, organicDropSprites.Length)];
        d.rect.anchoredPosition = pos;
        d.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f));
        d.rect.sizeDelta = new Vector2(size * 0.5f, size * 0.5f);
        d.image.color = new Color(0.95f, 0.99f, 1f, 0f);
        d.rect.gameObject.SetActive(true);
    }

    private static bool IsInsideClearSightline(Vector2 pos)
    {
        // Keep central 42% corridor strictly crystal-clear for mines, buoys & carrier
        return Mathf.Abs(pos.x) < 400f && pos.y > -170f && pos.y < 270f;
    }

    private static Vector2 PickEdgeSplashCenter(float lateralBias, bool forceOpposite)
    {
        float side;
        if (Mathf.Abs(lateralBias) > 0.15f)
            side = forceOpposite ? Mathf.Sign(lateralBias) : -Mathf.Sign(lateralBias);
        else
            side = (Random.value > 0.5f ? 1f : -1f) * (forceOpposite ? -1f : 1f);

        // Natural lower-outer lens splash zone (where bow spray hits chase lens!)
        float x = side * Random.Range(470f, 840f);
        float y = Random.Range(-410f, 180f);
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

        // 1. Update fleeting spray mist blooms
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
            float env = Mathf.Clamp01(p.age / 0.05f) * Mathf.Pow(1f - norm, 1.8f);
            float expand = Mathf.Lerp(0.75f, 1.35f, norm);
            p.pos.y -= 18f * dt;
            p.rect.anchoredPosition = p.pos;
            p.rect.sizeDelta = new Vector2(p.baseSize * expand, p.baseSize * expand * 0.8f);
            p.image.color = new Color(0.90f, 0.97f, 1f, p.peakAlpha * env);
        }

        // 2. Update organic glass droplets with stick-slip surface tension physics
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
            float splatT = Mathf.Clamp01(d.age / 0.065f);
            float scaleIn = Mathf.Lerp(0.42f, 1f, 1f - (1f - splatT) * (1f - splatT));

            // Stick-slip downward gravity slide (natural intermittent glass-bead sliding!)
            float slideFactor = 0f;
            if (d.age > d.stickDelay)
            {
                float moveAge = d.age - d.stickDelay;
                float slipWave = 0.55f + 0.45f * Mathf.Sin(moveAge * d.slipFreq + d.slipPhase);
                slideFactor = Mathf.Clamp01(moveAge / 0.35f) * slipWave;
                d.pos.y -= d.slideSpeed * slideFactor * dt;
                d.pos.x += Mathf.Sin(moveAge * 3.1f + d.slipPhase) * 2.2f * dt;
                d.rect.anchoredPosition = d.pos;
            }

            // Smooth natural evaporation during final 42% of life
            float fadeOut = norm > 0.58f ? 1f - SmoothStep(0f, 1f, (norm - 0.58f) / 0.42f) : 1f;
            float fadeIn = Mathf.Clamp01(d.age / 0.045f);
            float alpha = d.peakAlpha * fadeIn * fadeOut;

            float shrinkEnd = Mathf.Lerp(0.68f, 1f, fadeOut);
            float w = d.baseSize * scaleIn * shrinkEnd;
            float stretch = Mathf.Lerp(1f, d.maxStretch, slideFactor);
            d.rect.sizeDelta = new Vector2(w, w * stretch);
            d.image.color = new Color(0.95f, 0.99f, 1f, alpha);
        }
    }

    /// <summary>
    /// Generates an authentic optical water-droplet mask on camera glass:
    /// - Asymmetric organic silhouette (surface tension harmonics, never perfect circle)
    /// - Nearly crystal-clear glass center (alpha ~0.04) so ocean remains visible right through it
    /// - Crisp dark meniscus rim on bottom-right + refracted sky caustic arc + tiny pinpoint sun glint top-left
    /// </summary>
    private static Sprite CreateOrganicGlassDroplet(int size, float seed, float elongation)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float invR = 1f / (size * 0.41f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) * invR;
                float ny = (y - half) * invR / elongation;

                // Subtle organic teardrop + surface-tension wobble (no robotic circles!)
                float ang = Mathf.Atan2(ny, nx);
                float wobble = 1.0f
                    + 0.085f * Mathf.Sin(2f * ang + seed)
                    + 0.055f * Mathf.Cos(3f * ang - seed * 1.4f)
                    + 0.025f * Mathf.Sin(5f * ang + seed * 0.7f);
                if (ny > 0f) nx *= 1f + ny * 0.14f;

                float r = Mathf.Sqrt(nx * nx + ny * ny) / wobble;
                if (r >= 1.06f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                float outerMask = 1f - SmoothStep(0.88f, 1.03f, r);

                // Hairline glass meniscus rim (dark shadow bottom-right, delicate bright rim top-left)
                float rimBand = SmoothStep(0.68f, 0.92f, r) * outerMask;
                float dirDot = (-nx * 0.65f + ny * 0.76f); // +1 top-left (sun side), -1 bottom-right (shadow side)

                // Dark refracted underside edge (crucial for realistic water-on-glass depth!)
                float darkRim = rimBand * Mathf.Clamp01(-dirDot * 0.85f + 0.25f);
                // Bright refracted lower-inner caustic crescent (light focusing through water lens!)
                float caustDist = Mathf.Sqrt((nx - 0.18f) * (nx - 0.18f) + (ny + 0.44f) * (ny + 0.44f));
                float caustic = Mathf.Exp(-caustDist * caustDist * 11f) * outerMask;
                // Tiny crisp sunlit specular pinpoint top-left
                float specDist = Mathf.Sqrt((nx + 0.32f) * (nx + 0.32f) + (ny - 0.34f) * (ny - 0.34f));
                float specPinpoint = Mathf.Exp(-specDist * specDist * 38f) * outerMask;

                // Ultra-transparent interior (only 0.035 tint!) -> optical edges & glints do 95% of the visual work!
                float alpha = outerMask * Mathf.Clamp01(0.035f + darkRim * 0.42f + rimBand * 0.14f + caustic * 0.34f + specPinpoint * 0.92f);

                // Blend dark cool-navy underside refraction with luminous azure caustic & pure white pinpoint glint
                Color col = new Color(0.55f, 0.76f, 0.88f, alpha);
                col = Color.Lerp(col, new Color(0.06f, 0.18f, 0.30f, alpha), Mathf.Clamp01(darkRim * 0.88f));
                col = Color.Lerp(col, new Color(0.74f, 0.95f, 1.00f, alpha), Mathf.Clamp01(caustic * 0.80f));
                col = Color.Lerp(col, new Color(1.00f, 1.00f, 1.00f, alpha), Mathf.Clamp01(specPinpoint * 0.98f));
                col.a = alpha;

                px[y * size + x] = col;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateFleetingMistBloom(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float invR = 1f / (size * 0.48f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) * invR;
                float ny = (y - half) * invR;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 1f) { px[y * size + x] = Color.clear; continue; }
                float noise = Mathf.PerlinNoise(x * 0.08f + 5.2f, y * 0.08f + 11.7f);
                float falloff = Mathf.Pow(1f - r * r, 2.2f);
                float a = Mathf.Clamp01(falloff * Mathf.Lerp(0.6f, 1.15f, noise));
                px[y * size + x] = new Color(0.92f, 0.98f, 1f, a);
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
