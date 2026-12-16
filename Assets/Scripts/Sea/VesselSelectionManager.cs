using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages the player's selected watercraft (USV / Shahpad vs Speedboat), persists across rounds,
/// and notifies PlaneController and UI immediately on change.
/// </summary>
public class VesselSelectionManager : MonoBehaviour
{
    private const string PrefKey = "SelectedSeaVessel";

    public static VesselSelectionManager Instance { get; private set; }
    public static VesselType SelectedVessel { get; private set; } = VesselType.Speedboat;
    public static bool HasLoadedSelection { get; private set; }

    public static event Action<VesselType> VesselChanged;

    [Header("Default Vessel")]
    [SerializeField] private VesselType defaultVessel = VesselType.Speedboat;

    [Header("Quick Testing Hotkeys (Waiting State)")]
    [SerializeField] private bool allowKeyboardQuickSwitch = true;

    public VesselType CurrentVessel => SelectedVessel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadSelection();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!allowKeyboardQuickSwitch || Keyboard.current == null)
            return;

        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Waiting)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            SelectVessel(VesselType.USV);
        }
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            SelectVessel(VesselType.Speedboat);
        }
        else if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            SelectVessel(SelectedVessel == VesselType.USV ? VesselType.Speedboat : VesselType.USV);
        }
    }

    public void LoadSelection()
    {
        if (!HasLoadedSelection)
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                int saved = PlayerPrefs.GetInt(PrefKey, (int)defaultVessel);
                SelectedVessel = (VesselType)Mathf.Clamp(saved, 0, 1);
            }
            else
            {
                SelectedVessel = defaultVessel;
            }

            HasLoadedSelection = true;
        }
    }

    public void SelectVessel(VesselType vesselType)
    {
        LoadSelection();

        if (SelectedVessel == vesselType)
        {
            VesselChanged?.Invoke(SelectedVessel);
            return;
        }

        SelectedVessel = vesselType;
        PlayerPrefs.SetInt(PrefKey, (int)SelectedVessel);
        PlayerPrefs.Save();

        if (GameManager.Instance != null)
            GameManager.Instance.ResetWaitingTimer();

        VesselChanged?.Invoke(SelectedVessel);
    }

    public void SelectVesselByIndex(int index)
    {
        SelectVessel((VesselType)Mathf.Clamp(index, 0, 1));
    }

    public static SeaVesselProfile GetActiveProfile()
    {
        return SelectedVessel == VesselType.USV
            ? SeaVesselProfile.CreateUSVProfile()
            : SeaVesselProfile.CreateSpeedboatProfile();
    }
}
