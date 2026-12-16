using UnityEngine;

public class StartChunkEnvironment : MonoBehaviour
{
    [Header("Environment")]
    [SerializeField] private GameObject seaEnvironment;
    [SerializeField] private GameObject desertEnvironment;
    [SerializeField] private GameObject dirtEnvironment;

    [Header("References")]
    [SerializeField] private GameManager gameManager;


    private void Start()
    {
        ApplyEnvironment();
    }


    private void ApplyEnvironment()
    {
        if (seaEnvironment != null) seaEnvironment.SetActive(false);
        if (desertEnvironment != null) desertEnvironment.SetActive(false);
        if (dirtEnvironment != null) dirtEnvironment.SetActive(false);

        if (gameManager == null)
        {
            if (seaEnvironment != null) seaEnvironment.SetActive(true);
            return;
        }

        switch (gameManager.CurrentGroundType)
        {
            case GroundType.Sea:
                if (seaEnvironment != null)
                    seaEnvironment.SetActive(true);
                else if (dirtEnvironment != null)
                    dirtEnvironment.SetActive(true);
                break;

            case GroundType.Desert:
                if (desertEnvironment != null)
                    desertEnvironment.SetActive(true);
                break;

            case GroundType.Dirt:
                if (dirtEnvironment != null)
                    dirtEnvironment.SetActive(true);
                break;
        }
    }
}