using UnityEngine;

/// <summary>
/// Scene-wired catalog of real Unity Particle Pack prefabs (Fire, Explosions, Smoke, Rock/Metal Impacts)
/// so burnt/charred obstacles, destroyed enemy warships, wrecked player boats, missiles, and island scrapes
/// always spawn authentic URP-compatible Particle Pack effects (never stripped in WebGL builds).
/// </summary>
public class SeaVfxCatalog : MonoBehaviour
{
    public static SeaVfxCatalog Instance { get; private set; }

    [Header("Unity Particle Pack — Fire & Explosion Prefabs")]
    [SerializeField] private GameObject smallExplosionPrefab;
    [SerializeField] private GameObject bigExplosionPrefab;
    [SerializeField] private GameObject mediumFlamesPrefab;
    [SerializeField] private GameObject largeFlamesPrefab;
    [SerializeField] private GameObject smokeEffectPrefab;

    [Header("Unity Particle Pack — Non-Lethal Impact Prefabs")]
    [SerializeField] private GameObject metalImpactsPrefab;
    [SerializeField] private GameObject stoneImpactsPrefab;

    public static SeaVfxCatalog EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<SeaVfxCatalog>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static GameObject SpawnExplosion(Vector3 worldPos, bool big, float scale = 1f, Transform parent = null)
    {
        SeaVfxCatalog cat = EnsureInstance();
        if (cat == null) return null;
        GameObject prefab = big ? cat.bigExplosionPrefab : cat.smallExplosionPrefab;
        if (prefab == null) prefab = cat.smallExplosionPrefab != null ? cat.smallExplosionPrefab : cat.bigExplosionPrefab;
        return SpawnOneShotInternal(prefab, worldPos, Quaternion.identity, scale, big ? 4.5f : 3.2f, parent);
    }

    public static GameObject SpawnScrapeImpact(Vector3 worldPos, Vector3 normalDir, bool isRock)
    {
        SeaVfxCatalog cat = EnsureInstance();
        if (cat == null) return null;
        GameObject prefab = isRock ? cat.stoneImpactsPrefab : cat.metalImpactsPrefab;
        if (prefab == null) prefab = cat.metalImpactsPrefab != null ? cat.metalImpactsPrefab : cat.stoneImpactsPrefab;
        Quaternion rot = normalDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normalDir.normalized, Vector3.up) : Quaternion.identity;
        return SpawnOneShotInternal(prefab, worldPos, rot, isRock ? 1.25f : 1.05f, 2.2f, null);
    }

    public static GameObject AttachPersistentFlames(Transform parent, Vector3 localOffset, bool large, float scale = 1f)
    {
        SeaVfxCatalog cat = EnsureInstance();
        if (cat == null || parent == null) return null;
        GameObject prefab = large ? cat.largeFlamesPrefab : cat.mediumFlamesPrefab;
        if (prefab == null) prefab = cat.mediumFlamesPrefab != null ? cat.mediumFlamesPrefab : cat.largeFlamesPrefab;
        if (prefab == null) return null;

        GameObject fx = Instantiate(prefab, parent);
        fx.transform.localPosition = localOffset;
        fx.transform.localRotation = Quaternion.identity;
        fx.transform.localScale = Vector3.one * Mathf.Max(0.15f, scale);
        ConfigureLoopingParticles(fx, loop: true);
        return fx;
    }

    public static GameObject AttachPersistentSmoke(Transform parent, Vector3 localOffset, float scale = 1f)
    {
        SeaVfxCatalog cat = EnsureInstance();
        if (cat == null || parent == null || cat.smokeEffectPrefab == null) return null;

        GameObject fx = Instantiate(cat.smokeEffectPrefab, parent);
        fx.transform.localPosition = localOffset;
        fx.transform.localRotation = Quaternion.identity;
        fx.transform.localScale = Vector3.one * Mathf.Max(0.15f, scale);
        ConfigureLoopingParticles(fx, loop: true);
        return fx;
    }

    private static GameObject SpawnOneShotInternal(GameObject prefab, Vector3 worldPos, Quaternion rot, float scale, float destroyDelay, Transform parent)
    {
        if (prefab == null) return null;
        GameObject fx = parent != null ? Instantiate(prefab, worldPos, rot, parent) : Instantiate(prefab, worldPos, rot);
        fx.transform.localScale = Vector3.one * Mathf.Max(0.15f, scale);
        PlayAllParticleSystems(fx);
        Destroy(fx, destroyDelay);
        return fx;
    }

    private static void ConfigureLoopingParticles(GameObject root, bool loop)
    {
        if (root == null) return;
        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null) continue;
            var main = systems[i].main;
            main.loop = loop;
            main.playOnAwake = true;
            // Ensure smoke/fire stays anchored to the moving sea chunk cleanly in Local or World space
            systems[i].Play(true);
        }

        // Disable any extra point lights inside ParticlePack prefabs to avoid WebGL per-object light limits
        Light[] lights = root.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) lights[i].enabled = false;
        }
    }

    private static void PlayAllParticleSystems(GameObject root)
    {
        if (root == null) return;
        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] != null) systems[i].Play(true);
        }
        // Keep explosion light brief or off on WebGL for smooth framerate
        Light[] lights = root.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null) lights[i].enabled = false;
        }
    }
}
