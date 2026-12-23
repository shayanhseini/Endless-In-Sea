using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 100% URP-native, WebGL-safe naval sea-mine detonation VFX.
/// Renders a multi-layered maritime mine blast (incandescent flash sphere, expanding sea-surface
/// shockwave ring, blazing fireball burst, towering white seawater geyser column, billowing black
/// cordite smoke plume, and streaking burning shrapnel) using unscaled time so the explosion
/// erupts dramatically even during the brief kinetic hit-stop / slow-motion impact beat.
/// </summary>
public class SeaMineExplosionVFX : MonoBehaviour
{
    private static SeaMineExplosionVFX instance;

    private Material fireAdditiveMat;
    private Material smokeAlphaMat;
    private Material sprayAlphaMat;
    private Material shockwaveAdditiveMat;
    private Material flashCoreMat;
    private Material shieldCyanAdditiveMat;

    private Texture2D radialGlowTex;
    private Texture2D smokePuffTex;
    private Texture2D sprayDropTex;
    private Texture2D shockRingTex;
    private Mesh quadMesh;

    public static void SpawnMineDetonation(Vector3 impactWorldPos, bool shieldAbsorbed = false)
    {
        EnsureInstance().SpawnInternal(impactWorldPos, shieldAbsorbed);
    }

    private static SeaMineExplosionVFX EnsureInstance()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("SeaMineExplosionVFX_Pool");
        instance = go.AddComponent<SeaMineExplosionVFX>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        EnsureAssets();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (fireAdditiveMat != null) Destroy(fireAdditiveMat);
        if (smokeAlphaMat != null) Destroy(smokeAlphaMat);
        if (sprayAlphaMat != null) Destroy(sprayAlphaMat);
        if (shockwaveAdditiveMat != null) Destroy(shockwaveAdditiveMat);
        if (flashCoreMat != null) Destroy(flashCoreMat);
        if (shieldCyanAdditiveMat != null) Destroy(shieldCyanAdditiveMat);

        if (radialGlowTex != null) Destroy(radialGlowTex);
        if (smokePuffTex != null) Destroy(smokePuffTex);
        if (sprayDropTex != null) Destroy(sprayDropTex);
        if (shockRingTex != null) Destroy(shockRingTex);
        if (quadMesh != null) Destroy(quadMesh);
    }

    private void SpawnInternal(Vector3 impactWorldPos, bool shieldAbsorbed)
    {
        EnsureAssets();

        float seaY = SeaWaveField.SeaLevel;
        Vector3 surfacePos = new Vector3(impactWorldPos.x, Mathf.Max(seaY + 0.35f, impactWorldPos.y), impactWorldPos.z);

        GameObject root = new GameObject(shieldAbsorbed ? "MineShieldDeflectBlast" : "SeaMineDetonationBlast");
        root.transform.position = surfacePos;

        float scale = shieldAbsorbed ? 0.72f : 1.18f;

        // 1. Blinding Core Flash Sphere (fast unscaled bloom & fade)
        StartCoroutine(AnimateCoreFlash(root.transform, shieldAbsorbed, scale));

        // 2. Expanding Sea-Surface Shockwave Ring right above waterline
        StartCoroutine(AnimateShockwaveRing(new Vector3(surfacePos.x, seaY + 0.28f, surfacePos.z), shieldAbsorbed, scale));

        // 3. Blazing Orange-Gold Fireball Burst
        SpawnFireballBurst(root.transform, scale, shieldAbsorbed ? 22 : 46);

        // 4. Towering White Naval Seawater Geyser Column (classic sea-mine water spout!)
        SpawnWaterGeyserPlume(root.transform, new Vector3(0f, seaY + 0.15f - surfacePos.y, 0f), scale, shieldAbsorbed ? 30 : 58);

        // 5. Billowing Dark Cordite & Oil Smoke Plume
        SpawnSmokeColumn(root.transform, scale, shieldAbsorbed ? 14 : 34);

        // 6. Hot Streaking Shrapnel & Sparks (plus electric cyan sparks when Shield absorbs the mine)
        SpawnBurningSparks(root.transform, scale, shieldAbsorbed ? 24 : 52, cyanShieldSparks: false);
        if (shieldAbsorbed)
            SpawnBurningSparks(root.transform, scale * 1.1f, 34, cyanShieldSparks: true);

        StartCoroutine(DestroyAfterUnscaled(root, 3.4f));
    }

    private IEnumerator AnimateCoreFlash(Transform parent, bool shieldAbsorbed, float scale)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "DetonationCoreFlash";
        Collider c = orb.GetComponent<Collider>();
        if (c != null) Destroy(c);
        orb.transform.SetParent(parent, false);
        orb.transform.localPosition = new Vector3(0f, 0.45f, 0f);

        Material mat = new Material(flashCoreMat);
        Color startCol = shieldAbsorbed
            ? new Color(0.68f, 0.96f, 1.0f, 0.98f)
            : new Color(1.0f, 0.97f, 0.76f, 1.0f);
        Color endCol = shieldAbsorbed
            ? new Color(0.14f, 0.72f, 1.0f, 0.0f)
            : new Color(1.0f, 0.36f, 0.04f, 0.0f);

        MeshRenderer mr = orb.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        float dur = shieldAbsorbed ? 0.22f : 0.30f;
        float elapsed = 0f;
        while (elapsed < dur && orb != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float easeOut = 1f - (1f - t) * (1f - t);
            float radius = Mathf.Lerp(0.85f, 6.4f * scale, easeOut);
            orb.transform.localScale = Vector3.one * radius;

            Color cur = Color.Lerp(startCol, endCol, t * t);
            cur.a = Mathf.Pow(1f - t, 1.4f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cur);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", cur);
            yield return null;
        }

        if (orb != null) Destroy(orb);
        if (mat != null) Destroy(mat);
    }

    private IEnumerator AnimateShockwaveRing(Vector3 worldPos, bool shieldAbsorbed, float scale)
    {
        GameObject ring = new GameObject("WaterShockwaveRing");
        ring.transform.position = worldPos;
        ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        ring.AddComponent<MeshFilter>().sharedMesh = quadMesh;
        Material mat = new Material(shockwaveAdditiveMat);
        MeshRenderer mr = ring.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Color startCol = shieldAbsorbed
            ? new Color(0.32f, 0.92f, 1.0f, 0.95f)
            : new Color(1.0f, 0.88f, 0.56f, 0.95f);
        Color endCol = shieldAbsorbed
            ? new Color(0.18f, 0.65f, 1.0f, 0.0f)
            : new Color(0.95f, 0.97f, 1.0f, 0.0f);

        float dur = shieldAbsorbed ? 0.42f : 0.62f;
        float elapsed = 0f;
        while (elapsed < dur && ring != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float easeOut = 1f - Mathf.Pow(1f - t, 2.4f);
            float size = Mathf.Lerp(2.0f, 19.5f * scale, easeOut);
            ring.transform.localScale = new Vector3(size, size, 1f);

            Color cur = Color.Lerp(startCol, endCol, t);
            cur.a = Mathf.Pow(1f - t, 1.25f) * 0.92f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cur);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", cur);
            yield return null;
        }

        if (ring != null) Destroy(ring);
        if (mat != null) Destroy(mat);
    }

    private void SpawnFireballBurst(Transform parent, float scale, int count)
    {
        GameObject go = new GameObject("MineFireball");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f * scale, 12.5f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(2.4f * scale, 5.2f * scale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.96f, 0.68f, 1.0f),
            new Color(1.0f, 0.40f, 0.05f, 0.96f));
        main.gravityModifier = -0.28f;
        main.maxParticles = count + 8;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 1.05f * scale;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.42f), new Keyframe(0.24f, 1.38f), new Keyframe(1f, 0.30f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.80f), 0.00f),
                new GradientColorKey(new Color(1.0f, 0.56f, 0.08f), 0.32f),
                new GradientColorKey(new Color(0.84f, 0.14f, 0.02f), 0.72f),
                new GradientColorKey(new Color(0.24f, 0.06f, 0.02f), 1.00f),
            },
            new[]
            {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(0.92f, 0.42f),
                new GradientAlphaKey(0.0f, 1.0f),
            });
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = fireAdditiveMat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private void SpawnWaterGeyserPlume(Transform parent, Vector3 localOffset, float scale, int count)
    {
        GameObject go = new GameObject("MineSeawaterGeyser");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localOffset;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Aim cone straight skyward (+Y)

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(10.5f * scale, 22.0f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f * scale, 3.6f * scale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 0.98f, 1.0f, 0.90f),
            new Color(0.76f, 0.89f, 0.96f, 0.80f));
        main.gravityModifier = 1.65f; // Classic heavy seawater column arcing back into the sea!
        main.maxParticles = count + 8;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0.02f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 1.15f * scale;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.50f), new Keyframe(0.35f, 1.45f), new Keyframe(1f, 2.25f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.94f), 0f),
                new GradientColorKey(new Color(0.88f, 0.95f, 0.99f), 0.45f),
                new GradientColorKey(new Color(0.78f, 0.88f, 0.94f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(0.92f, 0f),
                new GradientAlphaKey(0.68f, 0.55f),
                new GradientAlphaKey(0.0f, 1f),
            });
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = sprayAlphaMat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private void SpawnSmokeColumn(Transform parent, float scale, int count)
    {
        GameObject go = new GameObject("MineCorditeSmoke");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.45f, 2.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f * scale, 7.6f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f * scale, 4.9f * scale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.26f, 0.22f, 0.20f, 0.86f),
            new Color(0.11f, 0.10f, 0.11f, 0.82f));
        main.gravityModifier = -0.34f; // Buoyant rising blast cloud
        main.maxParticles = count + 8;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0.04f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 1.45f * scale;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.40f, 1.55f), new Keyframe(1f, 2.50f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.62f, 0.28f, 0.10f), 0.0f),
                new GradientColorKey(new Color(0.18f, 0.16f, 0.16f), 0.28f),
                new GradientColorKey(new Color(0.28f, 0.28f, 0.30f), 1.0f),
            },
            new[]
            {
                new GradientAlphaKey(0.88f, 0.0f),
                new GradientAlphaKey(0.65f, 0.58f),
                new GradientAlphaKey(0.0f, 1.0f),
            });
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = smokeAlphaMat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private void SpawnBurningSparks(Transform parent, float scale, int count, bool cyanShieldSparks)
    {
        GameObject go = new GameObject(cyanShieldSparks ? "ShieldDeflectSparks" : "MineShrapnelSparks");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.5f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(11f * scale, 25f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.56f);
        main.startColor = cyanShieldSparks
            ? new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.98f, 1.0f, 1f), new Color(0.16f, 0.68f, 1.0f, 1f))
            : new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.95f, 0.55f, 1f), new Color(1.0f, 0.42f, 0.06f, 1f));
        main.gravityModifier = cyanShieldSparks ? 0.65f : 1.55f;
        main.maxParticles = count + 8;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.75f * scale;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = cyanShieldSparks ? shieldCyanAdditiveMat : fireAdditiveMat;
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.lengthScale = 3.1f;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    private static IEnumerator DestroyAfterUnscaled(GameObject target, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (target != null)
            Destroy(target);
    }

    private void EnsureAssets()
    {
        if (fireAdditiveMat != null) return;

        Shader partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (partShader == null) partShader = Shader.Find("Particles/Standard Unlit");
        if (partShader == null) partShader = Shader.Find("Sprites/Default");

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = partShader;

        radialGlowTex = CreateRadialGlowTexture(64, 2.0f);
        smokePuffTex = CreateCloudPuffTexture(64, seedOffset: 4.2f);
        sprayDropTex = CreateCloudPuffTexture(64, seedOffset: 17.6f);
        shockRingTex = CreateShockRingTexture(128);
        quadMesh = CreateUnitQuadMesh();

        fireAdditiveMat = CreateVfxMat(partShader, "PG_MineFireAdditive", radialGlowTex, Color.white, additive: true, queue: 3150);
        shieldCyanAdditiveMat = CreateVfxMat(partShader, "PG_MineShieldCyan", radialGlowTex, Color.white, additive: true, queue: 3160);
        smokeAlphaMat = CreateVfxMat(partShader, "PG_MineSmokeAlpha", smokePuffTex, Color.white, additive: false, queue: 3030);
        sprayAlphaMat = CreateVfxMat(partShader, "PG_MineWaterSpray", sprayDropTex, Color.white, additive: false, queue: 3060);
        shockwaveAdditiveMat = CreateVfxMat(unlitShader, "PG_MineShockRing", shockRingTex, Color.white, additive: true, queue: 3140);
        flashCoreMat = CreateVfxMat(unlitShader, "PG_MineFlashCore", null, Color.white, additive: true, queue: 3180);
    }

    private static Material CreateVfxMat(Shader shader, string name, Texture2D tex, Color col, bool additive, int queue)
    {
        Material mat = new Material(shader) { name = name };
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = queue;
        return mat;
    }

    private static Mesh CreateUnitQuadMesh()
    {
        Mesh m = new Mesh { name = "MineShockwaveQuad" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
        };
        m.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
        };
        m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Texture2D CreateRadialGlowTexture(int size, float sharpness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - d, sharpness);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateCloudPuffTexture(int size, float seedOffset)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float n = Mathf.PerlinNoise(x * 0.14f + seedOffset, y * 0.14f + seedOffset * 1.7f);
                float edge = Mathf.Clamp01(1f - d + (n - 0.44f) * 0.36f);
                float a = edge * edge * (3f - 2f * edge);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateShockRingTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                // Crisp outer shock ring peaking at r = 0.78 with soft inner wake fade
                float band = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.12f, 2f));
                float outerClip = Mathf.Clamp01((1.0f - r) * 8f);
                float a = Mathf.Clamp01(band * outerClip);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
