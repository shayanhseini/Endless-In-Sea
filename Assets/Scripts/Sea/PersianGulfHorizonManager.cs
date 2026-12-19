using UnityEngine;

/// <summary>
/// Keeps the iconic distant Persian Gulf & Strait of Hormuz horizon landmarks
/// (Qeshm, Kish, Hormuz, Larak/Hengam islands, Hormozgan mountain backdrop, and distant tankers)
/// anchored cleanly to the player's voyage with authentic slow nautical parallax and rigid heading
/// alignment matching SeaWorldCurvatureController.
/// </summary>
public class PersianGulfHorizonManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform islandsDriftGroup;
    [SerializeField] private Transform farBackdropGroup;

    [Header("Nautical Parallax")]
    [Tooltip("Slow parallax factor for distant Qeshm / Kish / Hormuz islands so they glide majestically past across a 65s voyage.")]
    [SerializeField] private float islandParallaxFactor = 0.22f;

    [Tooltip("Ultra-slow parallax factor for the distant Hormozgan/Zagros coastal mountain range on the horizon.")]
    [SerializeField] private float backdropParallaxFactor = 0.04f;

    [Tooltip("Matches heading rotation of the curved strait so distant islands rotate rigidly as your vessel sweeps through turns.")]
    [SerializeField] private float headingRotationScale = 1.0f;

    private Vector3 initialIslandsLocalPos;
    private Vector3 initialBackdropLocalPos;
    private float seaLevelY = -3f;

    private void Awake()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        seaLevelY = SeaWaveField.SeaLevel;

        if (islandsDriftGroup != null)
            initialIslandsLocalPos = islandsDriftGroup.localPosition;
        if (farBackdropGroup != null)
            initialBackdropLocalPos = farBackdropGroup.localPosition;
    }

    private void LateUpdate()
    {
        float originZ = player != null ? player.position.z : -174.4f;
        transform.position = new Vector3(0f, seaLevelY, originZ);

        float travel = 0f;
        float headingDeg = 0f;

        if (SeaWorldCurvatureController.Instance != null)
        {
            travel = SeaWorldCurvatureController.Instance.TravelDistance;
            headingDeg = SeaWorldCurvatureController.Instance.CurrentHeadingDeg;
        }

        // Rotate horizon rigidly opposite to vessel tangent heading so Qeshm/Hormuz/Kish never warp
        transform.rotation = Quaternion.Euler(0f, -headingDeg * headingRotationScale, 0f);

        if (islandsDriftGroup != null)
        {
            Vector3 p = initialIslandsLocalPos;
            p.z -= travel * islandParallaxFactor;
            islandsDriftGroup.localPosition = p;
        }

        if (farBackdropGroup != null)
        {
            Vector3 p = initialBackdropLocalPos;
            p.z -= travel * backdropParallaxFactor;
            farBackdropGroup.localPosition = p;
        }
    }
}
