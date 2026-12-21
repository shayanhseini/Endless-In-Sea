using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Keeps the iconic distant Persian Gulf & Strait of Hormuz horizon landmarks
/// (Qeshm, Kish, Hormuz, Larak/Hengam islands, Hormozgan mountain backdrop, distant tankers,
/// blinking lighthouse beacons, soaring seagulls, and a distant patrolling naval helicopter)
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

    private struct SeagullUnit
    {
        public Transform root;
        public Transform leftWing;
        public Transform rightWing;
        public Vector3 orbitCenter;
        public float radiusX;
        public float radiusZ;
        public float orbitSpeed;
        public float phase;
        public float flapSpeed;
        public float bobAmp;
    }

    private struct LighthouseBeaconUnit
    {
        public Transform orb;
        public Material mat;
        public float phaseOffset;
        public Color baseColor;
        public float baseScale;
    }

    private Vector3 initialIslandsLocalPos;
    private Vector3 initialBackdropLocalPos;
    private float seaLevelY = -3f;
    private Material horizonWaterMat;

    private readonly List<Material> runtimeMaterials = new List<Material>();
    private readonly List<LighthouseBeaconUnit> lighthouseBeacons = new List<LighthouseBeaconUnit>();
    private readonly List<SeagullUnit> seagulls = new List<SeagullUnit>();
    private Transform patrolHeliRoot;
    private Transform patrolHeliRotor;
    private float patrolHeliPhase;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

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

        EnsureInfiniteOceanHorizon();
        ExtendCameraFarView();
        SpawnLivingPersianGulfAtmosphere();
    }

    private void OnDestroy()
    {
        if (horizonWaterMat != null)
            Destroy(horizonWaterMat);

        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
                Destroy(runtimeMaterials[i]);
        }
        runtimeMaterials.Clear();
    }

    /// <summary>
    /// Creates a seamless 4800m x 3200m ocean skirt anchored to the horizon root at y = -0.44m
    /// (strictly below near wave troughs so it NEVER z-fights, while extending the Persian Gulf ocean
    /// uninterrupted far beyond the Final Naval Carrier all the way to the sky horizon!).
    /// </summary>
    private void EnsureInfiniteOceanHorizon()
    {
        if (transform.Find("InfiniteHorizonOceanSkirt") != null)
            return;

        // Grab the active Persian Gulf ocean material from any WaterSurface in the scene
        Material sourceWaterMat = null;
        SeaSurfaceScroller scroller = FindFirstObjectByType<SeaSurfaceScroller>(FindObjectsInactive.Include);
        if (scroller != null)
        {
            Renderer sr = scroller.GetComponent<Renderer>();
            if (sr != null) sourceWaterMat = sr.sharedMaterial;
        }
        if (sourceWaterMat == null)
        {
            Shader s = Shader.Find("EndlessInSea/URP Curved Persian Gulf Water");
            if (s != null) sourceWaterMat = new Material(s);
        }
        if (sourceWaterMat == null) return;

        horizonWaterMat = new Material(sourceWaterMat);
        horizonWaterMat.name = "PG_InfiniteHorizonWater_Runtime";
        horizonWaterMat.SetFloat("_CurvatureScale", 0f);
        horizonWaterMat.SetFloat("_WaveSwellScale", 0f);
        horizonWaterMat.SetFloat("_WakeEnabled", 0f);
        horizonWaterMat.SetFloat("_LaneHaloEnabled", 0f);

        GameObject skirt = GameObject.CreatePrimitive(PrimitiveType.Plane);
        skirt.name = "InfiniteHorizonOceanSkirt";
        skirt.transform.SetParent(transform, false);
        // Plane default size is 10x10 -> scale (480, 1, 320) = 4800m wide x 3200m deep, centered 1100m ahead (-500..+2700m)
        skirt.transform.localPosition = new Vector3(0f, -0.44f, 1100f);
        skirt.transform.localRotation = Quaternion.identity;
        skirt.transform.localScale = new Vector3(480f, 1f, 320f);

        Collider col = skirt.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = skirt.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = horizonWaterMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }

    /// <summary>
    /// Ensures the camera far clip plane and linear horizon haze stretch far enough so the distant sea
    /// merges smoothly into the sunlit horizon sky instead of cutting off sharply behind the target ship.
    /// </summary>
    private void ExtendCameraFarView()
    {
        const float targetFar = 2800f;
        Camera cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            if (cam.farClipPlane < targetFar)
                cam.farClipPlane = targetFar;

            // Also update CameraDistanceCulling if attached on the camera
            MonoBehaviour[] comps = cam.GetComponents<MonoBehaviour>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i].GetType().Name == "CameraDistanceCulling")
                {
                    var field = comps[i].GetType().GetField("renderDistance",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (field != null && field.FieldType == typeof(float))
                    {
                        float cur = (float)field.GetValue(comps[i]);
                        if (cur < targetFar)
                        {
                            field.SetValue(comps[i], targetFar);
                            // Re-apply camera culling distances immediately
                            float[] dists = new float[32];
                            for (int l = 0; l < 32; l++) dists[l] = targetFar;
                            cam.layerCullDistances = dists;
                        }
                    }
                }
            }
        }

        // Smooth Persian Gulf sunlit horizon haze (far beyond the carrier, blending sea cleanly into sky!)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.81f, 0.92f, 1f);
        RenderSettings.fogStartDistance = 260f;
        RenderSettings.fogEndDistance = 1850f;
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

        AnimateLivingPersianGulfAtmosphere();
    }

    // =========================================================================
    // Living Persian Gulf Atmosphere: Lighthouse Beacons, Seagulls, Patrol Heli
    // =========================================================================

    private void SpawnLivingPersianGulfAtmosphere()
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");

        // 1. Rhythmic Blinking Maritime Beacons on distant Kish & Hormuz Lighthouses
        Transform beaconParent = islandsDriftGroup != null ? islandsDriftGroup : transform;
        int foundLighthouses = 0;
        if (islandsDriftGroup != null)
        {
            Transform[] children = islandsDriftGroup.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform ch = children[i];
                if (ch == null) continue;
                string n = ch.name;
                if (n.IndexOf("Lighthouse", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Beacon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Renderer r = ch.GetComponentInChildren<Renderer>();
                    Vector3 topLocal = ch.localPosition + Vector3.up * 8.5f;
                    if (r != null)
                        topLocal = ch.parent.InverseTransformPoint(new Vector3(r.bounds.center.x, r.bounds.max.y + 0.8f, r.bounds.center.z));
                    CreateLighthouseBeacon(ch.parent, topLocal, unlit, foundLighthouses * 1.85f,
                        foundLighthouses % 2 == 0 ? new Color(1.0f, 0.84f, 0.34f, 1f) : new Color(1.0f, 0.36f, 0.24f, 1f), 2.8f);
                    foundLighthouses++;
                }
            }
        }

        // If no named lighthouse transforms were found, place two tasteful strait headland beacons
        if (foundLighthouses == 0)
        {
            CreateLighthouseBeacon(beaconParent, new Vector3(-135f, 19f, 240f), unlit, 0f, new Color(1.0f, 0.84f, 0.34f, 1f), 3.0f);
            CreateLighthouseBeacon(beaconParent, new Vector3(152f, 22f, 330f), unlit, 1.9f, new Color(1.0f, 0.36f, 0.24f, 1f), 3.2f);
        }

        // 2. Small Flock of 5 Graceful High-Soaring White Persian Gulf Seagulls (y = 26..40m)
        Material gullMat = CreateRuntimeUnlitMat(unlit, new Color(0.96f, 0.98f, 1.0f, 1f));
        GameObject flockRoot = new GameObject("PersianGulfSeagullFlock");
        flockRoot.transform.SetParent(transform, false);

        Vector3[] centers =
        {
            new Vector3(-34f, 29f, 125f),
            new Vector3(-22f, 33f, 148f),
            new Vector3(28f, 31f, 140f),
            new Vector3(44f, 37f, 175f),
            new Vector3(6f, 39f, 195f)
        };

        for (int i = 0; i < centers.Length; i++)
        {
            GameObject gullObj = new GameObject("Seagull_" + i);
            gullObj.transform.SetParent(flockRoot.transform, false);

            Transform lw = CreateGullWing(gullObj.transform, "LeftWing", -1f, gullMat);
            Transform rw = CreateGullWing(gullObj.transform, "RightWing", 1f, gullMat);

            seagulls.Add(new SeagullUnit
            {
                root = gullObj.transform,
                leftWing = lw,
                rightWing = rw,
                orbitCenter = centers[i],
                radiusX = 24f + i * 7f,
                radiusZ = 18f + (i % 3) * 8f,
                orbitSpeed = (i % 2 == 0 ? 1f : -1f) * (0.28f + i * 0.045f),
                phase = i * 1.25f,
                flapSpeed = 4.2f + (i % 3) * 0.65f,
                bobAmp = 1.1f + (i % 2) * 0.6f
            });
        }

        // 3. Distant Coastal Patrol Naval Helicopter gliding across the far Hormozgan sky
        Material heliBodyMat = CreateRuntimeUnlitMat(unlit, new Color(0.18f, 0.24f, 0.30f, 1f));
        Material heliRotorMat = CreateRuntimeUnlitMat(unlit, new Color(0.32f, 0.40f, 0.48f, 0.72f));

        GameObject heliObj = new GameObject("DistantNavalPatrolHeli");
        heliObj.transform.SetParent(transform, false);
        heliObj.transform.localScale = Vector3.one * 2.1f;
        patrolHeliRoot = heliObj.transform;
        patrolHeliPhase = 0.25f;

        CreateCleanPart(patrolHeliRoot, "Fuselage", PrimitiveType.Cube, Vector3.zero, new Vector3(1.1f, 0.9f, 3.2f), heliBodyMat);
        CreateCleanPart(patrolHeliRoot, "TailBoom", PrimitiveType.Cube, new Vector3(0f, 0.25f, -2.8f), new Vector3(0.32f, 0.35f, 3.0f), heliBodyMat);
        CreateCleanPart(patrolHeliRoot, "TailFin", PrimitiveType.Cube, new Vector3(0f, 0.75f, -4.1f), new Vector3(0.18f, 1.1f, 0.65f), heliBodyMat);

        GameObject rotorPivot = new GameObject("MainRotorPivot");
        rotorPivot.transform.SetParent(patrolHeliRoot, false);
        rotorPivot.transform.localPosition = new Vector3(0f, 0.72f, 0.2f);
        patrolHeliRotor = rotorPivot.transform;
        CreateCleanPart(patrolHeliRotor, "BladeA", PrimitiveType.Cube, Vector3.zero, new Vector3(5.6f, 0.06f, 0.28f), heliRotorMat);
        CreateCleanPart(patrolHeliRotor, "BladeB", PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.06f, 5.6f), heliRotorMat);
    }

    private void AnimateLivingPersianGulfAtmosphere()
    {
        float t = Time.time;

        // 1. Maritime double-flash lighthouse beacons
        for (int i = 0; i < lighthouseBeacons.Count; i++)
        {
            LighthouseBeaconUnit b = lighthouseBeacons[i];
            if (b.orb == null || b.mat == null) continue;
            float cycle = Mathf.Repeat(t * 0.45f + b.phaseOffset, 1f);
            // Authentic maritime double-blink pattern: quick flash at 0.08 and 0.24, dark rest of cycle
            float f1 = Mathf.Exp(-Mathf.Pow((cycle - 0.10f) / 0.035f, 2f));
            float f2 = Mathf.Exp(-Mathf.Pow((cycle - 0.24f) / 0.035f, 2f));
            float glow = Mathf.Clamp01(0.15f + (f1 + f2) * 0.95f);

            Color c = b.baseColor * Mathf.Lerp(0.35f, 1.35f, glow);
            c.a = 1f;
            if (b.mat.HasProperty(BaseColorId)) b.mat.SetColor(BaseColorId, c);
            if (b.mat.HasProperty(ColorId)) b.mat.SetColor(ColorId, c);
            b.orb.localScale = Vector3.one * (b.baseScale * Mathf.Lerp(0.65f, 1.45f, glow));
        }

        // 2. Soaring white seagulls
        for (int i = 0; i < seagulls.Count; i++)
        {
            SeagullUnit g = seagulls[i];
            if (g.root == null) continue;

            float ang = t * g.orbitSpeed + g.phase;
            float x = g.orbitCenter.x + Mathf.Cos(ang) * g.radiusX;
            float z = g.orbitCenter.z + Mathf.Sin(ang) * g.radiusZ;
            float y = g.orbitCenter.y + Mathf.Sin(t * 1.1f + g.phase) * g.bobAmp;
            g.root.localPosition = new Vector3(x, y, z);

            float dx = -Mathf.Sin(ang) * g.radiusX * g.orbitSpeed;
            float dz = Mathf.Cos(ang) * g.radiusZ * g.orbitSpeed;
            if (dx * dx + dz * dz > 0.001f)
            {
                float yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                float bank = Mathf.Clamp(-g.orbitSpeed * 28f, -18f, 18f);
                g.root.localRotation = Quaternion.Euler(0f, yaw, bank);
            }

            // Alternate gentle flaps and calm soaring glides
            float glideFactor = Mathf.Clamp01(Mathf.Sin(t * 0.65f + g.phase * 1.7f) + 0.35f);
            float flap = Mathf.Sin(t * g.flapSpeed + g.phase) * 26f * glideFactor + 6f;
            if (g.leftWing != null) g.leftWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
            if (g.rightWing != null) g.rightWing.localRotation = Quaternion.Euler(0f, 0f, flap);
        }

        // 3. Distant patrolling naval helicopter gliding across Hormozgan sky
        if (patrolHeliRoot != null)
        {
            float heliU = Mathf.Sin(t * 0.055f + patrolHeliPhase);
            float heliVel = Mathf.Cos(t * 0.055f + patrolHeliPhase);
            float hx = heliU * 235f;
            float hy = 52f + Mathf.Sin(t * 0.45f) * 2.5f;
            float hz = 380f;
            patrolHeliRoot.localPosition = new Vector3(hx, hy, hz);
            float dirYaw = heliVel >= 0f ? 90f : -90f;
            patrolHeliRoot.localRotation = Quaternion.Euler(4f, dirYaw, 0f);

            if (patrolHeliRotor != null)
                patrolHeliRotor.Rotate(0f, 920f * Time.deltaTime, 0f, Space.Self);
        }
    }

    private void CreateLighthouseBeacon(Transform parent, Vector3 localPos, Shader unlit, float phaseOffset, Color col, float scale)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "LighthouseBeaconGlow";
        orb.transform.SetParent(parent, false);
        orb.transform.localPosition = localPos;
        orb.transform.localScale = Vector3.one * scale;
        Collider c = orb.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Material mat = CreateRuntimeUnlitMat(unlit, col);
        Renderer r = orb.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        lighthouseBeacons.Add(new LighthouseBeaconUnit
        {
            orb = orb.transform,
            mat = mat,
            phaseOffset = phaseOffset,
            baseColor = col,
            baseScale = scale
        });
    }

    private static Transform CreateGullWing(Transform parent, string name, float sideSign, Material mat)
    {
        GameObject pivot = new GameObject(name + "_Pivot");
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = Vector3.zero;

        CreateCleanPart(pivot.transform, name + "_Mesh", PrimitiveType.Cube,
            new Vector3(sideSign * 0.65f, 0f, 0f), new Vector3(1.30f, 0.07f, 0.36f), mat);
        return pivot.transform;
    }

    private static void CreateCleanPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

    private Material CreateRuntimeUnlitMat(Shader shader, Color col)
    {
        Material m = new Material(shader);
        if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, col);
        if (m.HasProperty(ColorId)) m.SetColor(ColorId, col);
        runtimeMaterials.Add(m);
        return m;
    }
}
