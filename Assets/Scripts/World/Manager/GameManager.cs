using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static bool AutoRestartNextRound { get; set; } = false;

    [Header("References")]
    [SerializeField] private FadeController fadeController;
    [SerializeField] private WorldMovementManager worldMovement;


    [Header("Game Timer & Fixed Time-Trial Course")]
    [SerializeField] private float gameDuration = 75f;
    [SerializeField] private float targetCourseWorldDistance = 856f;

    public float GameDuration => gameDuration;
    public float TargetCourseWorldDistance => targetCourseWorldDistance;

    [Header("Auto Restart")]
    [SerializeField] private bool autoRestartEnabled = false;
    [SerializeField] private float autoRestartDelay = 1.2f;
    [SerializeField] private float autoRestartDelayWin = 2.5f;

    [Header("Auto Start")]
    [SerializeField] private bool autoStartEnabled = false;
    [Min(0.5f)]
    [SerializeField] private float autoStartDelay = 7f;

    public float RemainingTime { get; private set; }
    public float ElapsedTime => Mathf.Clamp(gameDuration - RemainingTime, 0f, gameDuration);
    public float WorldTravelled { get; private set; }
    public float CourseProgress => targetCourseWorldDistance > 1f
        ? Mathf.Clamp01(WorldTravelled / targetCourseWorldDistance)
        : 0f;
    public bool TimedOut { get; private set; }
    public bool TargetMissed { get; private set; }

    public int Score { get; private set; }

    public float Distance { get; private set; }

    public GameState State { get; private set; }

    public GroundType CurrentGroundType { get; private set; }
    
    private bool gameTimeFinished;
    private bool timerLockedForFinalStrike;
    private Coroutine autoRestartCoroutine;
    private float waitingTimer;
    private bool waitingForFirstInput = true;

    public bool IsEndingSequence { get; private set; }


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        State = GameState.Waiting;

        Score = 0;

        Distance = 0f;
        WorldTravelled = 0f;

        RemainingTime = gameDuration;

        gameTimeFinished = false;
        timerLockedForFinalStrike = false;
        IsEndingSequence = false;
        TimedOut = false;
        TargetMissed = false;

        waitingForFirstInput = !AutoRestartNextRound;
        waitingTimer = 0f;
        autoRestartCoroutine = null;
    }

    private void Start()
    {
        if (DroneVision.DroneVisionInput.Instance != null)
        {
            // Keep steering-wheel CV live on Start Menu & after round reload (always restore Boat Wheel mode for Stage 1!)
            DroneVision.DroneVisionInput.Instance.SetSteeringWheelMode(true);
            DroneVision.DroneVisionInput.Instance.SetPaused(false);
            DroneVision.DroneVisionInput.Instance.OnLockChanged += HandleDroneVisionLockChanged;
        }

        if (AutoRestartNextRound)
        {
            AutoRestartNextRound = false;
            TriggerAutoRestartRound();
        }
    }

    private void TriggerAutoRestartRound()
    {
        waitingForFirstInput = false;

        SeaUIController seaUI = FindFirstObjectByType<SeaUIController>();
        if (seaUI != null)
        {
            seaUI.StartAutoRestartGame();
            return;
        }

        StartGame();
    }

    private void HandleDroneVisionLockChanged(bool locked)
    {
        // Do not auto-start game on lock changed; wait for user to click Start button
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.OnLockChanged -= HandleDroneVisionLockChanged;
        }
    }


    private void OnEnable()
    {
        SelectRandomGround();
        
        gameTimeFinished = false;
    }


    private void Update()
    {
        if (State == GameState.Waiting && waitingForFirstInput)
        {
            waitingTimer += Time.deltaTime;
            if (autoStartEnabled && waitingTimer >= autoStartDelay)
            {
                waitingForFirstInput = false;
                TriggerAutoStart();
            }
            return;
        }

        if (State != GameState.Playing)
            return;


        UpdateDistance();

        UpdateTimer();
    }

    public void ResetWaitingTimer()
    {
        waitingTimer = 0f;
    }

    public void TriggerAutoStart()
    {
        if (State != GameState.Waiting)
            return;

        waitingForFirstInput = false;

        SeaUIController seaUI = FindFirstObjectByType<SeaUIController>();
        if (seaUI != null)
        {
            seaUI.StartGame();
            return;
        }

        StartGame();
    }


    private void SelectRandomGround()
    {
        /*GroundType[] groundTypes =
            (GroundType[])Enum.GetValues(
                typeof(GroundType)
            );


        int randomIndex =
            UnityEngine.Random.Range(
                0,
                groundTypes.Length
            );


        CurrentGroundType =
            groundTypes[randomIndex];
            */

        CurrentGroundType = GroundType.Sea;


        Debug.Log(
            $"Selected Ground: {CurrentGroundType}"
        );
    }


    public void StartGame()
    {
        waitingForFirstInput = false;

        if (State != GameState.Waiting)
            return;

        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.SetPaused(false);
        }

        State =
            GameState.Playing;


        RemainingTime =
            gameDuration;


        GameEvents.RaiseGameStarted();
    }


    public void AddScore(int amount)
    {
        if (State != GameState.Playing)
            return;


        Score += amount;


        GameEvents.RaiseScoreChanged(
            Score
        );
    }


    private void UpdateDistance()
    {
        if (worldMovement == null || !worldMovement.IsMovementEnabled)
            return;

        WorldTravelled += worldMovement.WorldSpeed * Time.deltaTime;
        Distance += worldMovement.RealSpeed * Time.deltaTime;
    }


    public void LockTimerForFinalStrike()
    {
        timerLockedForFinalStrike = true;
    }

    public void BeginEndingSequence()
    {
        timerLockedForFinalStrike = true;
        IsEndingSequence = true;
    }

    public void TriggerTargetMissed()
    {
        if (State != GameState.Playing || IsEndingSequence)
            return;

        TargetMissed = true;
        GameOver();
    }


    private void UpdateTimer()
    {
        if (gameTimeFinished || timerLockedForFinalStrike)
            return;

        RemainingTime -= Time.deltaTime;

        if (RemainingTime <= 0f)
        {
            RemainingTime = 0f;
            gameTimeFinished = true;
            TimedOut = true;

            GameOver();
        }
    }


    public void GameOver()
    {
        if (State != GameState.Playing)
            return;

        Time.timeScale = 1f;
        IsEndingSequence = false;

        // Keep CV steering-wheel live on EndPanel so kiosk visitors can hands-free retry
        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.SetPaused(false);
        }

        State =
            GameState.GameOver;

        GameEvents.RaiseGameOver();

        if (autoRestartEnabled)
        {
            AutoRestartNextRound = true;

            if (autoRestartCoroutine == null)
            {
                autoRestartCoroutine =
                    StartCoroutine(AutoRestartAfterGameOver());
            }
        }
    }


    private IEnumerator AutoRestartAfterGameOver()
    {
        yield return new WaitForSecondsRealtime(autoRestartDelay);
        RestartGame();
    }


    public void Victory()
    {
        if (State != GameState.Playing)
            return;

        Time.timeScale = 1f;
        IsEndingSequence = false;

        // Keep CV steering-wheel live on EndPanel so kiosk visitors can hands-free retry
        if (DroneVision.DroneVisionInput.Instance != null)
        {
            DroneVision.DroneVisionInput.Instance.SetPaused(false);
        }

        State =
            GameState.Victory;

        GameEvents.RaiseVictory();

        if (autoRestartEnabled)
        {
            AutoRestartNextRound = true;

            if (autoRestartCoroutine == null)
            {
                autoRestartCoroutine =
                    StartCoroutine(AutoRestartAfterVictory());
            }
        }
    }

    private IEnumerator AutoRestartAfterVictory()
    {
        yield return new WaitForSecondsRealtime(autoRestartDelayWin);
        RestartGame();
    }


    public void RestartGameWithEffect()
    {
        StartCoroutine(
            RestartGameRoutine()
        );
    }


    private IEnumerator RestartGameRoutine()
    {
        if (fadeController != null && fadeController.isActiveAndEnabled)
        {
            fadeController.FadeOut();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        RestartGame();
    }


    public void RestartImmediate()
    {
        Time.timeScale = 1f;
        AutoRestartNextRound = true;
        RestartGame();
    }


    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        AutoRestartNextRound = false;
        RestartGame();
    }


    public void RestartGame()
    {
        Time.timeScale = 1f;
        Scene currentScene =
            SceneManager.GetActiveScene();


        SceneManager.LoadScene(
            currentScene.buildIndex
        );
    }


    public void Quit()
    {
        AutoRestartNextRound = false;
        Application.Quit();
    }
}


public enum GameState
{
    Waiting,
    Playing,
    Victory,
    GameOver
}


public enum GroundType
{
    Desert,
    Dirt,
    Sea
}
