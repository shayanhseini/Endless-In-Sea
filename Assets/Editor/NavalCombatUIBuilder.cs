using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Builds a clean, simple, modern Maritime Action UI (matte sea-slate translucent pills,
/// pure white + warm signal-yellow typography, smooth center fade mission bar, analog+digital
/// speedometer dial, and bottom-left steering circle) using RTLTMPro + Vazirmatn SDF fonts.
/// </summary>
public static class NavalCombatUIBuilder
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string FontFolder = "Assets/Font/NavalPersian";
    private const string SpriteFolder = "Assets/UI/SeaMinimal/Sprites";
    private const string ReportPath = "Temp/naval_ui_build_report.txt";

    // Clean 3-tone realistic sea palette (matches reference image)
    private static readonly Color MatteSlate = new Color(0.10f, 0.19f, 0.28f, 0.80f);
    private static readonly Color MatteCardModal = new Color(0.08f, 0.16f, 0.24f, 0.92f);
    private static readonly Color SignalYellow = new Color(0.97f, 0.79f, 0.19f, 1f);
    private static readonly Color PureWhite = Color.white;
    private static readonly Color SoftWhite = new Color(0.90f, 0.94f, 0.98f, 0.92f);
    private static readonly Color DarkSlateInk = new Color(0.07f, 0.13f, 0.19f, 1f);

    private static TMP_FontAsset fontBlack;
    private static TMP_FontAsset fontExtraBold;
    private static TMP_FontAsset fontBold;

    private static Sprite sprRoundedRect;
    private static Sprite sprModalCard;
    private static Sprite sprGlassSquare;
    private static Sprite sprHudWingLeft;
    private static Sprite sprHudWingRight;
    private static Sprite sprBtnGold;
    private static Sprite sprBtnGlass;
    private static Sprite sprVesselCard;
    private static Sprite sprSegmentRail;
    private static Sprite sprSegmentPill;
    private static Sprite sprPowerChipShield;
    private static Sprite sprPowerChipBoost;
    private static Sprite sprAlertVisor;
    private static Sprite sprBannerFade;
    private static Sprite sprWhite;
    private static Sprite sprIconPause;
    private static Sprite sprIconStopwatch;
    private static Sprite sprIconWarningTri;
    private static Sprite sprIconShield;
    private static Sprite sprIconBoost;
    private static Sprite sprIconPlay;
    private static Sprite sprIconUSV;
    private static Sprite sprIconSpeedboat;
    private static Sprite sprIconTrophy;
    private static Sprite sprIconTarget;
    private static Sprite sprDot;
    private static Sprite sprTacticalMapBg;
    private static Sprite sprMapBlueLine;
    private static Sprite sprMapBlueDashed;
    private static Sprite sprMapVesselArrow;
    private static Sprite sprMapRedPingRing;
    private static Sprite sprMapSweepBar;
    private static Sprite sprMapRedTag;

    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Build Clean Sea UI")]
    public static void BuildAll()
    {
        report = new StringBuilder();
        Log("Starting Clean Minimal Sea UI Build...");

        try
        {
            EnsureFolders();
            LoadOrGeneratePersianSDFFonts();
            GenerateCleanSprites();
            BuildSceneSeaUI();

            // Clean up old over-designed sprites folder if present
            if (AssetDatabase.IsValidFolder("Assets/UI/NavalCombat"))
                AssetDatabase.DeleteAsset("Assets/UI/NavalCombat");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("SUCCESS: Clean Minimal Sea UI built and saved!");
        }
        catch (Exception ex)
        {
            Log($"ERROR: {ex.Message}\n{ex.StackTrace}");
            Debug.LogException(ex);
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, report.ToString());
        }
    }

    private static void Log(string msg)
    {
        report?.AppendLine(msg);
        Debug.Log("[SeaMinimalUI] " + msg);
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets", "UI");
        CreateFolderIfMissing("Assets/UI", "SeaMinimal");
        CreateFolderIfMissing("Assets/UI/SeaMinimal", "Sprites");
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        string full = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, name);
    }

    // =========================================================================
    // 1. Vazirmatn Persian SDF Fonts (load existing or generate cleanly)
    // =========================================================================

    private static void LoadOrGeneratePersianSDFFonts()
    {
        fontBlack = LoadOrBuildSDF($"{FontFolder}/Vazirmatn-Black.ttf", $"{FontFolder}/Vazirmatn-Black SDF.asset", 64);
        fontExtraBold = LoadOrBuildSDF($"{FontFolder}/Vazirmatn-ExtraBold.ttf", $"{FontFolder}/Vazirmatn-ExtraBold SDF.asset", 60);
        fontBold = LoadOrBuildSDF($"{FontFolder}/Vazirmatn-Bold.ttf", $"{FontFolder}/Vazirmatn-Bold SDF.asset", 56);
        Log($"Loaded Vazirmatn SDF fonts -> Black:{fontBlack?.characterTable?.Count ?? 0}, ExtraBold:{fontExtraBold?.characterTable?.Count ?? 0}, Bold:{fontBold?.characterTable?.Count ?? 0} glyphs.");
    }

    private static TMP_FontAsset LoadOrBuildSDF(string ttfPath, string assetPath, int pointSize)
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null && existing.characterTable != null && existing.characterTable.Count > 200)
            return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (source == null)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RTLTMPro/Fonts/IRANSansMobile Bold SDF Arabic.asset");

        if (File.Exists(assetPath))
            AssetDatabase.DeleteAsset(assetPath);

        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source, pointSize, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        fa.name = Path.GetFileNameWithoutExtension(assetPath);
        fa.TryAddCharacters(BuildPersianCharset(), out _);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;

        if (fa.material != null)
        {
            fa.material.name = fa.name + " Material";
            fa.material.EnableKeyword("UNDERLAY_ON");
            if (fa.material.HasProperty("_UnderlayColor")) fa.material.SetColor("_UnderlayColor", new Color(0f, 0.02f, 0.05f, 0.65f));
            if (fa.material.HasProperty("_UnderlayOffsetX")) fa.material.SetFloat("_UnderlayOffsetX", 0.2f);
            if (fa.material.HasProperty("_UnderlayOffsetY")) fa.material.SetFloat("_UnderlayOffsetY", -0.45f);
            if (fa.material.HasProperty("_UnderlaySoftness")) fa.material.SetFloat("_UnderlaySoftness", 0.25f);
        }

        AssetDatabase.CreateAsset(fa, assetPath);
        if (fa.atlasTexture != null)
        {
            fa.atlasTexture.name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        }
        if (fa.material != null) AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
    }

    private static uint[] BuildPersianCharset()
    {
        HashSet<uint> set = new HashSet<uint>();
        for (uint c = 0x0020; c <= 0x007E; c++) set.Add(c);
        uint[] extras = { 0x00B0, 0x2022, 0x060C, 0x061B, 0x061F, 0x200C, 0x200D };
        foreach (uint e in extras) set.Add(e);
        for (uint c = 0x0621; c <= 0x064A; c++) set.Add(c);
        for (uint c = 0x0660; c <= 0x0669; c++) set.Add(c);
        for (uint c = 0x06F0; c <= 0x06F9; c++) set.Add(c);
        uint[] persian = { 0x067E, 0x0686, 0x0698, 0x06A9, 0x06AF, 0x06CC, 0x06C0 };
        foreach (uint p in persian) set.Add(p);
        for (uint c = 0xFB50; c <= 0xFBB1; c++) set.Add(c);
        for (uint c = 0xFBD3; c <= 0xFD3F; c++) set.Add(c);
        for (uint c = 0xFE70; c <= 0xFEFC; c++) set.Add(c);
        uint[] arr = new uint[set.Count];
        set.CopyTo(arr);
        Array.Sort(arr);
        return arr;
    }

    // =========================================================================
    // 2. Clean Reference-Matched Procedural Sprites (Zero neon / zero clutter)
    // =========================================================================

    private static void GenerateCleanSprites()
    {
        sprWhite = SaveSprite($"{SpriteFolder}/White.png", MakeSolidWhiteTex(8, 8), Vector4.zero);
        sprRoundedRect = SaveSprite($"{SpriteFolder}/RoundedRect.png", MakeRoundedRectTex(128, 128, 18f), new Vector4(24, 24, 24, 24));
        sprModalCard = SaveSprite($"{SpriteFolder}/ModalCard.png", MakeModalCardTex(512, 512, 28f), new Vector4(56, 56, 56, 56));
        sprGlassSquare = SaveSprite($"{SpriteFolder}/GlassSquare_Pause.png", MakeNavalGlassPanelTex(128, 128, 16f, 0f, 0f,
            new Color(0.095f, 0.195f, 0.290f, 0.88f), new Color(0.055f, 0.125f, 0.195f, 0.90f),
            new Color(0.55f, 0.85f, 0.98f, 0.36f)), Vector4.zero);
        sprHudWingLeft = SaveSprite($"{SpriteFolder}/HudWing_Left.png", MakeNavalGlassPanelTex(440, 144, 18f, 0f, 22f,
            new Color(0.105f, 0.210f, 0.305f, 0.88f), new Color(0.060f, 0.130f, 0.205f, 0.91f),
            new Color(0.58f, 0.86f, 0.98f, 0.38f)), Vector4.zero);
        sprHudWingRight = SaveSprite($"{SpriteFolder}/HudWing_Right.png", MakeNavalGlassPanelTex(504, 144, 18f, 22f, 0f,
            new Color(0.105f, 0.210f, 0.305f, 0.88f), new Color(0.060f, 0.130f, 0.205f, 0.91f),
            new Color(0.58f, 0.86f, 0.98f, 0.38f)), Vector4.zero);
        sprBtnGold = SaveSprite($"{SpriteFolder}/Btn_GoldPrimary.png", MakeNavalGlassPanelTex(512, 128, 18f, 0f, 0f,
            new Color(0.99f, 0.85f, 0.29f, 1.0f), new Color(0.91f, 0.65f, 0.08f, 1.0f),
            new Color(1.0f, 0.96f, 0.72f, 0.65f)), new Vector4(36, 22, 36, 22));
        sprBtnGlass = SaveSprite($"{SpriteFolder}/Btn_GlassSecondary.png", MakeNavalGlassPanelTex(512, 128, 18f, 0f, 0f,
            new Color(0.105f, 0.215f, 0.315f, 0.88f), new Color(0.060f, 0.135f, 0.210f, 0.90f),
            new Color(0.56f, 0.85f, 0.98f, 0.34f)), new Vector4(36, 22, 36, 22));
        sprVesselCard = SaveSprite($"{SpriteFolder}/VesselCard_Glass.png", MakeVesselCardGlassTex(672, 232), Vector4.zero);
        sprSegmentRail = SaveSprite($"{SpriteFolder}/SegmentedRail_Glass.png", MakeNavalGlassPanelTex(944, 96, 16f, 0f, 0f,
            new Color(0.055f, 0.125f, 0.200f, 0.88f), new Color(0.040f, 0.095f, 0.160f, 0.90f),
            new Color(0.52f, 0.82f, 0.96f, 0.26f)), new Vector4(28, 16, 28, 16));
        sprSegmentPill = SaveSprite($"{SpriteFolder}/SegmentPill_Active.png", MakeRoundedRectTex(128, 80, 12f), new Vector4(20, 16, 20, 16));
        sprPowerChipShield = SaveSprite($"{SpriteFolder}/PowerChip_Shield.png", MakeNavalGlassPanelTex(416, 104, 16f, 0f, 0f,
            new Color(0.050f, 0.195f, 0.285f, 0.92f), new Color(0.030f, 0.115f, 0.185f, 0.94f),
            new Color(0.24f, 0.84f, 1.0f, 0.88f)), Vector4.zero);
        sprPowerChipBoost = SaveSprite($"{SpriteFolder}/PowerChip_Boost.png", MakeNavalGlassPanelTex(416, 104, 16f, 0f, 0f,
            new Color(0.235f, 0.165f, 0.045f, 0.92f), new Color(0.135f, 0.095f, 0.025f, 0.94f),
            new Color(0.98f, 0.78f, 0.20f, 0.88f)), Vector4.zero);
        sprAlertVisor = SaveSprite($"{SpriteFolder}/TacticalAlert_Visor.png", MakeAlertVisorTex(1080, 152), Vector4.zero);
        sprBannerFade = SaveSprite($"{SpriteFolder}/Banner_FadeCenter.png", MakeHorizontalFadeBannerTex(256, 64), Vector4.zero);

        sprIconPause = SaveSprite($"{SpriteFolder}/Icon_Pause.png", MakePauseIconTex(64), Vector4.zero);
        sprIconStopwatch = SaveSprite($"{SpriteFolder}/Icon_Stopwatch.png", MakeStopwatchIconTex(96), Vector4.zero);
        sprIconWarningTri = SaveSprite($"{SpriteFolder}/Icon_WarningTri.png", MakeFilledWarningTriTex(96), Vector4.zero);
        sprIconShield = SaveSprite($"{SpriteFolder}/Icon_Shield.png", MakeCleanShieldTex(96), Vector4.zero);
        sprIconBoost = SaveSprite($"{SpriteFolder}/Icon_Boost.png", MakeCleanBoostTex(96), Vector4.zero);
        sprIconPlay = SaveSprite($"{SpriteFolder}/Icon_Play.png", MakePlayIconTex(96), Vector4.zero);
        sprIconUSV = SaveSprite($"{SpriteFolder}/Icon_USV.png", MakeFlatUSVIconTex(96), Vector4.zero);
        sprIconSpeedboat = SaveSprite($"{SpriteFolder}/Icon_Speedboat.png", MakeFlatBoatIconTex(96), Vector4.zero);
        sprIconTrophy = SaveSprite($"{SpriteFolder}/Icon_Trophy.png", MakeTrophyIconTex(96), Vector4.zero);
        sprIconTarget = SaveSprite($"{SpriteFolder}/Icon_Target.png", MakeCleanTargetTex(96), Vector4.zero);
        sprDot = SaveSprite($"{SpriteFolder}/ProgressDot.png", MakeSolidCircleTex(48), Vector4.zero);

        // Sleek HUD-Matched Tactical Naval Chart Visor Sprites (2x crisp supersampled textures)
        sprTacticalMapBg = SaveSprite($"{SpriteFolder}/TacticalMap_GreenBg.png", MakeTacticalGreenMapTex(1080, 152), Vector4.zero);
        sprMapBlueLine = SaveSprite($"{SpriteFolder}/TacticalMap_BlueLine.png", MakeBlueGlowLineTex(256, 20), Vector4.zero);
        sprMapBlueDashed = SaveSprite($"{SpriteFolder}/TacticalMap_BlueDashed.png", MakeBlueDashedLineTex(320, 10), Vector4.zero);
        sprMapVesselArrow = SaveSprite($"{SpriteFolder}/TacticalMap_VesselArrow.png", MakeVesselChevronTex(64), Vector4.zero);
        sprMapRedPingRing = SaveSprite($"{SpriteFolder}/TacticalMap_RedPingRing.png", MakeRedPingRingTex(96), Vector4.zero);
        sprMapSweepBar = SaveSprite($"{SpriteFolder}/TacticalMap_SweepBar.png", MakeRadarSweepTex(96, 48), Vector4.zero);
        sprMapRedTag = SaveSprite($"{SpriteFolder}/TacticalMap_RedTag.png", MakeRedTargetTagTex(132, 48), Vector4.zero);

        Log("Generated 33 unified Hormuz Naval Tactical Glass UI sprites.");
    }

    // Precision translucent marine-glass panel with optional asymmetric bottom taper (left/right HUD wings) & top specular glint
    private static Texture2D MakeNavalGlassPanelTex(
        int w, int h, float radius, float leftBottomTaper, float rightBottomTaper,
        Color fillTop, Color fillBot, Color rimCol)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        float cy = h * 0.5f;
        float halfH = h * 0.5f - 3f;

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1); // 0 bottom .. 1 top
            float tBot = 1f - v;
            float leftX = 3f + tBot * leftBottomTaper;
            float rightX = (w - 3f) - tBot * rightBottomTaper;
            float midX = (leftX + rightX) * 0.5f;
            float localHalfW = Mathf.Max(radius + 2f, (rightX - leftX) * 0.5f);

            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - midX, y + 0.5f - cy);
                float d = RoundedBoxSDF(p, new Vector2(localHalfW, halfH), radius);
                float mask = Mathf.Clamp01(0.75f - d);
                if (mask <= 0.001f)
                {
                    px[y * w + x] = Color.clear;
                    continue;
                }

                Color col = Color.Lerp(fillBot, fillTop, v);
                // Subtle glass sheen across upper third
                float upperSheen = Mathf.SmoothStep(0.58f, 1.0f, v) * 0.07f;
                col = Color.Lerp(col, new Color(0.86f, 0.96f, 1.0f, col.a), upperSheen);

                // Razor-sharp glass perimeter border (brighter on top edge like real bevelled glass)
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.6f) / 1.8f);
                if (rim > 0.01f)
                {
                    float topBoost = Mathf.Lerp(0.75f, 1.35f, Mathf.SmoothStep(0.45f, 1f, v));
                    float blend = Mathf.Clamp01(rim * rimCol.a * topBoost);
                    col = Color.Lerp(col, new Color(rimCol.r, rimCol.g, rimCol.b, Mathf.Max(col.a, 0.94f)), blend);
                }

                col.a *= mask;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // AAA Showcase Vessel Card: translucent dark marine glass + subtle diagonal micro-tech texture + inner stat-bay recess
    private static Texture2D MakeVesselCardGlassTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 3f, h * 0.5f - 3f);
        float radius = 20f;

        Color fillTop = new Color(0.110f, 0.220f, 0.320f, 0.90f);
        Color fillBot = new Color(0.055f, 0.125f, 0.200f, 0.93f);
        Color rimCol = new Color(0.56f, 0.85f, 0.98f, 0.42f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float d = RoundedBoxSDF(new Vector2(x + 0.5f, y + 0.5f) - center, half, radius);
                float mask = Mathf.Clamp01(0.75f - d);
                if (mask <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                Color col = Color.Lerp(fillBot, fillTop, v);
                // Delicate naval blueprint micro-grid inside upper body
                if (v > 0.34f && (((x % 36) == 0) || ((y % 36) == 0)))
                    col = Color.Lerp(col, new Color(0.45f, 0.84f, 0.98f, col.a), 0.045f);

                // Subtle darker recessed stat tray at bottom 34%
                if (v < 0.34f)
                    col = Color.Lerp(col, new Color(0.030f, 0.078f, 0.132f, 0.95f), 0.52f);
                if (Mathf.Abs(v - 0.34f) < 0.008f)
                    col = Color.Lerp(col, new Color(0.55f, 0.86f, 0.98f, 1f), 0.18f);

                // Subtle corner specular border
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.8f) / 1.9f);
                if (rim > 0.01f)
                {
                    float topSpec = Mathf.Lerp(0.72f, 1.35f, Mathf.SmoothStep(0.5f, 1f, v));
                    col = Color.Lerp(col, new Color(rimCol.r, rimCol.g, rimCol.b, 0.96f), Mathf.Clamp01(rim * rimCol.a * topSpec));
                }

                col.a *= mask;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Matching Tapered Visor Glass Background for Missile / Target-In-Sight Alerts (tinted via Image.color at runtime)
    private static Texture2D MakeAlertVisorTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        float scale = w / 540f;
        float topHalfW = w * 0.5f - 4f * scale;
        float halfH = h * 0.5f - 2f * scale;
        float bottomTaper = 16f * scale;
        float cornerR = 13f * scale;

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                float d = TaperedVisorSDF(p, topHalfW, bottomTaper, halfH, cornerR);
                float mask = Mathf.Clamp01(0.75f - d);
                if (mask <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                float shade = Mathf.Lerp(0.72f, 1.0f, v);
                Color col = new Color(shade, shade, shade, 0.92f);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.4f * scale) / (1.5f * scale));
                if (rim > 0.01f)
                    col = Color.Lerp(col, Color.white, rim * 0.55f);

                col.a *= mask;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Symmetric tapered visor SDF matching the exact stealth chamfer aesthetic of the outer HUD pills
    private static float TaperedVisorSDF(Vector2 p, float topHalfW, float bottomTaperX, float halfH, float radius)
    {
        float ny = Mathf.Clamp(p.y / Mathf.Max(1f, halfH), -1f, 1f); // -1 bottom .. +1 top
        float tBottom = (1f - ny) * 0.5f; // 0 at top .. 1 at bottom
        float localHalfW = topHalfW - tBottom * bottomTaperX;
        return RoundedBoxSDF(p, new Vector2(localHalfW, halfH), radius);
    }

    // Refined HUD-Harmonized Digital Maritime ECDIS Chart Visor (Matte-Slate glass bezel + deep emerald-teal tactical chart)
    private static Texture2D MakeTacticalGreenMapTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        // Supersampled 2x coordinates (1080x152 -> displayed at 540x76)
        float scale = w / 540f;
        float topHalfW = w * 0.5f - 4f * scale;
        float halfH = h * 0.5f - 2f * scale;
        float bottomTaper = 16f * scale;
        float cornerR = 13f * scale;

        float innerInset = 3.5f * scale;
        float innerCornerR = 10f * scale;

        // Target center in pixel space (aligned with x=+140, y=-11 in 540x76 UI space)
        float targetPxX = (270f + 140f) * scale;
        float targetPxY = (38f - 11f) * scale;
        // Divider line between header telemetry row and lower chart route lane
        float headerDividerY = (38f + 5f) * scale;

        Color slateTop = new Color(0.115f, 0.215f, 0.310f, 0.90f);
        Color slateBot = new Color(0.075f, 0.145f, 0.220f, 0.92f);
        Color chartCenter = new Color(0.038f, 0.165f, 0.145f, 0.92f);
        Color chartEdge = new Color(0.025f, 0.098f, 0.115f, 0.94f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1); // 0 bottom .. 1 top
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;

                float dOuter = TaperedVisorSDF(p, topHalfW, bottomTaper, halfH, cornerR);
                float outerMask = Mathf.Clamp01(0.75f - dOuter);
                if (outerMask <= 0.001f)
                {
                    px[y * w + x] = Color.clear;
                    continue;
                }

                // Matte sea-slate outer bezel (exact match to BestTimePill & TimePill)
                Color bezelCol = Color.Lerp(slateBot, slateTop, v);
                // Crisp subtle glass edge specular (top brighter, soft cool-cyan tint — zero loud neon!)
                float outerRim = Mathf.Clamp01(1f - Mathf.Abs(dOuter + 1.0f * scale) / (1.25f * scale));
                if (outerRim > 0.01f)
                {
                    float topSpec = Mathf.SmoothStep(0.35f, 1f, v);
                    Color rimCol = Color.Lerp(new Color(0.45f, 0.72f, 0.85f, 0.32f), new Color(0.78f, 0.93f, 1.0f, 0.52f), topSpec);
                    bezelCol = Color.Lerp(bezelCol, new Color(rimCol.r, rimCol.g, rimCol.b, Mathf.Max(bezelCol.a, 0.92f)), outerRim * rimCol.a);
                }

                float dInner = TaperedVisorSDF(p, topHalfW - innerInset, bottomTaper, halfH - innerInset, innerCornerR);
                float innerMask = Mathf.Clamp01(0.75f - dInner);

                Color finalCol = bezelCol;
                if (innerMask > 0.001f)
                {
                    // Calm, authoritative deep emerald-teal maritime ECDIS chart background
                    float radX = (u - 0.50f) * 1.35f;
                    float radY = (v - 0.45f) * 1.55f;
                    float rad = Mathf.Clamp01(Mathf.Sqrt(radX * radX + radY * radY));
                    Color chartCol = Color.Lerp(chartCenter, chartEdge, rad * 0.92f);

                    // Subtle Persian Gulf coastal shelf contour lines strictly hugging extreme top & bottom margins
                    float northShore = 0.89f + 0.042f * Mathf.Sin(u * 10.5f + 0.6f) + 0.018f * Mathf.Cos(u * 23f);
                    float southShore = 0.13f + 0.040f * Mathf.Sin(u * 9.2f - 0.9f) + 0.016f * Mathf.Sin(u * 21f + 0.5f);
                    float distNorth = Mathf.Abs(v - northShore);
                    float distSouth = Mathf.Abs(v - southShore);

                    if (v > northShore || v < southShore)
                        chartCol = Color.Lerp(chartCol, new Color(0.065f, 0.255f, 0.205f, 0.94f), 0.32f);

                    float coastLine = Mathf.Max(
                        Mathf.Exp(-Mathf.Pow(distNorth / 0.011f, 2f)),
                        Mathf.Exp(-Mathf.Pow(distSouth / 0.011f, 2f)));
                    if (coastLine > 0.04f)
                        chartCol = Color.Lerp(chartCol, new Color(0.22f, 0.78f, 0.62f, 1f), coastLine * 0.22f);

                    // Ultra-fine hairline nautical coordinate grid (every 42px X, 24px Y in UI space)
                    float gx = Mathf.Abs(((x / scale) % 42f) - 21f);
                    float gy = Mathf.Abs(((y / scale) % 24f) - 12f);
                    bool onGridX = gx > 20.55f;
                    bool onGridY = gy > 11.55f;
                    if (onGridX || onGridY)
                    {
                        float gridAlpha = (onGridX && onGridY) ? 0.16f : 0.065f;
                        chartCol = Color.Lerp(chartCol, new Color(0.32f, 0.88f, 0.72f, 1f), gridAlpha);
                    }

                    // Hairline telemetry divider separating top header from chart route lane
                    float divD = Mathf.Abs(y - headerDividerY);
                    if (divD < 1.2f * scale)
                    {
                        float divFade = Mathf.SmoothStep(0.04f, 0.16f, Mathf.Min(u, 1f - u));
                        chartCol = Color.Lerp(chartCol, new Color(0.45f, 0.85f, 0.82f, 1f), (1f - divD / (1.2f * scale)) * 0.12f * divFade);
                    }

                    // Subtle concentric range arcs around target node on right
                    float rTarget = Mathf.Sqrt((x - targetPxX) * (x - targetPxX) + (y - targetPxY) * (y - targetPxY)) / scale;
                    if (rTarget > 12f && rTarget < 135f)
                    {
                        float ringWave = Mathf.Abs((rTarget % 26f) - 13f);
                        if (ringWave > 12.25f)
                        {
                            float ringFade = 1f - Mathf.Clamp01((rTarget - 12f) / 123f);
                            chartCol = Color.Lerp(chartCol, new Color(0.26f, 0.84f, 0.68f, 1f), 0.16f * ringFade);
                        }
                    }

                    // Delicate compass tick marks along bottom inner rim
                    float yUi = y / scale;
                    if (yUi >= 5.5f && yUi <= 8.5f)
                    {
                        float tx = Mathf.Abs(((x / scale) % 18f) - 9f);
                        if (tx > 8.45f)
                            chartCol = Color.Lerp(chartCol, new Color(0.38f, 0.90f, 0.78f, 1f), 0.20f);
                    }

                    // Soft recessed inner shadow line where chart meets slate bezel
                    float innerBevel = Mathf.Clamp01(1f - Mathf.Abs(dInner + 1.0f * scale) / (1.4f * scale));
                    if (innerBevel > 0.01f)
                        chartCol = Color.Lerp(chartCol, new Color(0.20f, 0.68f, 0.62f, 1f), innerBevel * 0.18f);

                    finalCol = Color.Lerp(bezelCol, chartCol, innerMask);
                }

                finalCol.a *= outerMask;
                px[y * w + x] = finalCol;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Sleek Translucent Dark-Crimson Tactical Target Tag ("هدف" / "حمله!") with crisp 1.5px glowing crimson outline
    private static Texture2D MakeRedTargetTagTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
        float radius = h * 0.28f;

        Color fillBot = new Color(0.30f, 0.05f, 0.09f, 0.92f);
        Color fillTop = new Color(0.46f, 0.08f, 0.13f, 0.92f);
        Color borderCol = new Color(1.0f, 0.30f, 0.36f, 1.0f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float d = RoundedBoxSDF(new Vector2(x + 0.5f, y + 0.5f) - center, half, radius);
                float mask = Mathf.Clamp01(0.75f - d);
                if (mask <= 0.001f)
                {
                    px[y * w + x] = Color.clear;
                    continue;
                }

                Color col = Color.Lerp(fillBot, fillTop, v);
                float borderMask = Mathf.Clamp01(1f - Mathf.Abs(d + 1.8f) / 1.8f);
                if (borderMask > 0.01f)
                    col = Color.Lerp(col, borderCol, borderMask * 0.92f);

                col.a *= mask;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Glowing Electric-Blue Digital Navigation Route Beam (color-matched to ocean Sea-Lane Light Halo)
    private static Texture2D MakeBlueGlowLineTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float dy = Mathf.Abs(y - cy) / Mathf.Max(1f, cy);
            float glow = Mathf.Exp(-dy * dy * 4.8f);
            float core = Mathf.Exp(-dy * dy * 34.0f);
            Color col = Color.Lerp(new Color(0.14f, 0.68f, 1.0f, glow * 0.80f), new Color(0.84f, 0.97f, 1.0f, 1f), core);
            col.a = Mathf.Clamp01(glow * 0.72f + core * 0.65f);
            for (int x = 0; x < w; x++)
                px[y * w + x] = col;
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Digital Dashed Tactical Blue Planned Route Ahead
    private static Texture2D MakeBlueDashedLineTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float dy = Mathf.Abs(y - cy) / Mathf.Max(1f, cy);
            float band = Mathf.Exp(-dy * dy * 14f);
            for (int x = 0; x < w; x++)
            {
                bool dashOn = (x % 14) < 7;
                float a = dashOn ? band * 0.48f : band * 0.08f;
                px[y * w + x] = new Color(0.28f, 0.78f, 1.0f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Crisp Cyan-White Naval Vessel Tactical Chevron Arrow (points right along the blue route)
    private static Texture2D MakeVesselChevronTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                // Sleek forward-pointing naval arrow/chevron
                float frontEdge = 0.76f - Mathf.Abs(ny) * 1.24f;
                float backNotch = -0.34f - Mathf.Abs(ny) * 0.42f;
                bool inside = nx <= frontEdge && nx >= backNotch && Mathf.Abs(ny) <= 0.62f;
                float distGlow = Mathf.Sqrt((nx - 0.06f) * (nx - 0.06f) + ny * ny);
                float halo = Mathf.Exp(-distGlow * distGlow * 5.2f) * 0.42f;

                if (inside)
                    px[y * size + x] = Color.Lerp(new Color(0.45f, 0.92f, 1f, 1f), Color.white, Mathf.Clamp01((nx + 0.25f) * 0.95f));
                else
                    px[y * size + x] = new Color(0.20f, 0.78f, 1f, halo);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Glowing Crimson Radar Target Ping Ring
    private static Texture2D MakeRedPingRingTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = (size - 1) * 0.5f;
        float maxR = size * 0.46f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / maxR;
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.80f) / 0.075f, 2f));
                float innerFill = r < 0.80f ? Mathf.Pow(r / 0.80f, 3.5f) * 0.16f : 0f;
                float a = Mathf.Clamp01(ring + innerFill);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Whisper-Subtle Feathered Aqua-Emerald Radar Shimmer (zero harsh vertical neon bar!)
    private static Texture2D MakeRadarSweepTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            float vertSoft = Mathf.Sin(v * Mathf.PI); // 0 top/bottom .. 1 center
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float softPulse = Mathf.Exp(-Mathf.Pow((u - 0.72f) / 0.24f, 2f)) * 0.17f;
                float fineLead = Mathf.Exp(-Mathf.Pow((u - 0.84f) / 0.045f, 2f)) * 0.14f;
                float a = Mathf.Clamp01((softPulse + fineLead) * vertSoft);
                px[y * w + x] = new Color(0.32f, 0.94f, 0.78f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSolidCircleTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float rMax = size * 0.44f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                float a = Mathf.Clamp01(rMax - d + 0.7f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCleanTargetTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                bool ring = r >= 0.54f && r <= 0.70f;
                bool dot = r <= 0.17f;
                bool ch = Mathf.Abs(ny) <= 0.08f && Mathf.Abs(nx) >= 0.30f && Mathf.Abs(nx) <= 0.90f;
                bool cv = Mathf.Abs(nx) <= 0.08f && Mathf.Abs(ny) >= 0.30f && Mathf.Abs(ny) <= 0.90f;
                px[y * size + x] = (ring || dot || ch || cv) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSolidWhiteTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Refined Naval Command Bridge Glass Modal Card (deep marine glass + crisp specular rim + subtle corner brackets)
    private static Texture2D MakeModalCardTex(int w, int h, float radius)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 3f, h * 0.5f - 3f);

        Color fillBottom = new Color(0.045f, 0.105f, 0.175f, 0.94f);
        Color fillTop = new Color(0.085f, 0.180f, 0.275f, 0.94f);
        Color rimCool = new Color(0.56f, 0.85f, 0.98f, 0.42f);
        Color cornerBracket = new Color(0.38f, 0.84f, 0.98f, 0.72f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float d = RoundedBoxSDF(new Vector2(x + 0.5f, y + 0.5f) - center, half, radius);
                float a = Mathf.Clamp01(0.75f - d);
                if (a <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                Color col = Color.Lerp(fillBottom, fillTop, v);
                // Ultra-faint radial center lift
                float rad = Mathf.Sqrt(Mathf.Pow((x / (float)w - 0.5f) * 1.6f, 2f) + Mathf.Pow((v - 0.65f) * 1.6f, 2f));
                col = Color.Lerp(col, new Color(0.11f, 0.23f, 0.34f, 0.95f), Mathf.Clamp01(1f - rad) * 0.22f);

                // Crisp perimeter glass rim (brighter across top edge + subtle corner accents)
                float rimMask = Mathf.Clamp01(1f - Mathf.Abs(d + 1.8f) / 1.9f);
                if (rimMask > 0.01f)
                {
                    bool nearCorner = (x < 44 || x > w - 45) && (y < 44 || y > h - 45);
                    float topSpec = Mathf.Lerp(0.72f, 1.38f, Mathf.SmoothStep(0.6f, 1f, v));
                    Color targetRim = nearCorner ? cornerBracket : rimCool;
                    float strength = nearCorner ? 0.82f : Mathf.Clamp01(rimCool.a * topSpec);
                    col = Color.Lerp(col, new Color(targetRim.r, targetRim.g, targetRim.b, 0.98f), rimMask * strength);
                }

                col.a *= a;
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakePlayIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                // Clean right-pointing play triangle
                float maxY = Mathf.Lerp(0.68f, 0f, (nx + 0.52f) / 1.18f);
                bool inside = nx >= -0.52f && nx <= 0.66f && ny <= maxY;
                px[y * size + x] = inside ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeFlatUSVIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float bodyW = ny > 0.20f ? Mathf.Lerp(0.34f, 0f, (ny - 0.20f) / 0.65f) : (ny > -0.74f ? 0.34f : 0f);
                bool inMain = ny >= -0.74f && ny <= 0.85f && nx <= bodyW;
                bool inSide = ny >= -0.66f && ny <= 0.25f && nx >= 0.40f && nx <= 0.56f && (ny < 0.08f || nx <= Mathf.Lerp(0.56f, 0.42f, (ny - 0.08f) / 0.17f));
                bool inBridge = ny >= -0.44f && ny <= 0.02f && nx <= 0.44f;
                float dome = Mathf.Sqrt(nx * nx + (ny - 0.04f) * (ny - 0.04f));
                bool cutDome = dome < 0.12f;
                px[y * size + x] = ((inMain || inSide || inBridge) && !cutDome) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeFlatBoatIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float hullW = ny > -0.05f ? Mathf.Lerp(0.40f, 0f, Mathf.Pow((ny + 0.05f) / 0.93f, 0.82f)) : (ny >= -0.66f ? Mathf.Lerp(0.34f, 0.40f, (ny + 0.66f) / 0.61f) : 0f);
                bool inHull = ny >= -0.66f && ny <= 0.88f && nx <= hullW;
                bool inMotors = ny >= -0.84f && ny <= -0.66f && nx >= 0.08f && nx <= 0.24f;
                bool cutGlass = ny >= 0.04f && ny <= 0.19f && nx <= 0.26f && (ny - 0.04f) >= (0.26f - nx) * 0.20f;
                px[y * size + x] = ((inHull || inMotors) && !cutGlass) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeTrophyIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float cupW = ny >= -0.10f ? Mathf.Lerp(0.28f, 0.50f, (ny + 0.10f) / 0.80f) : 0f;
                bool cup = ny >= -0.10f && ny <= 0.70f && nx <= cupW;
                bool handle = ny >= 0.16f && ny <= 0.58f && nx >= cupW && nx <= cupW + 0.20f && (ny > 0.48f || ny < 0.25f || nx > cupW + 0.11f);
                bool stem = ny >= -0.52f && ny <= -0.10f && nx <= 0.11f;
                bool basePlate = ny >= -0.70f && ny <= -0.50f && nx <= 0.38f;
                px[y * size + x] = (cup || handle || stem || basePlate) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Sprite SaveSprite(string path, Texture2D tex, Vector4 border)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = border;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static float RoundedBoxSDF(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
    }

    private static Texture2D MakeRoundedRectTex(int w, int h, float radius)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = RoundedBoxSDF(new Vector2(x + 0.5f, y + 0.5f) - center, half, radius);
                float a = Mathf.Clamp01(0.6f - d);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Smooth slanted rounded parallelogram pill (exact match to top-left & top-right pills in reference!)
    private static Texture2D MakeSlantedPillTex(int w, int h, float radius, float slantOffset)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
        float marginX = Mathf.Abs(slantOffset) + 3f;
        Vector2 half = new Vector2(w * 0.5f - marginX, h * 0.5f - 3f);

        for (int y = 0; y < h; y++)
        {
            float ny = ((y + 0.5f) / h) * 2f - 1f; // -1 bottom .. +1 top
            float shearX = ny * slantOffset;
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - shearX, y + 0.5f) - center;
                float d = RoundedBoxSDF(p, half, radius);
                float a = Mathf.Clamp01(0.6f - d);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Soft horizontal fade banner (0% -> 100% -> 100% -> 0% smoothly, exact match to top-center mission bar!)
    private static Texture2D MakeHorizontalFadeBannerTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            float vertFade = Mathf.SmoothStep(0f, 1f, Mathf.Min(v, 1f - v) * 8f);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float edge = Mathf.Min(u, 1f - u);
                float horizFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / 0.16f));
                px[y * w + x] = new Color(1f, 1f, 1f, horizFade * vertFade);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Clean translucent glass circle with crisp subtle white outer ring (steer pad & status badge)
    private static Texture2D MakeGlassCircleTex(int size, float ringWidth)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float rOuter = size * 0.485f;
        float rInner = rOuter - ringWidth;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c;
                float dy = y + 0.5f - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float outerMask = Mathf.Clamp01(rOuter - r + 0.7f);
                if (outerMask <= 0.001f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                float ringMask = Mathf.Clamp01(r - rInner + 0.5f);
                // Inside = subtle dark-glass fill; Ring = clean soft white
                Color fillCol = new Color(0.08f, 0.17f, 0.26f, 0.48f);
                Color ringCol = new Color(1f, 1f, 1f, 0.78f);
                Color outCol = Color.Lerp(fillCol, ringCol, ringMask);
                outCol.a *= outerMask;
                px[y * size + x] = outCol;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Realistic clean analog speedometer dial (matches bottom-right of reference!)
    private static Texture2D MakeSpeedometerDialTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float rOuter = size * 0.485f;

        Color dialBg = new Color(0.06f, 0.13f, 0.21f, 0.80f);
        Color outerRing = new Color(0.92f, 0.96f, 1.0f, 0.65f);
        Color redlineCol = new Color(0.90f, 0.20f, 0.18f, 0.95f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c;
                float dy = y + 0.5f - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float outerMask = Mathf.Clamp01(rOuter - r + 0.7f);
                if (outerMask <= 0.001f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                Color col = dialBg;

                // Subtle outer white rim
                if (r > rOuter - 2.6f)
                    col = Color.Lerp(col, outerRing, Mathf.Clamp01((r - (rOuter - 2.6f)) * 0.9f));

                // Angle clockwise from top (12 o'clock = 0 deg, -128 = bottom-left 0 KM/H, +128 = bottom-right MAX)
                float degFromTop = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; // -180..+180, 0 at top, + right, - left

                if (degFromTop >= -128f && degFromTop <= 128f)
                {
                    float norm = (degFromTop + 128f) / 256f; // 0..1

                    // Redline high-speed arc (74%..100%)
                    if (norm >= 0.74f && r >= rOuter - 16f && r <= rOuter - 5f)
                    {
                        col = redlineCol;
                    }

                    // Thin white inner arc track
                    if (r >= rOuter - 9f && r <= rOuter - 6.5f && norm < 0.74f)
                    {
                        col = new Color(1f, 1f, 1f, 0.85f);
                    }

                    // 10 major ticks + minor ticks
                    float step = 256f / 20f; // 20 intervals (10 major, 10 minor)
                    float idxFloat = (degFromTop + 128f) / step;
                    int nearestIdx = Mathf.RoundToInt(idxFloat);
                    float angDist = Mathf.Abs(degFromTop - (-128f + nearestIdx * step));
                    bool isMajor = (nearestIdx % 2 == 0);

                    float tickThick = isMajor ? 1.5f : 0.95f;
                    float tickInner = isMajor ? rOuter - 24f : rOuter - 15f;
                    float tickOuter = rOuter - 6f;

                    if (angDist < tickThick && r >= tickInner && r <= tickOuter)
                    {
                        col = Color.white;
                    }
                }

                // Small dark hub cap center dot
                if (r < 7.5f)
                    col = Color.Lerp(col, new Color(0.85f, 0.22f, 0.20f, 1f), Mathf.Clamp01(7.5f - r));

                col.a *= outerMask;
                px[y * size + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Crisp tapered red speedometer needle pointing straight UP (12 o'clock) from center
    private static Texture2D MakeSpeedoNeedleTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float tipY = size * 0.43f;
        float tailY = -size * 0.08f;

        Color redNeedle = new Color(0.96f, 0.24f, 0.20f, 1f);
        for (int y = 0; y < size; y++)
        {
            float dy = y + 0.5f - c;
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - c);
                if (dy >= tailY && dy <= tipY)
                {
                    float t = (dy - tailY) / (tipY - tailY);
                    float halfW = Mathf.Lerp(4.2f, 0.9f, t);
                    float a = Mathf.Clamp01(halfW - dx + 0.6f);
                    px[y * size + x] = a > 0.001f ? new Color(redNeedle.r, redNeedle.g, redNeedle.b, a) : Color.clear;
                }
                else px[y * size + x] = Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakePauseIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                float d1 = RoundedBoxSDF(p - new Vector2(-size * 0.14f, 0f), new Vector2(size * 0.08f, size * 0.27f), 3f);
                float d2 = RoundedBoxSDF(p - new Vector2(size * 0.14f, 0f), new Vector2(size * 0.08f, size * 0.27f), 3f);
                float a = Mathf.Clamp01(0.6f - Mathf.Min(d1, d2));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Crisp clean white stopwatch icon matching top-right of reference
    private static Texture2D MakeStopwatchIconTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        float c = size * 0.5f;
        float cy = size * 0.45f;
        float rOuter = size * 0.34f;
        float rInner = size * 0.27f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c;
                float dy = y + 0.5f - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                bool ring = r <= rOuter && r >= rInner;
                // Top crown stem & button
                bool stem = Mathf.Abs(dx) <= size * 0.045f && dy >= rOuter - 2f && dy <= rOuter + size * 0.08f;
                bool cap = Mathf.Abs(dx) <= size * 0.12f && dy >= rOuter + size * 0.06f && dy <= rOuter + size * 0.12f;
                // Side angled pusher
                float rotX = dx * 0.707f + dy * 0.707f;
                float rotY = -dx * 0.707f + dy * 0.707f;
                bool pusher = Mathf.Abs(rotY) <= size * 0.045f && rotX >= rOuter - 1f && rotX <= rOuter + size * 0.08f;
                // Clock hands (12 o'clock + 2 o'clock)
                bool handV = Mathf.Abs(dx) <= size * 0.032f && dy >= -2f && dy <= size * 0.18f;
                bool handD = Mathf.Abs(dy - dx * 0.75f) <= size * 0.032f && dx >= -1f && dx <= size * 0.13f && dy >= -1f;
                bool dot = r <= size * 0.05f;

                px[y * size + x] = (ring || stem || cap || pusher || handV || handD || dot) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Filled rounded warning triangle with crisp dark cutout '!' (exact match to top-center in reference!)
    private static Texture2D MakeFilledWarningTriTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float maxW = Mathf.Lerp(0.84f, 0f, (ny + 0.72f) / 1.48f);
                bool inTri = ny >= -0.72f && ny <= 0.76f && nx <= maxW;
                bool cutBar = nx <= 0.085f && ny >= -0.18f && ny <= 0.34f;
                bool cutDot = nx <= 0.085f && ny >= -0.50f && ny <= -0.32f;

                if (inTri && !cutBar && !cutDot)
                    px[y * size + x] = Color.white;
                else
                    px[y * size + x] = Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeChevronTex(int size, bool pointLeft)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                if (!pointLeft) nx = -nx;
                // '<' shape: apex at (-0.32, 0), arms going to (+0.32, +-0.64)
                float lineX = -0.32f + ny;
                float dist = Mathf.Abs(nx - lineX);
                bool inArm = ny <= 0.64f && dist <= 0.13f;
                float a = inArm ? Mathf.Clamp01((0.13f - dist) * 14f) : 0f;
                px[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCleanShieldTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float maxW = ny >= 0f ? 0.62f : Mathf.Lerp(0.62f, 0f, Mathf.Pow(-ny / 0.78f, 1.3f));
                bool outer = ny <= 0.68f && ny >= -0.78f && nx <= maxW;
                px[y * size + x] = outer ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCleanBoostTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float c1 = ny + nx * 0.9f;
                float c2 = (ny + 0.48f) + nx * 0.9f;
                bool inC = nx < 0.70f && ((c1 >= 0.34f && c1 <= 0.64f) || (c2 >= 0.34f && c2 <= 0.64f));
                px[y * size + x] = inC ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // =========================================================================
    // 3. Build Clean Minimal Sea UI in GameScene.unity
    // =========================================================================

    private static void BuildSceneSeaUI()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        DisableIfPresent(scene, "Canvas", "Legacy_Canvas_Disabled");
        DisableIfPresent(scene, "Legacy_Canvas_Disabled", null);
        DisableIfPresent(scene, "UI Manager", null);
        DisableIfPresent(scene, "GameDurationProgress", null);

        GameObject oldSeaCanvas = FindRootOrChild(scene, "Sea_Canvas");
        if (oldSeaCanvas != null)
            UnityEngine.Object.DestroyImmediate(oldSeaCanvas);

        GameObject canvasObj = new GameObject("Sea_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.layer = 5;

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        SeaUIController ctrl = canvasObj.AddComponent<SeaUIController>();
        SerializedObject so = new SerializedObject(ctrl);

        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        SaveManager sm = UnityEngine.Object.FindFirstObjectByType<SaveManager>();
        WorldMovementManager wm = UnityEngine.Object.FindFirstObjectByType<WorldMovementManager>();
        DifficultyManager dm = UnityEngine.Object.FindFirstObjectByType<DifficultyManager>();
        CameraTransitionController ct = UnityEngine.Object.FindFirstObjectByType<CameraTransitionController>();
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        GameAudioController ac = UnityEngine.Object.FindFirstObjectByType<GameAudioController>();

        so.FindProperty("gameManager").objectReferenceValue = gm;
        so.FindProperty("saveManager").objectReferenceValue = sm;
        so.FindProperty("worldMovement").objectReferenceValue = wm;
        so.FindProperty("difficultyManager").objectReferenceValue = dm;
        so.FindProperty("cameraTransition").objectReferenceValue = ct;
        so.FindProperty("playerController").objectReferenceValue = pc;
        so.FindProperty("audioController").objectReferenceValue = ac;

        BuildMinimalStartPanel(canvasObj.transform, so);
        BuildReferenceGameplayHUD(canvasObj.transform, so, pc);
        BuildMinimalPausePanel(canvasObj.transform, so);
        BuildMinimalEndPanel(canvasObj.transform, so);
        BuildRecordsPanel(canvasObj.transform, so);

        so.ApplyModifiedPropertiesWithoutUndo();
        SetLayerRecursive(canvasObj, 5);

        // Sync Time-Trial mission settings in GameScene.unity
        ApplyTimeTrialSceneSettings(gm, dm);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Built and saved clean minimal Time-Trial Sea_Canvas + Leaderboard in GameScene.unity.");
    }

    private static void ApplyTimeTrialSceneSettings(GameManager gm, DifficultyManager dm)
    {
        if (gm != null)
        {
            SerializedObject gso = new SerializedObject(gm);
            gso.FindProperty("gameDuration").floatValue = 75f;
            SerializedProperty pDist = gso.FindProperty("targetCourseWorldDistance");
            if (pDist != null) pDist.floatValue = 856f;
            gso.ApplyModifiedPropertiesWithoutUndo();
        }

        if (dm != null)
        {
            SerializedObject dso = new SerializedObject(dm);
            SerializedProperty pCoins = dso.FindProperty("enableCoins");
            if (pCoins != null) pCoins.boolValue = false;
            dso.FindProperty("startWithShield").boolValue = true;
            dso.FindProperty("startWithSpeedPowerUp").boolValue = true;
            dso.FindProperty("speedPowerUpEnableScore").intValue = 0;
            dso.FindProperty("easyBaseSpeed").floatValue = 11.2f;
            dso.FindProperty("easyMaxSpeed").floatValue = 12.6f;
            dso.FindProperty("normalBaseSpeed").floatValue = 11.8f;
            dso.FindProperty("normalMaxSpeed").floatValue = 13.4f;
            dso.FindProperty("hardBaseSpeed").floatValue = 12.6f;
            dso.FindProperty("hardMaxSpeed").floatValue = 14.4f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        SpeedPowerUpController spc = UnityEngine.Object.FindFirstObjectByType<SpeedPowerUpController>();
        if (spc != null)
        {
            SerializedObject sso = new SerializedObject(spc);
            sso.FindProperty("duration").floatValue = 6f;
            SerializedProperty pMax = sso.FindProperty("maxDuration");
            if (pMax != null) pMax.floatValue = 15f;
            sso.FindProperty("speedMultiplier").floatValue = 1.90f;
            sso.FindProperty("bonusScore").intValue = 0;
            sso.FindProperty("speedTransitionDuration").floatValue = 0.35f;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        ShieldController shc = UnityEngine.Object.FindFirstObjectByType<ShieldController>();
        if (shc != null)
        {
            SerializedObject shso = new SerializedObject(shc);
            shso.FindProperty("shieldDuration").floatValue = 6f;
            SerializedProperty pMax = shso.FindProperty("maxDuration");
            if (pMax != null) pMax.floatValue = 15f;
            shso.ApplyModifiedPropertiesWithoutUndo();
        }

        PlaneCameraController pcc = UnityEngine.Object.FindFirstObjectByType<PlaneCameraController>();
        if (pcc != null)
        {
            SerializedObject cso = new SerializedObject(pcc);
            cso.FindProperty("speedFOV").floatValue = 74f;
            cso.ApplyModifiedPropertiesWithoutUndo();
        }

        SeaWorldCurvatureController curve = UnityEngine.Object.FindFirstObjectByType<SeaWorldCurvatureController>();
        if (curve != null)
        {
            SerializedObject cuso = new SerializedObject(curve);
            SerializedProperty pAmp = cuso.FindProperty("curveAmplitude");
            if (pAmp != null) pAmp.floatValue = 17f;
            SerializedProperty pStart = cuso.FindProperty("curveStartS");
            if (pStart != null) pStart.floatValue = 18f;
            SerializedProperty pLen = cuso.FindProperty("curveLength");
            if (pLen != null) pLen.floatValue = 740f;
            SerializedProperty pHalf = cuso.FindProperty("halfCycles");
            if (pHalf != null) pHalf.floatValue = 2.5f;
            cuso.ApplyModifiedPropertiesWithoutUndo();
        }

        CameraTransitionController camTrans = UnityEngine.Object.FindFirstObjectByType<CameraTransitionController>();
        if (camTrans != null)
        {
            Sprite logo2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Logo/Logo2.png");
            SerializedObject ctso = new SerializedObject(camTrans);
            SerializedProperty pLogo = ctso.FindProperty("transitionLogoSprite");
            if (pLogo != null && logo2 != null)
                pLogo.objectReferenceValue = logo2;
            SerializedProperty pSize = ctso.FindProperty("transitionLogoSize");
            if (pSize != null)
                pSize.vector2Value = new Vector2(640f, 250f);
            ctso.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // -------------------------------------------------------------------------
    // Start Screen — AAA Naval Port Showcase (Open-Ocean Center, Glass Perimeter)
    // -------------------------------------------------------------------------

    private static void BuildMinimalStartPanel(Transform parent, SerializedObject so)
    {
        GameObject root = CreateStretchPanel("StartPanel", parent);
        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        so.FindProperty("startPanel").objectReferenceValue = root;
        so.FindProperty("startCanvasGroup").objectReferenceValue = cg;

        Color IceCyan = new Color(0.24f, 0.80f, 0.98f, 1f);

        // 1. TOP-LEFT: Unified Glass Best Time Wing + Leaderboard Button (exact HUD language)
        GameObject bestPill = CreateSprite("BestTimePill", root.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -24f), new Vector2(226f, 72f), sprHudWingLeft, PureWhite, Image.Type.Simple);
        CreateSprite("LeftGoldTick", bestPill.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(10f, 0f), new Vector2(3.5f, 38f), sprWhite, SignalYellow, Image.Type.Simple);
        CreateSprite("TrophyIcon", bestPill.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(40f, 0f), new Vector2(30f, 30f), sprIconTrophy, SignalYellow, Image.Type.Simple);
        CreateRTLText(bestPill.transform, "BestLabel", "بهترین رکورد", fontBold, 15.5f,
            new Vector2(20f, 16f), new Vector2(142f, 22f), SoftWhite, TextAlignmentOptions.Center);
        TMP_Text bestVal = CreatePlainText(bestPill.transform, "BestVal", "--:--", fontBlack, 25f,
            new Vector2(20f, -15f), new Vector2(148f, 32f), SignalYellow, TextAlignmentOptions.Center);
        so.FindProperty("startBestTimeText").objectReferenceValue = bestVal;

        GameObject lbBtnObj = CreateSprite("LeaderboardButton", root.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(264f, -24f), new Vector2(208f, 72f), sprBtnGlass, PureWhite, Image.Type.Sliced);
        lbBtnObj.GetComponent<Image>().raycastTarget = true;
        Button lbBtn = lbBtnObj.AddComponent<Button>();
        lbBtn.transition = Selectable.Transition.None;
        CreateSprite("LbAccent", lbBtnObj.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 5f), new Vector2(118f, 3f), sprWhite, SignalYellow, Image.Type.Simple);
        CreateRTLText(lbBtnObj.transform, "LbLabel", "جدول رکوردها", fontExtraBold, 19.5f,
            new Vector2(0f, 2f), new Vector2(180f, 34f), PureWhite, TextAlignmentOptions.Center);
        so.FindProperty("startLeaderboardButton").objectReferenceValue = lbBtn;

        // 1b. TOP-CENTER: Official TopVision.ir Studio Emblem (centered cleanly between Leaderboard & Game Title)
        const string topVisionLogoPath = "Assets/UI/Logo/Futuristic TopVision.ir Tech Emblem.png";
        TextureImporter logoImp = AssetImporter.GetAtPath(topVisionLogoPath) as TextureImporter;
        if (logoImp != null)
        {
            bool dirty = false;
            if (logoImp.textureType != TextureImporterType.Sprite) { logoImp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (logoImp.spriteImportMode != SpriteImportMode.Single) { logoImp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (logoImp.mipmapEnabled) { logoImp.mipmapEnabled = false; dirty = true; }
            if (logoImp.maxTextureSize > 1024) { logoImp.maxTextureSize = 1024; dirty = true; }
            TextureImporterPlatformSettings webglLogo = logoImp.GetPlatformTextureSettings("WebGL");
            if (!webglLogo.overridden || webglLogo.maxTextureSize != 1024)
            {
                webglLogo.overridden = true;
                webglLogo.maxTextureSize = 1024;
                webglLogo.textureCompression = TextureImporterCompression.CompressedHQ;
                logoImp.SetPlatformTextureSettings(webglLogo);
                dirty = true;
            }
            if (dirty) logoImp.SaveAndReimport();
        }
        Sprite topVisionSprite = AssetDatabase.LoadAssetAtPath<Sprite>(topVisionLogoPath);
        if (topVisionSprite == null)
            topVisionSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Logo/Logo2.png");

        if (topVisionSprite != null)
        {
            GameObject brandZone = CreateSprite("TopVisionBrandBackdrop", root.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(360f, 108f), sprBannerFade, new Color(0.03f, 0.09f, 0.16f, 0.42f), Image.Type.Simple);

            GameObject brandLogoObj = CreateSprite("TopVisionLogo", brandZone.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(304f, 100f), topVisionSprite, PureWhite, Image.Type.Simple);
            Image brandLogoImg = brandLogoObj.GetComponent<Image>();
            brandLogoImg.preserveAspect = true;
            brandLogoImg.raycastTarget = false;
        }

        // 2. TOP-RIGHT: Authoritative Naval Title Lockup (soft horizon vignette, zero heavy box)
        GameObject titleZone = CreateSprite("TitleZone", root.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -18f), new Vector2(510f, 114f), sprBannerFade, new Color(0.04f, 0.11f, 0.19f, 0.64f), Image.Type.Simple);
        CreateRTLText(titleZone.transform, "GameTitle", "شکارچی هرمز", fontBlack, 50f,
            new Vector2(-24f, 16f), new Vector2(440f, 60f), PureWhite, TextAlignmentOptions.Right);
        // Dual-tone tactical gold + ice-cyan rule
        CreateSprite("TitleGoldRule", titleZone.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-46f, -16f), new Vector2(96f, 3.5f), sprWhite, SignalYellow, Image.Type.Simple);
        CreateSprite("TitleCyanRule", titleZone.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-148f, -16f), new Vector2(38f, 3.5f), sprWhite, IceCyan, Image.Type.Simple);
        CreateRTLText(titleZone.transform, "GameSub", "نبرد در دریا", fontBold, 20f,
            new Vector2(-24f, -38f), new Vector2(440f, 28f), SoftWhite, TextAlignmentOptions.Right);

        // 3. BOTTOM-RIGHT: AAA 4-Vessel Showcase Deck (2x2 Grid) + Unified Segmented Glass Difficulty Rail
        GameObject rightPanel = new GameObject("BottomRightSelector", typeof(RectTransform));
        rightPanel.transform.SetParent(root.transform, false);
        RectTransform rrt = rightPanel.GetComponent<RectTransform>();
        rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(1f, 0f);
        rrt.anchoredPosition = new Vector2(-32f, 24f);
        rrt.sizeDelta = new Vector2(700f, 304f);

        // Clean section header with glowing cyan indicator pip
        CreateSprite("VesselPip", rightPanel.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-10f, -12f), new Vector2(8f, 8f), sprDot, IceCyan, Image.Type.Simple);
        CreateRTLText(rightPanel.transform, "VesselCaption", "انتخاب شناور عملیاتی", fontExtraBold, 17f,
            new Vector2(-24f, 139f), new Vector2(640f, 24f), SoftWhite, TextAlignmentOptions.Right);

        Vector2 cardSize = new Vector2(336f, 94f);

        // Row 1 Right (RTL #1): طارق (قایق تندرو)
        CreateMenuVesselCard(rightPanel.transform, "Card_Taregh", "طارق", "تندرو سبک · دریفت و پرش روی موج", sprIconSpeedboat,
            "چابکی", 0.96f, "سرعت", 0.92f,
            new Vector2(174f, 77f), cardSize,
            out Button boatBtn, out Image boatBg, out Image boatAcc, out Image boatIcon, out TMP_Text boatTitle, out TMP_Text boatSub);
        so.FindProperty("speedboatCardButton").objectReferenceValue = boatBtn;
        so.FindProperty("speedboatCardBg").objectReferenceValue = boatBg;
        so.FindProperty("speedboatCardAccent").objectReferenceValue = boatAcc;
        so.FindProperty("speedboatCardIcon").objectReferenceValue = boatIcon;
        so.FindProperty("speedboatCardTitle").objectReferenceValue = boatTitle;
        so.FindProperty("speedboatCardSub").objectReferenceValue = boatSub;

        // Row 1 Left (RTL #2): حیدر ۱۱۰
        CreateMenuVesselCard(rightPanel.transform, "Card_Heydar110", "حیدر ۱۱۰", "کاتاماران بالدار · پرواز روی آب", sprIconSpeedboat,
            "سرعت", 1.00f, "چابکی", 0.88f,
            new Vector2(-174f, 77f), cardSize,
            out Button heydarBtn, out Image heydarBg, out Image heydarAcc, out Image heydarIcon, out TMP_Text heydarTitle, out TMP_Text heydarSub);
        so.FindProperty("heydarCardButton").objectReferenceValue = heydarBtn;
        so.FindProperty("heydarCardBg").objectReferenceValue = heydarBg;
        so.FindProperty("heydarCardAccent").objectReferenceValue = heydarAcc;
        so.FindProperty("heydarCardIcon").objectReferenceValue = heydarIcon;
        so.FindProperty("heydarCardTitle").objectReferenceValue = heydarTitle;
        so.FindProperty("heydarCardSub").objectReferenceValue = heydarSub;

        // Row 2 Right (RTL #3): آذرخش
        CreateMenuVesselCard(rightPanel.transform, "Card_Azarakhsh", "آذرخش", "گشتی موشکی · مانور سنگین و متعادل", sprIconUSV,
            "پایداری", 0.88f, "سرعت", 0.86f,
            new Vector2(174f, -25f), cardSize,
            out Button azarakhshBtn, out Image azarakhshBg, out Image azarakhshAcc, out Image azarakhshIcon, out TMP_Text azarakhshTitle, out TMP_Text azarakhshSub);
        so.FindProperty("azarakhshCardButton").objectReferenceValue = azarakhshBtn;
        so.FindProperty("azarakhshCardBg").objectReferenceValue = azarakhshBg;
        so.FindProperty("azarakhshCardAccent").objectReferenceValue = azarakhshAcc;
        so.FindProperty("azarakhshCardIcon").objectReferenceValue = azarakhshIcon;
        so.FindProperty("azarakhshCardTitle").objectReferenceValue = azarakhshTitle;
        so.FindProperty("azarakhshCardSub").objectReferenceValue = azarakhshSub;

        // Row 2 Left (RTL #4): ابومهدی مهندس
        CreateMenuVesselCard(rightPanel.transform, "Card_Almohandes", "ابومهدی مهندس", "ناوچه موج‌شکن · زره سنگین", sprIconUSV,
            "زره", 0.98f, "سرعت", 0.80f,
            new Vector2(-174f, -25f), cardSize,
            out Button usvBtn, out Image usvBg, out Image usvAcc, out Image usvIcon, out TMP_Text usvTitle, out TMP_Text usvSub);
        so.FindProperty("usvCardButton").objectReferenceValue = usvBtn;
        so.FindProperty("usvCardBg").objectReferenceValue = usvBg;
        so.FindProperty("usvCardAccent").objectReferenceValue = usvAcc;
        so.FindProperty("usvCardIcon").objectReferenceValue = usvIcon;
        so.FindProperty("usvCardTitle").objectReferenceValue = usvTitle;
        so.FindProperty("usvCardSub").objectReferenceValue = usvSub;

        // Unified Segmented Glass Difficulty Selector Rail (modern console aesthetic)
        CreateRTLText(rightPanel.transform, "DiffCaption", "درجه سختی:", fontBold, 17f,
            new Vector2(280f, -112f), new Vector2(124f, 32f), SoftWhite, TextAlignmentOptions.Right);

        GameObject diffRail = CreateSprite("DifficultyRail", rightPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-68f, -112f), new Vector2(548f, 50f), sprSegmentRail, PureWhite, Image.Type.Sliced);

        CreatePillButton(diffRail.transform, "Diff_Easy", "آسان", fontExtraBold, 19f,
            new Vector2(178f, 0f), new Vector2(174f, 40f), sprSegmentPill, new Color(1f, 1f, 1f, 0.01f), SoftWhite,
            out Button easyBtn, out Image easyBg, out TMP_Text easyLbl);
        CreatePillButton(diffRail.transform, "Diff_Normal", "متوسط", fontExtraBold, 19f,
            new Vector2(0f, 0f), new Vector2(174f, 40f), sprSegmentPill, SignalYellow, DarkSlateInk,
            out Button normBtn, out Image normBg, out TMP_Text normLbl);
        CreatePillButton(diffRail.transform, "Diff_Hard", "سخت", fontExtraBold, 19f,
            new Vector2(-178f, 0f), new Vector2(174f, 40f), sprSegmentPill, new Color(1f, 1f, 1f, 0.01f), SoftWhite,
            out Button hardBtn, out Image hardBg, out TMP_Text hardLbl);

        so.FindProperty("easyButton").objectReferenceValue = easyBtn;
        so.FindProperty("normalButton").objectReferenceValue = normBtn;
        so.FindProperty("hardButton").objectReferenceValue = hardBtn;
        so.FindProperty("easyBg").objectReferenceValue = easyBg;
        so.FindProperty("normalBg").objectReferenceValue = normBg;
        so.FindProperty("hardBg").objectReferenceValue = hardBg;
        so.FindProperty("easyLabel").objectReferenceValue = easyLbl;
        so.FindProperty("normalLabel").objectReferenceValue = normLbl;
        so.FindProperty("hardLabel").objectReferenceValue = hardLbl;

        // 4. BOTTOM-LEFT: Weather Mode Selector Rail + Confident Metallic-Gold Launch Button + CV Wheel Hint
        //    Clean frosted marine glass segmented rail sitting directly above StartButton (100% clear of Top-Left Webcam PIP!)
        GameObject weatherGroup = new GameObject("WeatherSelectorGroup", typeof(RectTransform));
        weatherGroup.transform.SetParent(root.transform, false);
        RectTransform wrt = weatherGroup.GetComponent<RectTransform>();
        wrt.anchorMin = wrt.anchorMax = wrt.pivot = new Vector2(0f, 0f);
        wrt.anchoredPosition = new Vector2(32f, 156f);
        wrt.sizeDelta = new Vector2(336f, 80f);

        CreateSprite("WeatherPip", weatherGroup.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-8f, -12f), new Vector2(8f, 8f), sprDot, IceCyan, Image.Type.Simple);
        CreateRTLText(weatherGroup.transform, "WeatherCaption", "شرایط آب و هوایی", fontExtraBold, 16f,
            new Vector2(-12f, 28f), new Vector2(300f, 24f), SoftWhite, TextAlignmentOptions.Right);

        GameObject weatherRail = CreateSprite("WeatherRail", weatherGroup.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(336f, 48f), sprSegmentRail, PureWhite, Image.Type.Sliced);

        CreatePillButton(weatherRail.transform, "Weather_Stormy", "طوفانی", fontExtraBold, 18.5f,
            new Vector2(81f, 0f), new Vector2(160f, 38f), sprSegmentPill, SignalYellow, DarkSlateInk,
            out Button stormyBtn, out Image stormyBg, out TMP_Text stormyLbl);
        CreatePillButton(weatherRail.transform, "Weather_Sunny", "روز آفتابی", fontExtraBold, 18.5f,
            new Vector2(-81f, 0f), new Vector2(160f, 38f), sprSegmentPill, new Color(1f, 1f, 1f, 0.01f), SoftWhite,
            out Button sunnyBtn, out Image sunnyBg, out TMP_Text sunnyLbl);

        so.FindProperty("weatherStormyButton").objectReferenceValue = stormyBtn;
        so.FindProperty("weatherSunnyButton").objectReferenceValue = sunnyBtn;
        so.FindProperty("weatherStormyBg").objectReferenceValue = stormyBg;
        so.FindProperty("weatherSunnyBg").objectReferenceValue = sunnyBg;
        so.FindProperty("weatherStormyLabel").objectReferenceValue = stormyLbl;
        so.FindProperty("weatherSunnyLabel").objectReferenceValue = sunnyLbl;

        GameObject launchObj = CreateSprite("StartButton", root.transform,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(32f, 66f), new Vector2(336f, 78f), sprBtnGold, PureWhite, Image.Type.Sliced);
        launchObj.GetComponent<Image>().raycastTarget = true;
        Button launchBtn = launchObj.AddComponent<Button>();
        launchBtn.transition = Selectable.Transition.None;

        CreateSprite("PlayIcon", launchObj.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(48f, 0f), new Vector2(28f, 28f), sprIconPlay, DarkSlateInk, Image.Type.Simple);
        CreateRTLText(launchObj.transform, "Label", "شروع ماموریت", fontBlack, 29f,
            new Vector2(18f, 0f), new Vector2(236f, 46f), DarkSlateInk, TextAlignmentOptions.Center);
        so.FindProperty("launchButton").objectReferenceValue = launchBtn;

        // Subtle glass CV steering hint strip tucked right beneath Launch Button
        GameObject hintPill = CreateSprite("ControlsHintPill", root.transform,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(32f, 26f), new Vector2(336f, 32f), sprBtnGlass, PureWhite, Image.Type.Sliced);
        CreateRTLText(hintPill.transform, "ControlsHint", "هدایت با فرمون دست (دوربین)  •  شروع: Space", fontBold, 14f,
            Vector2.zero, new Vector2(322f, 24f), SoftWhite, TextAlignmentOptions.Center);
    }

    private static void CreateMenuVesselCard(
        Transform parent, string name, string titleText, string subText, Sprite iconSprite,
        string statALabel, float statAVal, string statBLabel, float statBVal,
        Vector2 pos, Vector2 size,
        out Button button, out Image bg, out Image accentBar, out Image icon, out TMP_Text title, out TMP_Text sub)
    {
        Color IceCyan = new Color(0.24f, 0.80f, 0.98f, 1f);

        GameObject obj = CreateSprite(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, size, sprVesselCard, PureWhite, Image.Type.Simple);
        bg = obj.GetComponent<Image>();
        bg.raycastTarget = true;

        button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        // Sleek 4px vertical glowing selection edge on the right side (RTL primary edge)
        GameObject accObj = CreateSprite("AccentBar", obj.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-4f, 11f), new Vector2(4.5f, 44f), sprWhite, SignalYellow, Image.Type.Simple);
        accentBar = accObj.GetComponent<Image>();

        // Clean vessel silhouette icon in upper-left showcase area
        GameObject iconObj = CreateSprite("VesselIcon", obj.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(42f, 14f), new Vector2(42f, 42f), iconSprite, PureWhite, Image.Type.Simple);
        icon = iconObj.GetComponent<Image>();

        // Title & role descriptor on upper-right
        title = CreateRTLText(obj.transform, "Title", titleText, fontBlack, 21f,
            new Vector2(24f, 23f), new Vector2(224f, 28f), PureWhite, TextAlignmentOptions.Right);
        sub = CreateRTLText(obj.transform, "Sub", subText, fontBold, 13.5f,
            new Vector2(24f, 1f), new Vector2(224f, 20f), SoftWhite, TextAlignmentOptions.Right);

        // Bottom recessed tray: 2 sleek tactical performance micro-bars (Modern Warships / Hydro Thunder touch!)
        CreateCardMiniStat(obj.transform, "StatA", statALabel, statAVal, IceCyan, new Vector2(78f, -31f));
        CreateCardMiniStat(obj.transform, "StatB", statBLabel, statBVal, SignalYellow, new Vector2(-84f, -31f));
    }

    private static void CreateCardMiniStat(Transform parent, string name, string label, float fillRatio, Color barColor, Vector2 pos)
    {
        GameObject grp = new GameObject(name, typeof(RectTransform));
        grp.transform.SetParent(parent, false);
        RectTransform rt = grp.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(142f, 24f);

        CreateRTLText(grp.transform, "Lbl", label, fontBold, 12.5f,
            new Vector2(44f, 0f), new Vector2(52f, 20f), SoftWhite, TextAlignmentOptions.Right);

        GameObject track = CreateSprite("Track", grp.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-24f, 0f), new Vector2(78f, 6f), sprWhite, new Color(1f, 1f, 1f, 0.14f), Image.Type.Simple);

        GameObject fill = CreateStretchPanel("Fill", track.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = sprWhite;
        fillImg.color = barColor;
        fillImg.raycastTarget = false;
        RectTransform frt = fill.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(1f - Mathf.Clamp01(fillRatio), 0f);
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    // Gameplay HUD — Clean Open-Ocean CV Edition (NO Speedometer / NO Steer Pad!)
    // -------------------------------------------------------------------------

    private static void BuildReferenceGameplayHUD(Transform parent, SerializedObject so, PlaneController pc)
    {
        GameObject root = CreateStretchPanel("GameplayHUD", parent);
        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        root.SetActive(false);
        so.FindProperty("hudPanel").objectReferenceValue = root;
        so.FindProperty("hudCanvasGroup").objectReferenceValue = cg;

        Color IceCyan = new Color(0.24f, 0.80f, 0.98f, 1f);

        // 1. TOP-LEFT: Chamfered Glass Pause Square + Best Record Wing (aligned cleanly at y=-24)
        GameObject pauseObj = CreateSprite("PauseButton", root.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -28f), new Vector2(64f, 64f), sprGlassSquare, PureWhite, Image.Type.Simple);
        pauseObj.GetComponent<Image>().raycastTarget = true;
        Button pauseBtn = pauseObj.AddComponent<Button>();
        pauseBtn.transition = Selectable.Transition.None;
        CreateSprite("PauseIcon", pauseObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(32f, 32f), sprIconPause, PureWhite, Image.Type.Simple);
        so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;

        GameObject bestTimeHudPill = CreateSprite("BestTimePill", root.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(102f, -24f), new Vector2(220f, 72f), sprHudWingLeft, PureWhite, Image.Type.Simple);
        CreateSprite("BestGoldTick", bestTimeHudPill.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(10f, 0f), new Vector2(3.5f, 38f), sprWhite, SignalYellow, Image.Type.Simple);
        CreateSprite("TrophyIcon", bestTimeHudPill.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(38f, 0f), new Vector2(28f, 28f), sprIconTrophy, SignalYellow, Image.Type.Simple);
        CreateRTLText(bestTimeHudPill.transform, "BestHudLabel", "بهترین رکورد", fontBold, 15f,
            new Vector2(18f, 16f), new Vector2(138f, 22f), SoftWhite, TextAlignmentOptions.Center);
        TMP_Text bestHudVal = CreatePlainText(bestTimeHudPill.transform, "BestHudValue", "--:--", fontBlack, 25f,
            new Vector2(18f, -15f), new Vector2(142f, 32f), SignalYellow, TextAlignmentOptions.Center);
        so.FindProperty("hudBestTimeValue").objectReferenceValue = bestHudVal;

        // 2. TOP-CENTER: Hero Digital Tactical Naval Chart Visor (540x76 at y=-24, exact architectural family!)
        GameObject topCenterStrip = CreateSprite("MissionBanner", root.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -24f), new Vector2(540f, 76f), sprBannerFade, Color.clear, Image.Type.Simple);
        so.FindProperty("missionBannerBg").objectReferenceValue = topCenterStrip.GetComponent<Image>();

        // 2a. Progress Group — Matte-Slate Glass Visor + Deep Emerald-Teal ECDIS Chart + Azure Route + Crimson Target
        GameObject progressGroup = CreateStretchPanel("ProgressGroup", topCenterStrip.transform);

        GameObject mapScreen = CreateSprite("TacticalMapBg", progressGroup.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(540f, 76f), sprTacticalMapBg, PureWhite, Image.Type.Simple);
        mapScreen.AddComponent<RectMask2D>();

        // Whisper-subtle feathered radar shimmer strictly inside the lower chart lane
        GameObject sweepObj = CreateSprite("MapSweepBar", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-208f, -11f), new Vector2(72f, 34f), sprMapSweepBar, PureWhite, Image.Type.Simple);

        // Clean Top Telemetry Row (y=+18)
        CreateRTLText(mapScreen.transform, "ProgressLabel", "مسیر تا هدف", fontBold, 14.5f,
            new Vector2(122f, 18f), new Vector2(210f, 22f), new Color(0.88f, 0.96f, 0.95f, 0.92f), TextAlignmentOptions.Right);
        TMP_Text pctTxt = CreatePlainText(mapScreen.transform, "ProgressPercent", "856m  ·  0%", fontExtraBold, 15f,
            new Vector2(-130f, 18f), new Vector2(190f, 22f), new Color(0.49f, 0.83f, 0.99f, 1f), TextAlignmentOptions.Left);

        // Origin Waypoint Dot
        CreateSprite("StartWaypointDot", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-190f, -11f), new Vector2(7f, 7f), sprDot, new Color(0.32f, 0.82f, 1.0f, 0.92f), Image.Type.Simple);

        // Planned Dashed Blue Navigation Track (Left -> Target on Right, width=316)
        GameObject trackBg = CreateSprite("ProgressTrack", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-26f, -11f), new Vector2(316f, 10f), sprMapBlueDashed, PureWhite, Image.Type.Simple);

        // Glowing Electric-Blue Traveled Route Line
        GameObject fillObj = CreateStretchPanel("ProgressFill", trackBg.transform);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = sprMapBlueLine;
        fillImg.color = PureWhite;
        fillImg.type = Image.Type.Simple;
        fillImg.raycastTarget = false;
        RectTransform fillRt = fillObj.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        // Moving Crisp Cyan-White Naval Vessel Chevron along the Blue Route
        GameObject markerObj = CreateSprite("ProgressMarker", trackBg.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-158f, 0f), new Vector2(22f, 22f), sprMapVesselArrow, PureWhite, Image.Type.Simple);

        // Target Node at Right End: Expanding Crimson Radar Ping Rings + Sharp Target Reticle
        Vector2 targetAnchorPos = new Vector2(140f, -11f);
        GameObject pingA = CreateSprite("MapRedPingA", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            targetAnchorPos, new Vector2(32f, 32f), sprMapRedPingRing, new Color(1f, 0.24f, 0.30f, 0.78f), Image.Type.Simple);
        GameObject pingB = CreateSprite("MapRedPingB", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            targetAnchorPos, new Vector2(32f, 32f), sprMapRedPingRing, new Color(1f, 0.24f, 0.30f, 0.78f), Image.Type.Simple);

        CreateSprite("TargetIcon", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            targetAnchorPos, new Vector2(19f, 19f), sprIconTarget, new Color(1.0f, 0.28f, 0.34f, 1f), Image.Type.Simple);

        // Sleek Translucent Dark-Crimson Bordered Glass Target Tag ("هدف" / "حمله!")
        GameObject targetPopup = CreateSprite("TargetRedPopup", mapScreen.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(200f, -11f), new Vector2(64f, 24f), sprMapRedTag, PureWhite, Image.Type.Simple);
        TMP_Text targetPopLbl = CreateRTLText(targetPopup.transform, "TargetPopupText", "هدف", fontExtraBold, 13.5f,
            Vector2.zero, new Vector2(58f, 20f), PureWhite, TextAlignmentOptions.Center);

        so.FindProperty("progressGroup").objectReferenceValue = progressGroup;
        so.FindProperty("progressFill").objectReferenceValue = fillImg;
        so.FindProperty("progressMarker").objectReferenceValue = markerObj.GetComponent<RectTransform>();
        so.FindProperty("progressTrackWidth").floatValue = 316f;
        so.FindProperty("progressPercentText").objectReferenceValue = pctTxt;
        so.FindProperty("mapSweepBar").objectReferenceValue = sweepObj.GetComponent<RectTransform>();
        so.FindProperty("mapRedPingA").objectReferenceValue = pingA.GetComponent<RectTransform>();
        so.FindProperty("mapRedPingAImg").objectReferenceValue = pingA.GetComponent<Image>();
        so.FindProperty("mapRedPingB").objectReferenceValue = pingB.GetComponent<RectTransform>();
        so.FindProperty("mapRedPingBImg").objectReferenceValue = pingB.GetComponent<Image>();
        so.FindProperty("mapTargetPopup").objectReferenceValue = targetPopup.GetComponent<RectTransform>();
        so.FindProperty("mapTargetPopupBg").objectReferenceValue = targetPopup.GetComponent<Image>();
        so.FindProperty("mapTargetPopupLabel").objectReferenceValue = targetPopLbl;

        // 2b. Alert Group — Matching Tapered Visor Alert Housing for Missile / Target-In-Sight
        GameObject alertGroup = CreateStretchPanel("AlertGroup", topCenterStrip.transform);
        GameObject alertBg = CreateSprite("AlertVisorBg", alertGroup.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(540f, 76f), sprAlertVisor, new Color(0.76f, 0.14f, 0.18f, 0.96f), Image.Type.Simple);
        GameObject warnIcon = CreateSprite("AlertIcon", alertGroup.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(88f, 0f), new Vector2(36f, 36f), sprIconWarningTri, SignalYellow, Image.Type.Simple);
        TMP_Text aTitle = CreateRTLText(alertGroup.transform, "AlertTitle", "هشدار:", fontExtraBold, 19f,
            new Vector2(54f, 14f), new Vector2(320f, 24f), SignalYellow, TextAlignmentOptions.Right);
        TMP_Text aBody = CreateRTLText(alertGroup.transform, "AlertBody", "موشک دشمن شلیک شد!", fontBold, 18f,
            new Vector2(54f, -14f), new Vector2(340f, 26f), PureWhite, TextAlignmentOptions.Right);
        alertGroup.SetActive(false);

        so.FindProperty("alertGroup").objectReferenceValue = alertGroup;
        so.FindProperty("alertBgImage").objectReferenceValue = alertBg.GetComponent<Image>();
        so.FindProperty("alertIcon").objectReferenceValue = warnIcon.GetComponent<Image>();
        so.FindProperty("alertTitleText").objectReferenceValue = aTitle;
        so.FindProperty("alertBodyText").objectReferenceValue = aBody;

        // 3. TOP-RIGHT: Mirror-Symmetric Remaining Time Wing (y=-24, exact 72px height)
        GameObject timePill = CreateSprite("TimePill", root.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-28f, -24f), new Vector2(252f, 72f), sprHudWingRight, PureWhite, Image.Type.Simple);
        GameObject timeTick = CreateSprite("TimeEdgeTick", timePill.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-10f, 0f), new Vector2(3.5f, 38f), sprWhite, SignalYellow, Image.Type.Simple);
        CreateSprite("StopwatchIcon", timePill.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(46f, 0f), new Vector2(38f, 38f), sprIconStopwatch, PureWhite, Image.Type.Simple);
        CreateRTLText(timePill.transform, "TimeLabel", "زمان باقی‌مانده", fontBold, 15.5f,
            new Vector2(20f, 16f), new Vector2(150f, 22f), SoftWhite, TextAlignmentOptions.Center);
        TMP_Text timeVal = CreatePlainText(timePill.transform, "TimeValue", "01:15", fontBlack, 29f,
            new Vector2(20f, -15f), new Vector2(146f, 36f), SignalYellow, TextAlignmentOptions.Center);
        so.FindProperty("timerText").objectReferenceValue = timeVal;
        so.FindProperty("timerEdgeAccent").objectReferenceValue = timeTick.GetComponent<Image>();

        // 4. BOTTOM-CENTER: Floating Active-Ability Tactical Chips (ONLY visible while Shield or Boost is active!)
        // Bottom-left & bottom-right stay 100% open ocean for Computer Vision gameplay!
        CreateActivePowerChip(root.transform, "ShieldBadge", "سپر دفاعی", sprPowerChipShield, sprIconShield, IceCyan,
            out GameObject shieldBadge, out Image shieldBg, out Image shieldIcon, out TMP_Text shieldSecTxt, out Image shieldBarFill);
        CreateActivePowerChip(root.transform, "BoostBadge", "افزایش سرعت", sprPowerChipBoost, sprIconBoost, SignalYellow,
            out GameObject boostBadge, out Image boostBg, out Image boostIcon, out TMP_Text boostSecTxt, out Image boostBarFill);

        so.FindProperty("shieldBadge").objectReferenceValue = shieldBadge;
        so.FindProperty("shieldBadgeBg").objectReferenceValue = shieldBg;
        so.FindProperty("shieldBadgeIcon").objectReferenceValue = shieldIcon;
        so.FindProperty("shieldTimerLabel").objectReferenceValue = shieldSecTxt;
        so.FindProperty("shieldTimerBarFill").objectReferenceValue = shieldBarFill;

        so.FindProperty("boostBadge").objectReferenceValue = boostBadge;
        so.FindProperty("boostBadgeBg").objectReferenceValue = boostBg;
        so.FindProperty("boostBadgeIcon").objectReferenceValue = boostIcon;
        so.FindProperty("boostTimerLabel").objectReferenceValue = boostSecTxt;
        so.FindProperty("boostTimerBarFill").objectReferenceValue = boostBarFill;
    }

    private static void CreateActivePowerChip(
        Transform parent, string name, string titleText, Sprite bgSprite, Sprite iconSprite, Color accentColor,
        out GameObject chipObj, out Image bgImg, out Image iconImg, out TMP_Text secLabel, out Image barFillImg)
    {
        chipObj = CreateSprite(name, parent,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(208f, 52f), bgSprite, PureWhite, Image.Type.Simple);
        bgImg = chipObj.GetComponent<Image>();

        GameObject icObj = CreateSprite("Icon", chipObj.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-76f, 4f), new Vector2(26f, 26f), iconSprite, accentColor, Image.Type.Simple);
        iconImg = icObj.GetComponent<Image>();

        secLabel = CreatePlainText(chipObj.transform, "TimerText", "6s", fontBlack, 18f,
            new Vector2(-36f, 4f), new Vector2(48f, 24f), accentColor, TextAlignmentOptions.Left);

        CreateRTLText(chipObj.transform, "Title", titleText, fontExtraBold, 15f,
            new Vector2(40f, 4f), new Vector2(100f, 22f), PureWhite, TextAlignmentOptions.Right);

        // Live smooth draining duration progress bar along bottom edge of chip
        GameObject track = CreateSprite("BarTrack", chipObj.transform,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, Vector2.zero, sprWhite, new Color(1f, 1f, 1f, 0.14f), Image.Type.Simple);
        RectTransform trt = track.GetComponent<RectTransform>();
        trt.offsetMin = new Vector2(12f, 6f);
        trt.offsetMax = new Vector2(-12f, 10f);

        GameObject fill = CreateStretchPanel("BarFill", track.transform);
        barFillImg = fill.AddComponent<Image>();
        barFillImg.sprite = sprWhite;
        barFillImg.color = accentColor;
        barFillImg.raycastTarget = false;

        chipObj.SetActive(false);
    }

    // -------------------------------------------------------------------------
    // Pause & End Panels (Refined Matte Sea-Slate Modal matching HUD aesthetic)
    // -------------------------------------------------------------------------

    private static void BuildMinimalPausePanel(Transform parent, SerializedObject so)
    {
        GameObject overlay = CreateStretchPanel("PausePanel", parent);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.06f, 0.10f, 0.66f);
        overlay.SetActive(false);
        so.FindProperty("pausePanel").objectReferenceValue = overlay;

        GameObject card = CreateSprite("PauseCard", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(460f, 368f), sprModalCard, PureWhite, Image.Type.Sliced);

        CreateSprite("TopAccent", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -18f), new Vector2(76f, 4f), sprWhite, SignalYellow, Image.Type.Simple);

        CreateRTLText(card.transform, "Title", "توقف بازی", fontBlack, 34f, new Vector2(0f, 120f), new Vector2(360f, 46f), PureWhite, TextAlignmentOptions.Center);

        // Resume (metallic gold primary glass button + play icon)
        GameObject resObj = CreateSprite("ResumeBtn", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 36f), new Vector2(336f, 60f), sprBtnGold, PureWhite, Image.Type.Sliced);
        resObj.GetComponent<Image>().raycastTarget = true;
        Button resumeBtn = resObj.AddComponent<Button>();
        resumeBtn.transition = Selectable.Transition.None;
        CreateSprite("Icon", resObj.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(54f, 0f), new Vector2(24f, 24f), sprIconPlay, DarkSlateInk, Image.Type.Simple);
        CreateRTLText(resObj.transform, "Label", "ادامه", fontBlack, 25f, new Vector2(14f, 0f), new Vector2(220f, 40f), DarkSlateInk, TextAlignmentOptions.Center);

        CreatePillButton(card.transform, "RestartBtn", "شروع مجدد", fontExtraBold, 21f, new Vector2(0f, -38f), new Vector2(336f, 56f), sprBtnGlass, PureWhite, PureWhite, out Button restartBtn, out _, out _);
        CreatePillButton(card.transform, "MenuBtn", "منوی اصلی", fontExtraBold, 21f, new Vector2(0f, -110f), new Vector2(336f, 56f), sprBtnGlass, PureWhite, SoftWhite, out Button menuBtn, out _, out _);

        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("pauseRestartButton").objectReferenceValue = restartBtn;
        so.FindProperty("pauseMenuButton").objectReferenceValue = menuBtn;
    }

    private static void BuildMinimalEndPanel(Transform parent, SerializedObject so)
    {
        GameObject overlay = CreateStretchPanel("EndPanel", parent);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.06f, 0.10f, 0.74f);
        overlay.SetActive(false);
        so.FindProperty("endPanel").objectReferenceValue = overlay;

        GameObject card = CreateSprite("EndCard", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(720f, 520f), sprModalCard, PureWhite, Image.Type.Sliced);

        GameObject topAcc = CreateSprite("EndTopAccent", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -18f), new Vector2(96f, 4f), sprWhite, SignalYellow, Image.Type.Simple);
        so.FindProperty("endTopAccent").objectReferenceValue = topAcc.GetComponent<Image>();

        TMP_Text title = CreateRTLText(card.transform, "EndTitle", "ماموریت موفق!", fontBlack, 38f, new Vector2(0f, 192f), new Vector2(580f, 52f), SignalYellow, TextAlignmentOptions.Center);
        TMP_Text sub = CreateRTLText(card.transform, "EndSub", "با موفقیت به ناو هدف رسیدید", fontBold, 19f, new Vector2(0f, 144f), new Vector2(520f, 30f), SoftWhite, TextAlignmentOptions.Center);
        TMP_Text vessel = CreateRTLText(card.transform, "EndVessel", "شناور: قایق تندرو", fontExtraBold, 18f, new Vector2(0f, 110f), new Vector2(360f, 28f), new Color(0.75f, 0.85f, 0.92f, 0.9f), TextAlignmentOptions.Center);

        so.FindProperty("endTitleText").objectReferenceValue = title;
        so.FindProperty("endSubtitleText").objectReferenceValue = sub;
        so.FindProperty("endVesselText").objectReferenceValue = vessel;

        // Clean 3-column Time-Trial Stat Strip (Elapsed Time | Remaining Time | Rank/Best)
        GameObject statStrip = CreateSprite("StatStrip", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 36f), new Vector2(610f, 96f), sprRoundedRect, MatteSlate, Image.Type.Sliced);
        CreateSprite("Div1", statStrip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(102f, 0f), new Vector2(1.5f, 54f), sprWhite, new Color(1f, 1f, 1f, 0.14f), Image.Type.Simple);
        CreateSprite("Div2", statStrip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-102f, 0f), new Vector2(1.5f, 54f), sprWhite, new Color(1f, 1f, 1f, 0.14f), Image.Type.Simple);

        TMP_Text elapsedVal = CreateEndStatColumn(statStrip.transform, "ColElapsed", "زمان مسیر", "00:00.0", new Vector2(204f, 0f), plainValue: true);
        TMP_Text remainVal = CreateEndStatColumn(statStrip.transform, "ColRemaining", "زمان باقی‌مانده", "00:00.0", new Vector2(0f, 0f), plainValue: true);
        TMP_Text rankVal = CreateEndStatColumn(statStrip.transform, "ColRank", "رتبه / رکورد", "--:--", new Vector2(-204f, 0f), plainValue: false);

        so.FindProperty("endElapsedTimeText").objectReferenceValue = elapsedVal;
        so.FindProperty("endRemainingTimeText").objectReferenceValue = remainVal;
        so.FindProperty("endRankText").objectReferenceValue = rankVal;

        // Victory Winner Name Input Strip (clean optional kiosk name registration!)
        GameObject nameGroup = new GameObject("NameEntryGroup", typeof(RectTransform));
        nameGroup.transform.SetParent(card.transform, false);
        RectTransform ngRt = nameGroup.GetComponent<RectTransform>();
        ngRt.anchorMin = ngRt.anchorMax = ngRt.pivot = new Vector2(0.5f, 0.5f);
        ngRt.anchoredPosition = new Vector2(0f, -66f);
        ngRt.sizeDelta = new Vector2(610f, 82f);

        GameObject inputBg = CreateSprite("PlayerNameInput", nameGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(82f, 12f), new Vector2(436f, 50f), sprRoundedRect, new Color(0.05f, 0.11f, 0.18f, 0.94f), Image.Type.Sliced);
        inputBg.GetComponent<Image>().raycastTarget = true;

        GameObject viewport = CreateStretchPanel("TextArea", inputBg.transform);
        RectTransform vpRt = viewport.GetComponent<RectTransform>();
        vpRt.offsetMin = new Vector2(16f, 4f);
        vpRt.offsetMax = new Vector2(-16f, -4f);
        viewport.AddComponent<RectMask2D>();

        GameObject textGo = CreateStretchPanel("Text", viewport.transform);
        TextMeshProUGUI inputText = textGo.AddComponent<TextMeshProUGUI>();
        inputText.font = fontBold;
        inputText.fontSize = 22f;
        inputText.color = PureWhite;
        inputText.alignment = TextAlignmentOptions.Center;

        GameObject phGo = CreateStretchPanel("Placeholder", viewport.transform);
        RTLTextMeshPro phText = phGo.AddComponent<RTLTextMeshPro>();
        phText.font = fontBold;
        phText.Farsi = true;
        phText.PreserveNumbers = false;
        phText.FixTags = true;
        phText.fontSize = 19f;
        phText.color = new Color(0.75f, 0.84f, 0.90f, 0.45f);
        phText.alignment = TextAlignmentOptions.Center;
        phText.raycastTarget = false;
        phText.text = "نام خود را بنویسید...";
        phText.UpdateText();

        TMP_InputField nameInput = inputBg.AddComponent<TMP_InputField>();
        nameInput.textViewport = vpRt;
        nameInput.textComponent = inputText;
        nameInput.placeholder = phText;
        nameInput.characterLimit = 18;
        nameInput.caretColor = SignalYellow;

        CreatePillButton(nameGroup.transform, "SaveNameBtn", "ثبت نام", fontExtraBold, 19f,
            new Vector2(-224f, 12f), new Vector2(158f, 50f), sprBtnGold, PureWhite, DarkSlateInk,
            out Button saveNameBtn, out _, out _);

        TMP_Text saveFeedback = CreateRTLText(nameGroup.transform, "SaveFeedback", "نام خود را وارد کنید (اختیاری)", fontBold, 15f,
            new Vector2(0f, -28f), new Vector2(560f, 24f), new Color(0.76f, 0.84f, 0.90f, 0.85f), TextAlignmentOptions.Center);

        so.FindProperty("endNameEntryGroup").objectReferenceValue = nameGroup;
        so.FindProperty("endPlayerNameInput").objectReferenceValue = nameInput;
        so.FindProperty("endSaveNameButton").objectReferenceValue = saveNameBtn;
        so.FindProperty("endSaveNameFeedback").objectReferenceValue = saveFeedback;

        // Bottom 3-Button Action Row: Play Again (Gold) | Leaderboard (Glass) | Menu (Glass)
        CreatePillButton(card.transform, "PlayAgainBtn", "تلاش مجدد", fontBlack, 22f, new Vector2(204f, -184f), new Vector2(198f, 60f), sprBtnGold, PureWhite, DarkSlateInk, out Button playAgainBtn, out _, out _);
        CreatePillButton(card.transform, "EndLeaderboardBtn", "جدول رکوردها", fontExtraBold, 19.5f, new Vector2(0f, -184f), new Vector2(198f, 60f), sprBtnGlass, PureWhite, SignalYellow, out Button endLbBtn, out _, out _);
        CreatePillButton(card.transform, "ChangeVesselBtn", "منوی اصلی", fontExtraBold, 20f, new Vector2(-204f, -184f), new Vector2(198f, 60f), sprBtnGlass, PureWhite, PureWhite, out Button changeBtn, out _, out _);

        so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
        so.FindProperty("endLeaderboardButton").objectReferenceValue = endLbBtn;
        so.FindProperty("changeVesselButton").objectReferenceValue = changeBtn;
    }

    private static TMP_Text CreateEndStatColumn(Transform parent, string name, string label, string value, Vector2 pos, bool plainValue)
    {
        GameObject col = new GameObject(name, typeof(RectTransform));
        col.transform.SetParent(parent, false);
        RectTransform rt = col.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(192f, 84f);

        CreateRTLText(col.transform, "Label", label, fontBold, 16f, new Vector2(0f, 20f), new Vector2(180f, 24f), SoftWhite, TextAlignmentOptions.Center);
        return plainValue
            ? CreatePlainText(col.transform, "Value", value, fontBlack, 26f, new Vector2(0f, -16f), new Vector2(182f, 36f), SignalYellow, TextAlignmentOptions.Center)
            : CreateRTLText(col.transform, "Value", value, fontBlack, 24f, new Vector2(0f, -16f), new Vector2(182f, 36f), SignalYellow, TextAlignmentOptions.Center);
    }

    // -------------------------------------------------------------------------
    // Time-Trial Leaderboard Page (Top 8 Fastest Runs across Strait of Hormuz)
    // -------------------------------------------------------------------------

    private static void BuildRecordsPanel(Transform parent, SerializedObject so)
    {
        GameObject overlay = CreateStretchPanel("RecordsPanel", parent);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.05f, 0.09f, 0.82f);
        dim.raycastTarget = true;
        overlay.SetActive(false);
        so.FindProperty("recordsPanel").objectReferenceValue = overlay;

        GameObject card = CreateSprite("RecordsCard", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(880f, 670f), sprModalCard, PureWhite, Image.Type.Sliced);

        CreateSprite("TopAccent", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -16f), new Vector2(120f, 4f), sprWhite, SignalYellow, Image.Type.Simple);

        CreateSprite("HeaderTrophy", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(186f, -34f), new Vector2(40f, 40f), sprIconTrophy, SignalYellow, Image.Type.Simple);
        CreateRTLText(card.transform, "RecordsTitle", "جدول رکوردهای برتر", fontBlack, 34f,
            new Vector2(-14f, 278f), new Vector2(420f, 46f), PureWhite, TextAlignmentOptions.Center);
        CreateRTLText(card.transform, "RecordsSub", "سریع‌ترین عبور از تنگه هرمز بر اساس زمان باقی‌مانده", fontBold, 17f,
            new Vector2(0f, 236f), new Vector2(560f, 26f), SoftWhite, TextAlignmentOptions.Center);

        // Table Header Bar (RTL right-to-left: Rank | Name | Vessel | Elapsed | Remaining)
        GameObject hdr = CreateSprite("TableHeader", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 186f), new Vector2(790f, 40f), sprRoundedRect, new Color(0.05f, 0.11f, 0.18f, 0.90f), Image.Type.Sliced);
        CreateRTLText(hdr.transform, "H_Rank", "رتبه", fontExtraBold, 16f, new Vector2(342f, 0f), new Vector2(80f, 28f), SignalYellow, TextAlignmentOptions.Center);
        CreateRTLText(hdr.transform, "H_Name", "نام بازیکن", fontExtraBold, 16f, new Vector2(168f, 0f), new Vector2(220f, 28f), SignalYellow, TextAlignmentOptions.Right);
        CreateRTLText(hdr.transform, "H_Vessel", "شناور", fontExtraBold, 16f, new Vector2(-36f, 0f), new Vector2(140f, 28f), SignalYellow, TextAlignmentOptions.Center);
        CreateRTLText(hdr.transform, "H_Elapsed", "زمان مسیر", fontExtraBold, 16f, new Vector2(-188f, 0f), new Vector2(140f, 28f), SignalYellow, TextAlignmentOptions.Center);
        CreateRTLText(hdr.transform, "H_Remain", "زمان باقی‌مانده", fontExtraBold, 16f, new Vector2(-326f, 0f), new Vector2(140f, 28f), SignalYellow, TextAlignmentOptions.Center);

        // Empty State Message
        TMP_Text emptyTxt = CreateRTLText(card.transform, "EmptyStateText", "هنوز رکوردی ثبت نشده است — ماموریت را با موفقیت به پایان برسانید!", fontBold, 21f,
            new Vector2(0f, 10f), new Vector2(680f, 46f), SoftWhite, TextAlignmentOptions.Center);
        so.FindProperty("recordsEmptyState").objectReferenceValue = emptyTxt.gameObject;

        // 8 Pre-Built Leaderboard Row Slots
        const int maxRows = SeaLeaderboardManager.MaxEntries;
        SerializedProperty pRows = so.FindProperty("recordRows");
        SerializedProperty pBgs = so.FindProperty("recordRowBgs");
        SerializedProperty pRanks = so.FindProperty("recordRankTexts");
        SerializedProperty pNames = so.FindProperty("recordNameTexts");
        SerializedProperty pVessels = so.FindProperty("recordVesselTexts");
        SerializedProperty pElapsed = so.FindProperty("recordElapsedTexts");
        SerializedProperty pRemain = so.FindProperty("recordRemainingTexts");

        pRows.arraySize = maxRows;
        pBgs.arraySize = maxRows;
        pRanks.arraySize = maxRows;
        pNames.arraySize = maxRows;
        pVessels.arraySize = maxRows;
        pElapsed.arraySize = maxRows;
        pRemain.arraySize = maxRows;

        for (int i = 0; i < maxRows; i++)
        {
            float y = 136f - i * 48f;
            GameObject row = CreateSprite($"RecordRow_{i:00}", card.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(790f, 42f), sprRoundedRect, new Color(0.10f, 0.20f, 0.30f, 0.68f), Image.Type.Sliced);

            TMP_Text tRank = CreatePlainText(row.transform, "Rank", $"#{i + 1}", fontBlack, 20f, new Vector2(342f, 0f), new Vector2(80f, 30f), SignalYellow, TextAlignmentOptions.Center);
            TMP_Text tName = CreateRTLText(row.transform, "Name", "بازیکن", fontExtraBold, 19f, new Vector2(168f, 0f), new Vector2(220f, 30f), PureWhite, TextAlignmentOptions.Right);
            TMP_Text tVessel = CreateRTLText(row.transform, "Vessel", "قایق تندرو", fontBold, 17f, new Vector2(-36f, 0f), new Vector2(140f, 28f), SoftWhite, TextAlignmentOptions.Center);
            TMP_Text tElapsed = CreatePlainText(row.transform, "Elapsed", "00:00.0", fontBold, 19f, new Vector2(-188f, 0f), new Vector2(140f, 30f), PureWhite, TextAlignmentOptions.Center);
            TMP_Text tRemain = CreatePlainText(row.transform, "Remaining", "+00:00.0", fontBlack, 20f, new Vector2(-326f, 0f), new Vector2(140f, 30f), SignalYellow, TextAlignmentOptions.Center);

            row.SetActive(false);

            pRows.GetArrayElementAtIndex(i).objectReferenceValue = row;
            pBgs.GetArrayElementAtIndex(i).objectReferenceValue = row.GetComponent<Image>();
            pRanks.GetArrayElementAtIndex(i).objectReferenceValue = tRank;
            pNames.GetArrayElementAtIndex(i).objectReferenceValue = tName;
            pVessels.GetArrayElementAtIndex(i).objectReferenceValue = tVessel;
            pElapsed.GetArrayElementAtIndex(i).objectReferenceValue = tElapsed;
            pRemain.GetArrayElementAtIndex(i).objectReferenceValue = tRemain;
        }

        // Bottom Buttons: Back (Metallic Gold) + Clear Records (Dark Crimson Glass)
        CreatePillButton(card.transform, "RecordsCloseBtn", "بازگشت", fontBlack, 22f,
            new Vector2(128f, -276f), new Vector2(236f, 58f), sprBtnGold, PureWhite, DarkSlateInk,
            out Button closeBtn, out _, out _);
        CreatePillButton(card.transform, "RecordsClearBtn", "پاک‌سازی رکوردها", fontBold, 18f,
            new Vector2(-148f, -276f), new Vector2(216f, 54f), sprBtnGlass, new Color(1.0f, 0.62f, 0.64f, 0.92f), SoftWhite,
            out Button clearBtn, out _, out _);

        so.FindProperty("recordsCloseButton").objectReferenceValue = closeBtn;
        so.FindProperty("recordsClearButton").objectReferenceValue = clearBtn;
    }

    // =========================================================================
    // UI Helpers
    // =========================================================================

    private static void CreatePillButton(
        Transform parent, string name, string text, TMP_FontAsset font, float size,
        Vector2 pos, Vector2 box, Sprite sprite, Color bgColor, Color textColor,
        out Button button, out Image bg, out TMP_Text lbl)
    {
        GameObject obj = CreateSprite(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, box, sprite, bgColor, Image.Type.Sliced);
        bg = obj.GetComponent<Image>();
        bg.raycastTarget = true;
        button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        lbl = CreateRTLText(obj.transform, "Label", text, font, size, Vector2.zero, box - new Vector2(24f, 8f), textColor, TextAlignmentOptions.Center);
    }

    private static GameObject CreateStretchPanel(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return obj;
    }

    private static GameObject CreateSprite(
        string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, Sprite sprite, Color color, Image.Type type)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.type = type;
        img.color = color;
        img.raycastTarget = false;
        return obj;
    }

    private static TMP_Text CreateRTLText(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        RTLTextMeshPro tmp = obj.GetComponent<RTLTextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.Farsi = true;
        tmp.PreserveNumbers = false;
        tmp.FixTags = true;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        tmp.UpdateText();
        return tmp;
    }

    private static TMP_Text CreatePlainText(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    private static void DisableIfPresent(Scene scene, string name, string renameTo)
    {
        GameObject obj = FindRootOrChild(scene, name);
        if (obj == null) return;
        if (!string.IsNullOrEmpty(renameTo)) obj.name = renameTo;
        obj.SetActive(false);
    }

    private static GameObject FindRootOrChild(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform t = FindRecursive(root.transform, name);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform res = FindRecursive(root.GetChild(i), name);
            if (res != null) return res;
        }
        return null;
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
            SetLayerRecursive(obj.transform.GetChild(i).gameObject, layer);
    }
}
