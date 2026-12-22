using UnityEngine;

/// <summary>
/// Legacy final-sequence autopilot holder retained for scene serialization compatibility.
/// Ramming autopilot is intentionally disabled because the player now executes a clean,
/// non-collision 120m Standoff Rocket-Salvo Victory via FinallTarget & SeaRocketStrikeController.
/// </summary>
public class FinalSequenceController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform plane;

    [Header("Auto Pilot (Legacy - Disabled for Standoff Rocket Strike)")]
    [SerializeField] private float autoPilotSpeed = 20f;
    [SerializeField] private float autoPilotRotationSpeed = 4f;

    private bool isAutoPilot;

    private void OnEnable()
    {
        isAutoPilot = false;
        GameEvents.Victory += StopAutoPilot;
        GameEvents.GameOver += StopAutoPilot;
    }

    private void OnDisable()
    {
        GameEvents.Victory -= StopAutoPilot;
        GameEvents.GameOver -= StopAutoPilot;
        isAutoPilot = false;
    }

    public void StopAutoPilot()
    {
        isAutoPilot = false;
    }
}
