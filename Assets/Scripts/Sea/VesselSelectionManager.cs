using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages the player's selected Iranian naval watercraft (Taregh, Heydar 110, Azarakhsh, Almohandes),
/// persists across rounds, and notifies PlaneController, ShieldController, Audio, and UI immediately on change.
/// </summary>
public class VesselSelectionManager : MonoBehaviour
{
    private const string PrefKey = "SelectedSeaVessel";

    // Display order matching the 2x2 RTL Showcase Deck (top-right -> top-left -> bottom-right -> bottom-left)
    public static readonly VesselType[] DisplayOrder =
    {
        VesselType.Taregh,
        VesselType.Heydar110,
        VesselType.Azarakhsh,
        VesselType.Almohandes
    };

    public static VesselSelectionManager Instance { get; private set; }
    public static VesselType SelectedVessel { get; private set; } = VesselType.Taregh;
    public static bool HasLoadedSelection { get; private set; }

    public static event Action<VesselType> VesselChanged;

    [Header("Default Vessel")]
    [SerializeField] private VesselType defaultVessel = VesselType.Taregh;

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
            SelectVessel(VesselType.Taregh);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            SelectVessel(VesselType.Heydar110);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            SelectVessel(VesselType.Azarakhsh);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            SelectVessel(VesselType.Almohandes);
        else if (Keyboard.current.tabKey.wasPressedThisFrame)
            CycleVessel(1);
    }

    public void LoadSelection()
    {
        if (!HasLoadedSelection)
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                int saved = PlayerPrefs.GetInt(PrefKey, (int)defaultVessel);
                SelectedVessel = (VesselType)Mathf.Clamp(saved, 0, SeaVesselProfile.VesselCount - 1);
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
        SelectVessel((VesselType)Mathf.Clamp(index, 0, SeaVesselProfile.VesselCount - 1));
    }

    public VesselType GetNextVesselInOrder(int delta)
    {
        int curIdx = Array.IndexOf(DisplayOrder, SelectedVessel);
        if (curIdx < 0) curIdx = 0;
        int len = DisplayOrder.Length;
        int nextIdx = ((curIdx + delta) % len + len) % len;
        return DisplayOrder[nextIdx];
    }

    public void CycleVessel(int delta)
    {
        SelectVessel(GetNextVesselInOrder(delta));
    }

    public static SeaVesselProfile GetActiveProfile()
    {
        return SeaVesselProfile.CreateProfile(SelectedVessel);
    }
}
