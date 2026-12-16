using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Greyscale Start Panel UI controller allowing the player to select between
/// USV (شهپاد) and Speedboat (قایق تندرو) before launching.
/// </summary>
public class VesselSelectionUIController : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button usvButton;
    [SerializeField] private Button speedboatButton;

    [Header("Visuals")]
    [SerializeField] private Image usvBackground;
    [SerializeField] private Image speedboatBackground;
    [SerializeField] private TMP_Text usvLabel;
    [SerializeField] private TMP_Text speedboatLabel;
    [SerializeField] private TMP_Text specsLabel;

    [Header("Greyscale Palette")]
    [SerializeField] private Color activeFillColor = new Color(0.88f, 0.89f, 0.91f, 0.96f);
    [SerializeField] private Color inactiveFillColor = new Color(0.20f, 0.21f, 0.23f, 0.88f);
    [SerializeField] private Color activeTextColor = new Color(0.10f, 0.11f, 0.12f, 1f);
    [SerializeField] private Color inactiveTextColor = new Color(0.82f, 0.84f, 0.86f, 1f);

    private GameAudioController audioController;

    private void Awake()
    {
        audioController = FindFirstObjectByType<GameAudioController>();

        if (usvButton != null)
            usvButton.onClick.AddListener(() => OnSelectVessel(VesselType.USV));

        if (speedboatButton != null)
            speedboatButton.onClick.AddListener(() => OnSelectVessel(VesselType.Speedboat));
    }

    private void OnEnable()
    {
        VesselSelectionManager.VesselChanged += HandleVesselChanged;
        RefreshVisuals(VesselSelectionManager.SelectedVessel);
    }

    private void OnDisable()
    {
        VesselSelectionManager.VesselChanged -= HandleVesselChanged;
    }

    private void Start()
    {
        if (VesselSelectionManager.Instance != null)
            VesselSelectionManager.Instance.LoadSelection();

        RefreshVisuals(VesselSelectionManager.SelectedVessel);
    }

    private void OnSelectVessel(VesselType vesselType)
    {
        if (VesselSelectionManager.Instance != null)
        {
            VesselSelectionManager.Instance.SelectVessel(vesselType);
        }
        else
        {
            RefreshVisuals(vesselType);
        }

        if (audioController == null)
            audioController = FindFirstObjectByType<GameAudioController>();

        if (audioController != null)
            audioController.PlayButtonSound();
    }

    private void HandleVesselChanged(VesselType vesselType)
    {
        RefreshVisuals(vesselType);
    }

    private void RefreshVisuals(VesselType selected)
    {
        bool isUSV = selected == VesselType.USV;

        if (usvBackground != null)
            usvBackground.color = isUSV ? activeFillColor : inactiveFillColor;

        if (speedboatBackground != null)
            speedboatBackground.color = !isUSV ? activeFillColor : inactiveFillColor;

        if (usvLabel != null)
            usvLabel.color = isUSV ? activeTextColor : inactiveTextColor;

        if (speedboatLabel != null)
            speedboatLabel.color = !isUSV ? activeTextColor : inactiveTextColor;

        if (specsLabel != null)
        {
            specsLabel.text = isUSV
                ? "USV (SHAHPAD)  |  WAVE-PIERCING  |  STABILIZED HULL  |  PRECISION WATERJET"
                : "SPEEDBOAT  |  PLANING V-HULL  |  HIGH-SPEED CARVE  |  AGILE HYDRO-DRIFT";
        }
    }
}
