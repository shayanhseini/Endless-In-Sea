using UnityEngine;

public enum GameDifficulty
{
    Easy = 0,
    Normal = 1,
    Hard = 2
}

public class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager Instance { get; private set; }

    public static GameDifficulty SelectedDifficulty { get; private set; } = GameDifficulty.Normal;
    public static bool HasUserSelectedDifficulty { get; private set; } = false;

    [Header("Difficulty Setting")]
    [SerializeField] private GameDifficulty currentDifficulty = GameDifficulty.Normal;

    [Header("Score")]
    [SerializeField] private int maxScore = 500;

    [Header("Shield & Power-Up Defaults")]
    [SerializeField] private bool enableCoins = false;
    [SerializeField] private bool startWithShield = true;
    [SerializeField] private int shieldDisableScore = 100;
    [SerializeField] private bool startWithSpeedPowerUp = true;
    [SerializeField] private int speedPowerUpEnableScore = 0;

    [Header("Easy Settings")]
    [SerializeField] private int easyStartObstacles = 1;
    [SerializeField] private int easyMaxObstacles = 2;
    [SerializeField] private float easyBaseSpeed = 9.0f;
    [SerializeField] private float easyMaxSpeed = 10.5f;
    [SerializeField, Range(0f, 1f)] private float easyDefenseChance = 0.60f;
    [SerializeField] private Vector2 easyTurnSpeedRange = new Vector2(0.20f, 0.30f);
    [SerializeField] private Vector2 easyPredictionRange = new Vector2(0.10f, 0.20f);
    [SerializeField] private int easyShieldBonusScore = 150;

    [Header("Normal Settings")]
    [SerializeField] private int normalStartObstacles = 6;
    [SerializeField] private int normalMaxObstacles = 11;
    [SerializeField] private float normalBaseSpeed = 10.0f;
    [SerializeField] private float normalMaxSpeed = 12.0f;
    [SerializeField, Range(0f, 1f)] private float normalDefenseChance = 0.90f;
    [SerializeField] private Vector2 normalTurnSpeedRange = new Vector2(0.70f, 0.85f);
    [SerializeField] private Vector2 normalPredictionRange = new Vector2(0.65f, 0.85f);
    [SerializeField] private int normalShieldBonusScore = 0;

    [Header("Hard Settings")]
    [SerializeField] private int hardStartObstacles = 12;
    [SerializeField] private int hardMaxObstacles = 18;
    [SerializeField] private float hardBaseSpeed = 11.5f;
    [SerializeField] private float hardMaxSpeed = 13.5f;
    [SerializeField, Range(0f, 1f)] private float hardDefenseChance = 0.90f;
    [SerializeField] private Vector2 hardTurnSpeedRange = new Vector2(1.05f, 1.30f);
    [SerializeField] private Vector2 hardPredictionRange = new Vector2(1.00f, 1.25f);
    [SerializeField] private int hardShieldBonusScore = -50;

    public GameDifficulty CurrentDifficulty => currentDifficulty;

    public float EasyBaseSpeed => easyBaseSpeed;
    public float EasyMaxSpeed => easyMaxSpeed;
    public float NormalBaseSpeed => normalBaseSpeed;
    public float NormalMaxSpeed => normalMaxSpeed;
    public float HardBaseSpeed => hardBaseSpeed;
    public float HardMaxSpeed => hardMaxSpeed;

    public float CurrentProgress { get; private set; }

    public int CoinCount { get; private set; }
    public int ObstacleCount { get; private set; }
    public int ShieldCount { get; private set; }
    public bool HasShield => ShieldCount > 0;
    public bool HasSpeedPowerUp { get; private set; }

    private int currentScore = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadSavedDifficulty();
        UpdateProgress();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        GameEvents.ScoreChanged += OnScoreChanged;
    }

    private void OnDisable()
    {
        GameEvents.ScoreChanged -= OnScoreChanged;
    }

    private bool difficultyLoaded = false;

    public void LoadSavedDifficulty()
    {
        if (HasUserSelectedDifficulty)
        {
            currentDifficulty = SelectedDifficulty;
        }
        else if (PlayerPrefs.HasKey("GameDifficulty"))
        {
            int saved = PlayerPrefs.GetInt("GameDifficulty", (int)GameDifficulty.Normal);
            SelectedDifficulty = (GameDifficulty)Mathf.Clamp(saved, 0, 2);
            currentDifficulty = SelectedDifficulty;
            HasUserSelectedDifficulty = true;
        }
        else
        {
            SelectedDifficulty = currentDifficulty;
        }
        difficultyLoaded = true;
    }

    public void SetDifficulty(int level)
    {
        currentDifficulty = (GameDifficulty)Mathf.Clamp(level, 0, 2);
        SelectedDifficulty = currentDifficulty;
        HasUserSelectedDifficulty = true;
        difficultyLoaded = true;
        PlayerPrefs.SetInt("GameDifficulty", (int)currentDifficulty);
        PlayerPrefs.Save();
        UpdateProgress();
    }

    public void SetDifficulty(float sliderValue)
    {
        SetDifficulty(Mathf.RoundToInt(sliderValue));
    }

    private void OnScoreChanged(int score)
    {
        currentScore = score;
        UpdateProgress();
    }

    public void UpdateProgress()
    {
        if (!difficultyLoaded)
        {
            LoadSavedDifficulty();
        }
        float courseProgress = 0f;
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
        {
            courseProgress = GameManager.Instance.CourseProgress;
        }

        // Physical course progression (0 -> 1 along the fixed strait course)
        CurrentProgress = Mathf.Clamp01(courseProgress);

        switch (currentDifficulty)
        {
            case GameDifficulty.Easy:
                ObstacleCount = Mathf.RoundToInt(Mathf.Lerp(easyStartObstacles, easyMaxObstacles, CurrentProgress));
                CoinCount = enableCoins ? Mathf.RoundToInt(Mathf.Lerp(12, 18, CurrentProgress)) : 0;
                break;

            case GameDifficulty.Hard:
                ObstacleCount = Mathf.RoundToInt(Mathf.Lerp(hardStartObstacles, hardMaxObstacles, CurrentProgress));
                CoinCount = enableCoins ? Mathf.RoundToInt(Mathf.Lerp(5, 10, CurrentProgress)) : 0;
                break;

            case GameDifficulty.Normal:
            default:
                ObstacleCount = Mathf.RoundToInt(Mathf.Lerp(normalStartObstacles, normalMaxObstacles, CurrentProgress));
                CoinCount = enableCoins ? Mathf.RoundToInt(Mathf.Lerp(8, 14, CurrentProgress)) : 0;
                break;
        }

        // Speed Boost spawns from the very start when enabled (no longer gated behind coin score)
        HasSpeedPowerUp = startWithSpeedPowerUp && (speedPowerUpEnableScore <= 0 || currentScore >= speedPowerUpEnableScore || CurrentProgress >= 0.15f);
    }

    public int GetSpeedPowerUpCountForChunk()
    {
        if (!HasSpeedPowerUp)
            return 0;

        switch (currentDifficulty)
        {
            case GameDifficulty.Easy:
                return 2;
            case GameDifficulty.Hard:
                return 1;
            case GameDifficulty.Normal:
            default:
                return 2;
        }
    }

    public int GetShieldCountForChunk()
    {
        if (!startWithShield)
            return 0;

        switch (currentDifficulty)
        {
            case GameDifficulty.Easy:
                return 3;

            case GameDifficulty.Hard:
                return 1;

            case GameDifficulty.Normal:
            default:
                return 2;
        }
    }

    public float GetCurrentTargetBaseSpeed()
    {
        float startSpd;
        float maxSpd;

        switch (currentDifficulty)
        {
            case GameDifficulty.Easy:
                startSpd = easyBaseSpeed;
                maxSpd = easyMaxSpeed;
                break;

            case GameDifficulty.Hard:
                startSpd = hardBaseSpeed;
                maxSpd = hardMaxSpeed;
                break;

            case GameDifficulty.Normal:
            default:
                startSpd = normalBaseSpeed;
                maxSpd = normalMaxSpeed;
                break;
        }

        return Mathf.Lerp(startSpd, maxSpd, CurrentProgress);
    }

    public bool RollAirDefenseActive()
    {
        float chance = normalDefenseChance;
        switch (currentDifficulty)
        {
            case GameDifficulty.Easy: chance = easyDefenseChance; break;
            case GameDifficulty.Normal: chance = normalDefenseChance; break;
            case GameDifficulty.Hard: chance = hardDefenseChance; break;
        }
        return Random.value <= chance;
    }

    public void GetAirDefenseAccuracyModifiers(out float turnSpeedMult, out float predMult)
    {
        Vector2 turnRange;
        Vector2 predRange;

        switch (currentDifficulty)
        {
            case GameDifficulty.Easy:
                turnRange = easyTurnSpeedRange;
                predRange = easyPredictionRange;
                break;

            case GameDifficulty.Hard:
                turnRange = hardTurnSpeedRange;
                predRange = hardPredictionRange;
                break;

            case GameDifficulty.Normal:
            default:
                turnRange = normalTurnSpeedRange;
                predRange = normalPredictionRange;
                break;
        }

        turnSpeedMult = Random.Range(turnRange.x, turnRange.y);
        predMult = Random.Range(predRange.x, predRange.y);
    }

    public int GetMaxScore()
    {
        return maxScore;
    }
}
