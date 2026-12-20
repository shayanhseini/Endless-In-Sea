using UnityEngine;

/// <summary>
/// Legacy aircraft sky wind-line controller — kept disabled for maritime gameplay so aerial
/// white wind streaks never appear across the Persian Gulf sky.
/// </summary>
public class SpeedLineController : MonoBehaviour
{
    [SerializeField] private GameObject speedLine;

    private void Awake()
    {
        DisableSpeedLine();
    }

    private void OnEnable()
    {
        DisableSpeedLine();
        GameEvents.GameOver += DisableSpeedLine;
        GameEvents.GameStarted += DisableSpeedLine;
    }

    private void OnDisable()
    {
        GameEvents.GameOver -= DisableSpeedLine;
        GameEvents.GameStarted -= DisableSpeedLine;
    }

    private void DisableSpeedLine()
    {
        if (speedLine != null)
            speedLine.SetActive(false);
    }
}
