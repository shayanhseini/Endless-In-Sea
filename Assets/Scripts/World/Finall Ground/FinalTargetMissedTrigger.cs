using UnityEngine;

/// <summary>
/// Placed behind the Final Naval Target Warship. Since autopilot is disabled and the player
/// steers manually to strike the warship, sailing completely past the warship ends the run
/// cleanly as a missed target instead of sailing endlessly into open sea.
/// </summary>
public class FinalTargetMissedTrigger : MonoBehaviour
{
    private bool triggered;

    private void OnEnable()
    {
        triggered = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered)
            return;

        if (!other.CompareTag("Player"))
            return;

        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
        {
            triggered = true;
            GameManager.Instance.TriggerTargetMissed();
        }
    }
}
