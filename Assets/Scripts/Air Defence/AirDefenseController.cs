using System;
using UnityEngine;

public class AirDefenseController : MonoBehaviour
{
    [Header("References")]
    private Transform player;

    [SerializeField] private Radar radar;
    [SerializeField] private Transform missileSpawnPoint;
    [SerializeField] private Missile missile;
    [SerializeField] private AudioSource launchSound;


    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 5f;
    [SerializeField] private Vector3 modelRotationOffset = Vector3.zero;


    private bool hasFired;

    private float initialY;


    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
                Debug.Log("Plane Found");
            }
        }

        if (player != null)
        {
            SetInitialRotation();
        }
    }


    private void OnEnable()
    {
        hasFired = false;

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
                SetInitialRotation();
            }
        }

        if (radar != null)
            radar.gameObject.SetActive(true);

        if (missile != null)
            missile.gameObject.SetActive(false);
    }


    private void Update()
    {
        if (player == null)
            return;

        float dz = transform.position.z - player.position.z;
        if (dz < -15f || dz > 120f)
            return;

        RotateTowardsPlayer();
    }


    private void SetInitialRotation()
    {
        Vector3 direction = player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        direction.Normalize();

        // زاویه افقی نسبت به Forward
        float targetY = Quaternion.LookRotation(direction).eulerAngles.y + modelRotationOffset.y;

        initialY = targetY;

        transform.rotation = Quaternion.Euler(modelRotationOffset.x, initialY, modelRotationOffset.z);
    }


    private void RotateTowardsPlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float targetY = Quaternion.LookRotation(direction).eulerAngles.y + modelRotationOffset.y;

        Quaternion targetRotation = Quaternion.Euler(
            modelRotationOffset.x,
            targetY,
            modelRotationOffset.z
        );

        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }


    public void Fire()
    {
        if (hasFired)
            return;

        if (missile == null ||
            player == null)
            return;

        GameEvents.RaiseLaunchMissile();

        hasFired = true;

        missile.gameObject.SetActive(true);

        missile.SetTarget(player);

        if (launchSound != null)
            launchSound.Play();
    }
}