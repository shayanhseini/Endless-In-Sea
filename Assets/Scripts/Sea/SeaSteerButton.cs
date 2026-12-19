using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pointer-hold button for the on-screen left/right steering pad.
/// </summary>
public class SeaSteerButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float direction = -1f; // -1 = Left, +1 = Right
    [SerializeField] private PlaneController playerController;

    private bool isHeld;

    public bool IsHeld => isHeld;

    public void Configure(float dir, PlaneController controller)
    {
        direction = dir;
        playerController = controller;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isHeld = true;
        Apply();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Release();
    }

    private void OnDisable()
    {
        Release();
    }

    private void Apply()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<PlaneController>();

        if (playerController != null)
            playerController.SetExternalHorizontalInput(direction);
    }

    private void Release()
    {
        if (!isHeld) return;
        isHeld = false;
        if (playerController != null)
            playerController.SetExternalHorizontalInput(0f);
    }
}
