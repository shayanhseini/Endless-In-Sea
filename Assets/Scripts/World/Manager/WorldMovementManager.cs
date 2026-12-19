using UnityEngine;

public class WorldMovementManager : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField] private float startSpeed = 10f;
    [SerializeField] private float speedAtMaxScore = 12f;
    [SerializeField] private float speedIncreaseAfterMaxScore = 0.02f;

    [Header("Real Speed")]
    [SerializeField] private float realSpeedMultiplier = 20f;

    [Header("Difficulty")]
    [SerializeField] private DifficultyManager difficultyManager;


    public float RealSpeed =>
        WorldSpeed * realSpeedMultiplier;

    private int _maxScore;


    public float BaseWorldSpeed { get; private set; }

    public float WorldSpeed { get; private set; }

    public float SpeedMultiplier { get; private set; } = 1f;

    public float VesselSpeedMultiplier { get; private set; } = 1f;

    public float PlayerThrottleMultiplier { get; private set; } = 1f;

    public float PlayerThrottleNormalized { get; private set; } = 0f;

    public bool IsMovementEnabled { get; private set; }


    private void Awake()
    {
        _maxScore =
            difficultyManager != null ? difficultyManager.GetMaxScore() : 500;

        float initialSpeed =
            difficultyManager != null ? difficultyManager.GetCurrentTargetBaseSpeed() : startSpeed;

        BaseWorldSpeed =
            initialSpeed;

        WorldSpeed =
            initialSpeed;

        SpeedMultiplier =
            1f;

        IsMovementEnabled =
            false;
    }


    private float progressThrottleTimer = 0f;
    private const float PROGRESS_THROTTLE_INTERVAL = 0.25f;

    private void Update()
    {
        if (!IsMovementEnabled || difficultyManager == null)
            return;

        progressThrottleTimer += Time.deltaTime;
        if (progressThrottleTimer >= PROGRESS_THROTTLE_INTERVAL)
        {
            progressThrottleTimer = 0f;
            difficultyManager.UpdateProgress();
            BaseWorldSpeed = difficultyManager.GetCurrentTargetBaseSpeed();
            UpdateWorldSpeed();
        }
    }


    private void OnEnable()
    {
        GameEvents.GameStarted += StartMovement;
        
        GameEvents.GameOver += StopMovement;
        GameEvents.Victory += StopMovement;
        
        GameEvents.ScoreChanged += UpdateSpeed;
    }


    private void OnDisable()
    {
        GameEvents.GameStarted -= StartMovement;
        
        GameEvents.GameOver -= StopMovement;
        GameEvents.Victory -= StopMovement;
        
        GameEvents.ScoreChanged -= UpdateSpeed;
    }


    private void StartMovement()
    {
        PlayerThrottleMultiplier = 1f;
        PlayerThrottleNormalized = 0f;
        IsMovementEnabled = true;
        UpdateWorldSpeed();
    }


    private void StopMovement()
    {
        IsMovementEnabled = false;
        PlayerThrottleMultiplier = 1f;
        PlayerThrottleNormalized = 0f;
        UpdateWorldSpeed();
    }


    private void UpdateSpeed(int score)
    {
        if (difficultyManager != null)
        {
            difficultyManager.UpdateProgress();
            BaseWorldSpeed = difficultyManager.GetCurrentTargetBaseSpeed();
        }
        else
        {
            float newBaseSpeed;
            if (score <= _maxScore)
            {
                float progress =
                    Mathf.Clamp01(
                        (float)score / _maxScore
                    );

                newBaseSpeed =
                    Mathf.Lerp(
                        startSpeed,
                        speedAtMaxScore,
                        progress
                    );
            }
            else
            {
                int scoreAfterMax =
                    score - _maxScore;

                newBaseSpeed =
                    speedAtMaxScore +
                    scoreAfterMax *
                    speedIncreaseAfterMaxScore;
            }

            BaseWorldSpeed =
                newBaseSpeed;
        }

        UpdateWorldSpeed();
    }


    public void SetSpeedMultiplier(
        float multiplier)
    {
        SpeedMultiplier =
            Mathf.Max(
                0f,
                multiplier
            );


        UpdateWorldSpeed();
    }


    public void SetVesselSpeedMultiplier(
        float multiplier)
    {
        VesselSpeedMultiplier =
            Mathf.Clamp(
                multiplier,
                0.5f,
                2f
            );

        UpdateWorldSpeed();
    }


    /// <summary>
    /// Sets continuous player throttle (-1 = Brake, 0 = Cruise, +1 = Gas) from CV steering-wheel elevation or W/S keys.
    /// </summary>
    public void SetPlayerThrottle(float normalizedThrottle, float minMult = 0.58f, float maxMult = 1.38f)
    {
        PlayerThrottleNormalized = Mathf.Clamp(normalizedThrottle, -1f, 1f);
        PlayerThrottleMultiplier = PlayerThrottleNormalized >= 0f
            ? Mathf.Lerp(1f, maxMult, PlayerThrottleNormalized)
            : Mathf.Lerp(1f, minMult, -PlayerThrottleNormalized);

        UpdateWorldSpeed();
    }


    private void UpdateWorldSpeed()
    {
        // Cap combined Boost + Full Gas so high-speed maneuvers remain thrilling yet controllable
        float combinedMult = Mathf.Min(SpeedMultiplier * PlayerThrottleMultiplier, 2.25f);
        WorldSpeed =
            BaseWorldSpeed *
            combinedMult *
            VesselSpeedMultiplier;
    }
}