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

    public bool IsMovementEnabled { get; private set; }

    // Smooth launch acceleration ramp (avoids startling first-time CV players) & Near-Miss mini-surge
    private float launchElapsed;
    private float launchRampDuration = 1.35f;
    private float launchRampFactor = 1f;
    private float nearMissTimer;
    private float nearMissDuration = 0.90f;
    private float nearMissBonus = 0.20f;

    // Smooth deceleration brake during non-collision Standoff Rocket-Salvo Victory
    private bool strikeBrakeActive;
    private float strikeBrakeElapsed;
    private float strikeBrakeDuration = 0.78f;
    private float strikeBrakeFactor = 1f;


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
        if (!IsMovementEnabled)
            return;

        bool speedDirty = false;
        if (launchElapsed < launchRampDuration)
        {
            launchElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(launchElapsed / Mathf.Max(0.05f, launchRampDuration));
            launchRampFactor = Mathf.Lerp(0.34f, 1f, Mathf.SmoothStep(0f, 1f, t));
            speedDirty = true;
        }
        else if (launchRampFactor < 0.999f)
        {
            launchRampFactor = 1f;
            speedDirty = true;
        }

        if (nearMissTimer > 0f)
        {
            nearMissTimer = Mathf.Max(0f, nearMissTimer - Time.deltaTime);
            speedDirty = true;
        }

        if (strikeBrakeActive)
        {
            strikeBrakeElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(strikeBrakeElapsed / Mathf.Max(0.1f, strikeBrakeDuration));
            // Silky-smooth S-curve cosine coast-down: zero jerk at t=0 (keeps cruising while firing!)
            // and zero snap at t=1 (glides effortlessly to a natural hydrodynamic stop on the waves!)
            strikeBrakeFactor = 0.5f * (1f + Mathf.Cos(Mathf.PI * t));
            if (t >= 1f)
            {
                strikeBrakeFactor = 0f;
                strikeBrakeActive = false;
                IsMovementEnabled = false;
            }
            speedDirty = true;
        }

        if (difficultyManager != null)
        {
            progressThrottleTimer += Time.deltaTime;
            if (progressThrottleTimer >= PROGRESS_THROTTLE_INTERVAL)
            {
                progressThrottleTimer = 0f;
                difficultyManager.UpdateProgress();
                BaseWorldSpeed = difficultyManager.GetCurrentTargetBaseSpeed();
                speedDirty = true;
            }
        }

        if (speedDirty)
            UpdateWorldSpeed();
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
        IsMovementEnabled = true;
        launchElapsed = 0f;
        launchRampFactor = 0.34f;
        nearMissTimer = 0f;
        strikeBrakeActive = false;
        strikeBrakeElapsed = 0f;
        strikeBrakeFactor = 1f;
        if (difficultyManager != null)
        {
            difficultyManager.UpdateProgress();
            BaseWorldSpeed = difficultyManager.GetCurrentTargetBaseSpeed();
        }
        UpdateWorldSpeed();
    }


    private void StopMovement()
    {
        IsMovementEnabled = false;
        nearMissTimer = 0f;
        strikeBrakeActive = false;
        strikeBrakeFactor = 0f;
        WorldSpeed = 0f;
    }

    /// <summary>Smoothly eases forward sea motion to zero for the clean standoff rocket salvo victory.</summary>
    public void SmoothBrakeForVictoryStrike(float duration = 0.85f)
    {
        if (strikeBrakeActive)
            return;
        strikeBrakeActive = true;
        strikeBrakeElapsed = 0f;
        strikeBrakeDuration = Mathf.Max(0.15f, duration);
        nearMissTimer = 0f;
    }

    /// <summary>Immediately anchors world & Oil Tanker at exact zero speed so neither drifts closer at victory.</summary>
    public void HardStopForVictory()
    {
        IsMovementEnabled = false;
        strikeBrakeActive = false;
        strikeBrakeFactor = 0f;
        nearMissTimer = 0f;
        WorldSpeed = 0f;
    }

    public void TriggerNearMissSurge(float bonus = 0.20f, float duration = 0.90f)
    {
        if (!IsMovementEnabled) return;
        nearMissBonus = Mathf.Clamp(bonus, 0.05f, 0.35f);
        nearMissDuration = Mathf.Max(0.25f, duration);
        nearMissTimer = nearMissDuration;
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


    public bool IsNearMissSurgeActive => nearMissTimer > 0f;

    private void UpdateWorldSpeed()
    {
        float nearMissMult = nearMissTimer > 0f
            ? 1f + nearMissBonus * Mathf.Clamp01(nearMissTimer / Mathf.Max(0.05f, nearMissDuration))
            : 1f;

        WorldSpeed =
            BaseWorldSpeed *
            SpeedMultiplier *
            VesselSpeedMultiplier *
            launchRampFactor *
            nearMissMult *
            strikeBrakeFactor;
    }
}