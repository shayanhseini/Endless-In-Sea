using System;
using UnityEngine;

public class GroundDefenceHolder : MonoBehaviour
{
    [SerializeField] private Radar[] radars;
    [SerializeField] private Missile[] missiles;

    public void ResetMissile()
    {
        ResetMissile(DifficultyManager.Instance);
    }

    public void ResetMissile(DifficultyManager difficultyManager)
    {
        bool hasRadars = radars != null && radars.Length > 0;
        bool hasMissiles = missiles != null && missiles.Length > 0;
        if (!hasRadars && !hasMissiles)
            return;

        bool isActive = true;
        float turnSpeedMult = 1f;
        float predMult = 1f;

        if (difficultyManager != null)
        {
            isActive = difficultyManager.RollAirDefenseActive();
            difficultyManager.GetAirDefenseAccuracyModifiers(out turnSpeedMult, out predMult);
        }

        if (hasRadars)
        {
            foreach (Radar radar in radars)
            {
                if (radar == null) continue;
                radar.SetDetectedPlayer(false);
                radar.gameObject.SetActive(isActive);
            }
        }

        if (hasMissiles)
        {
            foreach (Missile missile in missiles)
            {
                if (missile == null) continue;
                missile.StopAndReset();
                missile.ApplyDifficultyModifiers(turnSpeedMult, predMult);
                if (!isActive)
                {
                    missile.gameObject.SetActive(false);
                }
            }
        }

        AirDefenseController[] controllers = GetComponentsInChildren<AirDefenseController>(true);
        if (controllers != null)
        {
            foreach (AirDefenseController controller in controllers)
            {
                if (controller != null)
                    controller.enabled = isActive;
            }
        }
    }
}
