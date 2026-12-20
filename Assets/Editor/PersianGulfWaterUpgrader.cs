using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates high-resolution seamless 512x512 procedural Persian Gulf ocean wave normal
/// (linear RG slopes) and cellular seafoam-lace + height maps, and applies them with
/// realistic Persian Gulf turquoise/SSS/Fresnel/glitter settings to SeaSurface_Gray.mat.
/// </summary>
public static class PersianGulfWaterUpgrader
{
    private const string TexFolder = "Assets/PersianGulf/Textures";
    private const string NormalTexPath = "Assets/PersianGulf/Textures/PG_OceanNormal.png";
    private const string FoamTexPath = "Assets/PersianGulf/Textures/PG_OceanFoamHeight.png";
    private const string WaterMatPath = "Assets/GreyscaleSea/Materials/SeaSurface_Gray.mat";
    private const string WaterShaderName = "EndlessInSea/URP Curved Persian Gulf Water";

    [MenuItem("Tools/Endless In Sea/Upgrade Persian Gulf Ocean Water")]
    public static void UpgradeOceanWater()
    {
        EnsureFolder("Assets", "PersianGulf");
        EnsureFolder("Assets/PersianGulf", "Textures");

        GenerateSeamlessOceanTextures(512);
        ApplyToWaterMaterial();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PersianGulfWater] Upgraded Persian Gulf ocean water with 512x512 dual-layer normal map, cellular foam lace, SSS, and live V-wake!");
    }

    private static void EnsureFolder(string parent, string name)
    {
        string full = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static void GenerateSeamlessOceanTextures(int size)
    {
        float[,] height = new float[size, size];
        float[,] foam = new float[size, size];

        // 1. Generate 5-octave periodic ocean wave heightfield with Gerstner-sharp wave ridges
        int[] periods = { 4, 8, 16, 32, 64 };
        float[] weights = { 0.42f, 0.28f, 0.16f, 0.09f, 0.05f };
        int[] seeds = { 101, 211, 307, 409, 521 };

        // Precompute periodic Worley cell sites (16x16 grid = crisp realistic foam bubbles!)
        const int worleyGrid = 18;
        Vector2[,] sites = new Vector2[worleyGrid, worleyGrid];
        for (int gy = 0; gy < worleyGrid; gy++)
        {
            for (int gx = 0; gx < worleyGrid; gx++)
            {
                float rx = Hash2D(gx, gy, 733);
                float ry = Hash2D(gx, gy, 919);
                sites[gx, gy] = new Vector2(gx + 0.12f + rx * 0.76f, gy + 0.12f + ry * 0.76f);
            }
        }

        // Secondary finer Worley grid for delicate sea-spray web lace
        const int worleyGridFine = 36;
        Vector2[,] sitesFine = new Vector2[worleyGridFine, worleyGridFine];
        for (int gy = 0; gy < worleyGridFine; gy++)
        {
            for (int gx = 0; gx < worleyGridFine; gx++)
            {
                float rx = Hash2D(gx, gy, 1301);
                float ry = Hash2D(gx, gy, 1607);
                sitesFine[gx, gy] = new Vector2(gx + 0.12f + rx * 0.76f, gy + 0.12f + ry * 0.76f);
            }
        }

        float minH = float.MaxValue;
        float maxH = float.MinValue;

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                float hSum = 0f;
                for (int o = 0; o < periods.Length; o++)
                {
                    int p = periods[o];
                    float n = PeriodicValueNoise(u * p, v * p, p, seeds[o]);
                    // Blend smooth ocean swell with trochoidal sharpened wave crests
                    float ridged = 1f - Mathf.Abs(n * 2f - 1f);
                    float wave = Mathf.Lerp(n, ridged * ridged, o >= 1 ? 0.52f : 0.25f);
                    hSum += wave * weights[o];
                }

                // Subtle wind-aligned capillary waves (exact integer periods -> zero seam!)
                float windWave = Mathf.Sin((u * 3f + v * 6f) * Mathf.PI * 2f) * 0.045f
                               + Mathf.Sin((v * 9f - u * 4f) * Mathf.PI * 2f) * 0.025f;
                hSum += windWave;

                height[x, y] = hSum;
                if (hSum < minH) minH = hSum;
                if (hSum > maxH) maxH = hSum;

                // Crisp web-like cellular foam lace (ridges along Worley cell borders + fine turbulence)
                float edge1 = PeriodicWorleyEdge(u * worleyGrid, v * worleyGrid, worleyGrid, sites);
                float edge2 = PeriodicWorleyEdge(u * worleyGridFine, v * worleyGridFine, worleyGridFine, sitesFine);
                float lace1 = Mathf.Clamp01(1f - edge1 * 2.8f);
                float lace2 = Mathf.Clamp01(1f - edge2 * 3.1f);
                float turb = PeriodicValueNoise(u * 24f, v * 24f, 24, 2027);
                foam[x, y] = Mathf.Clamp01(Mathf.Max(lace1 * 0.85f, lace2 * 0.65f) * (0.45f + 0.75f * turb));
            }
        }

        float invRange = 1f / Mathf.Max(0.0001f, maxH - minH);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                height[x, y] = (height[x, y] - minH) * invRange;

        // 2. Compute exact wrapped tangent slopes for Linear Normal Map + Foam/Height Map
        Color[] normalPixels = new Color[size * size];
        Color[] foamPixels = new Color[size * size];

        const float slopeScale = 6.2f;
        for (int y = 0; y < size; y++)
        {
            int ym = (y - 1 + size) % size;
            int yp = (y + 1) % size;
            for (int x = 0; x < size; x++)
            {
                int xm = (x - 1 + size) % size;
                int xp = (x + 1) % size;

                // Sobel-like 3x3 wrapped derivative for ultra-smooth artifact-free ocean normals
                float dx = (height[xp, ym] + 2f * height[xp, y] + height[xp, yp])
                         - (height[xm, ym] + 2f * height[xm, y] + height[xm, yp]);
                float dz = (height[xm, yp] + 2f * height[x, yp] + height[xp, yp])
                         - (height[xm, ym] + 2f * height[x, ym] + height[xp, ym]);

                dx = Mathf.Clamp(-dx * slopeScale * 0.25f, -1f, 1f);
                dz = Mathf.Clamp(-dz * slopeScale * 0.25f, -1f, 1f);

                int idx = y * size + x;
                normalPixels[idx] = new Color(dx * 0.5f + 0.5f, dz * 0.5f + 0.5f, 1f, 1f);
                foamPixels[idx] = new Color(height[x, y], foam[x, y], 0.5f, 1f);
            }
        }

        SaveLinearTexture(NormalTexPath, size, normalPixels);
        SaveLinearTexture(FoamTexPath, size, foamPixels);
    }

    private static void SaveLinearTexture(string path, int size, Color[] pixels)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            // Keep TextureImporterType.Default + Linear (sRGB=false) so shader .rg matches 1:1 on Desktop & WebGL2!
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
    }

    public static void ApplyToWaterMaterial()
    {
        Shader waterShader = Shader.Find(WaterShaderName);
        if (waterShader == null)
        {
            Debug.LogError($"[PersianGulfWater] Shader '{WaterShaderName}' not found!");
            return;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath);
        if (mat == null)
        {
            mat = new Material(waterShader);
            AssetDatabase.CreateAsset(mat, WaterMatPath);
        }
        else
        {
            mat.shader = waterShader;
        }

        Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalTexPath);
        Texture2D foamTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FoamTexPath);

        if (normTex != null) mat.SetTexture("_WaveNormalA", normTex);
        if (foamTex != null) mat.SetTexture("_WaveFoamTex", foamTex);

        // Rich, authentic sunlit Persian Gulf turquoise/sapphire palette
        mat.SetColor("_DeepColor", new Color(0.015f, 0.14f, 0.27f, 1f));
        mat.SetColor("_MidColor", new Color(0.04f, 0.34f, 0.50f, 1f));
        mat.SetColor("_SSSColor", new Color(0.10f, 0.72f, 0.76f, 1f));
        mat.SetColor("_SkyZenithColor", new Color(0.18f, 0.48f, 0.80f, 1f));
        mat.SetColor("_SkyHorizonColor", new Color(0.64f, 0.84f, 0.95f, 1f));
        mat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 1f));

        mat.SetFloat("_TilingA", 0.036f);
        mat.SetFloat("_TilingB", 0.074f);
        mat.SetFloat("_TilingDetail", 0.175f);
        mat.SetFloat("_NormalStrength", 1.35f);
        mat.SetFloat("_WaveSpeed", 1.0f);
        mat.SetFloat("_SpecularPower", 260f);
        mat.SetFloat("_SpecularStrength", 2.4f);
        mat.SetFloat("_FoamCrestThreshold", 0.74f);
        mat.SetFloat("_FoamIntensity", 0.55f);
        mat.SetFloat("_CurvatureScale", 1.0f);
        mat.SetFloat("_WaveSwellScale", 1.0f);
        mat.SetFloat("_WakeEnabled", 1.0f);
        mat.SetFloat("_LaneHaloEnabled", 1.0f);
        mat.SetFloat("_LaneHalfWidth", 11.4f);
        mat.SetColor("_LaneHaloColor", new Color(0.14f, 0.92f, 1.0f, 1f));
        mat.SetColor("_LaneWarnColor", new Color(1.0f, 0.78f, 0.22f, 1f));
        mat.SetFloat("_LaneHaloIntensity", 1.15f);

        EditorUtility.SetDirty(mat);
    }

    private static float PeriodicValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0;
        float fy = y - y0;

        // Quintic interpolation for silky-smooth derivatives (zero grid creases!)
        float ux = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        float uy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);

        int ix0 = ((x0 % period) + period) % period;
        int iy0 = ((y0 % period) + period) % period;
        int ix1 = (ix0 + 1) % period;
        int iy1 = (iy0 + 1) % period;

        float n00 = Hash2D(ix0, iy0, seed);
        float n10 = Hash2D(ix1, iy0, seed);
        float n01 = Hash2D(ix0, iy1, seed);
        float n11 = Hash2D(ix1, iy1, seed);

        return Mathf.Lerp(Mathf.Lerp(n00, n10, ux), Mathf.Lerp(n01, n11, ux), uy);
    }

    private static float PeriodicWorleyEdge(float x, float y, int grid, Vector2[,] sites)
    {
        int gx0 = Mathf.FloorToInt(x);
        int gy0 = Mathf.FloorToInt(y);

        float d1 = 99f;
        float d2 = 99f;

        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                int cx = gx0 + ox;
                int cy = gy0 + oy;
                int wx = ((cx % grid) + grid) % grid;
                int wy = ((cy % grid) + grid) % grid;

                Vector2 site = sites[wx, wy];
                float sx = site.x + (cx - wx);
                float sy = site.y + (cy - wy);

                float dx = x - sx;
                float dy = y - sy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < d1)
                {
                    d2 = d1;
                    d1 = d;
                }
                else if (d < d2)
                {
                    d2 = d;
                }
            }
        }

        return d2 - d1;
    }

    private static float Hash2D(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= (h >> 16);
        return (h & 0x00FFFFFFu) / 16777215f;
    }
}
