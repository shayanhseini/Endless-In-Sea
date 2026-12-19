using System.Collections;
using UnityEngine;

public class PlaneCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlaneController planeController;

    [Header("Naval Follow & Horizon Feel")]
    [SerializeField] private float horizontalFollowWeight = 0.56f;
    [SerializeField] private float horizontalFollowSmoothness = 6.5f;
    [SerializeField] private float rollAmount = 3.2f;
    [SerializeField] private float yawLeadAmount = 2.5f;
    [SerializeField] private float worldCurveYawAmount = 1.0f;
    [SerializeField] private float worldCurveRollAmount = 0.5f;
    [SerializeField] private float rotationSmoothness = 5f;

    [Header("Sea Swell Bob")]
    [SerializeField] private float bobAmount = 0.10f;
    [SerializeField] private float bobSpeed = 1.4f;

    [Header("FOV")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float normalFOV = 62f;
    [SerializeField] private float speedFOV = 74f;
    [SerializeField] private float throttleGasFOVBonus = 4.8f;
    [SerializeField] private float throttleBrakeFOVReduction = 3.2f;
    [SerializeField] private float fovTransitionDuration = 0.25f;

    [Header("Cinematic Follow")]
    [SerializeField] private float cinematicFollowDistance = 8f;
    [SerializeField] private float cinematicHeight = 2.6f;
    [SerializeField] private float cinematicPositionSmoothness = 3f;
    [SerializeField] private float cinematicRotationSmoothness = 4f;
    [SerializeField] private float cinematicLookAhead = 3f;

    private Quaternion initialRotation;
    private Vector3 initialPosition;

    private bool isSpeedBoostFovActive;

    private Transform cinematicTarget;
    private bool isCinematic;
    private Vector3 cinematicVelocity;
    private float currentFollowX;

    private void Awake()
    {
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;
        currentFollowX = initialPosition.x;

        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (targetCamera != null)
        {
            targetCamera.fieldOfView = normalFOV;
        }

        isCinematic = false;
        cinematicTarget = null;
    }

    private void LateUpdate()
    {
        if (isCinematic)
        {
            CinematicFollow();
            return;
        }

        RotateCamera();
        FollowAndBobCamera();
        UpdateDynamicFOV();
    }

    private void RotateCamera()
    {
        if (planeController == null)
            return;

        float horizontalInput = planeController.Input.x;
        float vesselRollMult = planeController.ActiveProfile.cameraRollMultiplier > 0.01f
            ? planeController.ActiveProfile.cameraRollMultiplier
            : 1f;

        // No vertical pitch from player input (no up/down in sea mode)
        float worldCurveNorm = SeaWorldCurvatureController.Instance != null
            ? SeaWorldCurvatureController.Instance.NormalizedCurve
            : 0f;

        float targetRoll = -horizontalInput * rollAmount * vesselRollMult - worldCurveNorm * worldCurveRollAmount;
        float targetYaw = horizontalInput * yawLeadAmount + worldCurveNorm * worldCurveYawAmount;

        Quaternion targetRotation =
            initialRotation *
            Quaternion.Euler(0f, targetYaw, targetRoll);

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            1f - Mathf.Exp(-rotationSmoothness * Time.deltaTime)
        );
    }

    private void FollowAndBobCamera()
    {
        float targetX = initialPosition.x;
        float lagSpeed = horizontalFollowSmoothness;

        if (planeController != null)
        {
            targetX = initialPosition.x + planeController.transform.position.x * horizontalFollowWeight;
            if (planeController.ActiveProfile.cameraFollowLag > 0.1f)
                lagSpeed = planeController.ActiveProfile.cameraFollowLag;
        }

        currentFollowX = Mathf.Lerp(currentFollowX, targetX, 1f - Mathf.Exp(-lagSpeed * Time.deltaTime));

        float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmount;

        Vector3 targetPosition = initialPosition;
        targetPosition.x = currentFollowX;
        targetPosition.y += offsetY;

        transform.localPosition = targetPosition;
    }

    // =========================================================
    // Cinematic
    // =========================================================

    public void StartCinematicFollow(Transform target)
    {
        if (target == null)
            return;

        cinematicTarget = target;
        isCinematic = true;
        cinematicVelocity = Vector3.zero;

        Vector3 desiredPosition = ComputeCinematicDesiredPosition();
        transform.position = desiredPosition;

        Vector3 lookPosition = cinematicTarget.position + cinematicTarget.forward * cinematicLookAhead;
        Vector3 direction = lookPosition - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    public void StopCinematicFollow()
    {
        isCinematic = false;
        cinematicTarget = null;
        cinematicVelocity = Vector3.zero;
    }

    private Vector3 ComputeCinematicDesiredPosition()
    {
        Vector3 flatForward = cinematicTarget.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.001f)
            flatForward = Vector3.forward;
        flatForward.Normalize();

        Vector3 desiredPosition =
            cinematicTarget.position
            - flatForward * cinematicFollowDistance
            + Vector3.up * cinematicHeight;

        float minWaterClearance = SeaWaveField.SeaLevel + 1.8f;
        if (desiredPosition.y < minWaterClearance)
            desiredPosition.y = minWaterClearance;

        return desiredPosition;
    }

    private void CinematicFollow()
    {
        if (cinematicTarget == null)
            return;

        Vector3 desiredPosition = ComputeCinematicDesiredPosition();

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref cinematicVelocity,
            0.05f
        );

        Vector3 lookPosition = cinematicTarget.position + cinematicTarget.forward * cinematicLookAhead;
        Vector3 direction = lookPosition - transform.position;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            1f - Mathf.Exp(-16f * Time.deltaTime)
        );
    }

    // =========================================================
    // Gameplay Setup
    // =========================================================

    public void SetInitialTransform(Vector3 position, Quaternion rotation)
    {
        initialPosition = transform.parent != null
            ? transform.parent.InverseTransformPoint(position)
            : position;

        currentFollowX = initialPosition.x;

        initialRotation = transform.parent != null
            ? Quaternion.Inverse(transform.parent.rotation) * rotation
            : rotation;
    }

    // =========================================================
    // FOV
    // =========================================================

    public void SetSpeedFOV(bool active)
    {
        isSpeedBoostFovActive = active;
    }

    private void UpdateDynamicFOV()
    {
        if (targetCamera == null)
            return;

        float baseFov = isSpeedBoostFovActive ? speedFOV : normalFOV;
        float throttle = planeController != null ? planeController.CurrentThrottle : 0f;
        float throttleOffset = throttle >= 0f
            ? throttle * throttleGasFOVBonus
            : throttle * throttleBrakeFOVReduction;

        float desiredFov = Mathf.Clamp(baseFov + throttleOffset, 54f, 82f);
        float speed = fovTransitionDuration > 0.01f ? (2.2f / fovTransitionDuration) : 8f;
        targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, desiredFov, 1f - Mathf.Exp(-speed * Time.deltaTime));
    }
}
