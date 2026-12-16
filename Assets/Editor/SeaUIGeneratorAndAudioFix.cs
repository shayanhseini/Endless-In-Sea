using System;
using System.IO;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 1. Fixes all FMOD audio import errors (removes CompressedInMemory+Vorbis conflicts across all clips).
/// 2. Disables and decouples the legacy flying-game UI from GameScene.
/// 3. Generates the new custom greyscale Tactical Naval UI (Sea_Canvas + SeaUIController).
/// </summary>
public static class SeaUIGeneratorAndAudioFix
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ReportPath = "Temp/sea_ui_audio_report.txt";
    private const string WhiteSpritePath = "Assets/GreyscaleSea/Textures/UIWhite.png";

    private static TMP_FontAsset persianFont;
    private static TMP_FontAsset englishFont;
    private static Sprite whiteSprite;
    private static StringBuilder report;

    [MenuItem("Tools/Endless In Sea/Fix Audio & Build New Greyscale Sea UI")]
    public static void Execute()
    {
        report = new StringBuilder();
        Log("Starting FMOD Audio Fix + Legacy UI Removal + New Greyscale Sea UI Generation...");

        try
        {
            FixAllAudioClips();
            EnsureResources();
            RebuildSceneUI();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("SUCCESS: Audio fixed and new Sea UI built cleanly!");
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
        Debug.Log("[SeaUI&Audio] " + msg);
    }

    // =========================================================================
    // 1. Fix All Audio Importers (Eliminate FMOD_OPENMEMORY_POINT errors)
    // =========================================================================

    private static void FixAllAudioClips()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" });
        int fixedCount = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;

            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;

            bool dirty = false;

            // Default settings -> DecompressOnLoad + Vorbis + preloadAudioData = true
            AudioImporterSampleSettings def = importer.defaultSampleSettings;
            if (def.loadType != AudioClipLoadType.DecompressOnLoad || !def.preloadAudioData || importer.loadInBackground)
            {
                def.loadType = AudioClipLoadType.DecompressOnLoad;
                def.compressionFormat = AudioCompressionFormat.Vorbis;
                def.preloadAudioData = true;
                importer.defaultSampleSettings = def;
                importer.loadInBackground = false;
                dirty = true;
            }

            // Fix WebGL & Standalone overrides if present (CompressedInMemory + Vorbis breaks Unity 6 Editor FMOD)
            string[] platforms = { "WebGL", "Standalone" };
            foreach (string plat in platforms)
            {
                if (importer.ContainsSampleSettingsOverride(plat))
                {
                    AudioImporterSampleSettings ov = importer.GetOverrideSampleSettings(plat);
                    if (ov.loadType != AudioClipLoadType.DecompressOnLoad || !ov.preloadAudioData)
                    {
                        ov.loadType = AudioClipLoadType.DecompressOnLoad;
                        ov.compressionFormat = AudioCompressionFormat.Vorbis;
                        ov.preloadAudioData = true;
                        importer.SetOverrideSampleSettings(plat, ov);
                        dirty = true;
                    }
                }
            }

            if (dirty)
            {
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                fixedCount++;
                Log($"Fixed audio clip import settings: {path}");
            }
        }

        Log($"Audio fix pass complete: {fixedCount}/{guids.Length} clips updated to DecompressOnLoad.");
    }

    // =========================================================================
    // 2. Load Fonts & Ensure Crisp White Sprite for Filled UI Bars
    // =========================================================================

    private static void EnsureResources()
    {
        if (!AssetDatabase.IsValidFolder("Assets/GreyscaleSea"))
            AssetDatabase.CreateFolder("Assets", "GreyscaleSea");
        if (!AssetDatabase.IsValidFolder("Assets/GreyscaleSea/Textures"))
            AssetDatabase.CreateFolder("Assets/GreyscaleSea", "Textures");

        if (!File.Exists(WhiteSpritePath))
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(WhiteSpritePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(WhiteSpritePath, ImportAssetOptions.ForceUpdate);
        }

        TextureImporter ti = AssetImporter.GetAtPath(WhiteSpritePath) as TextureImporter;
        if (ti != null && ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }

        whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
        persianFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RTLTMPro/Fonts/IRANSansMobile Bold SDF Arabic.asset");
        englishFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/Orbitron/Orbitron-Regular SDF.asset");
        if (englishFont == null) englishFont = persianFont;
    }

    // =========================================================================
    // 3. Disable Legacy UI & Build Custom Greyscale Sea UI in GameScene
    // =========================================================================

    private static void RebuildSceneUI()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 3a. Disable & decouple legacy UI completely
        DisableLegacyUI(scene);

        // 3b. Remove previous Sea_Canvas if re-running
        GameObject oldSeaCanvas = FindRootOrChild(scene, "Sea_Canvas");
        if (oldSeaCanvas != null)
            UnityEngine.Object.DestroyImmediate(oldSeaCanvas);

        // 3c. Create Sea_Canvas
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

        // Wire scene manager references
        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        SaveManager sm = UnityEngine.Object.FindFirstObjectByType<SaveManager>();
        WorldMovementManager wm = UnityEngine.Object.FindFirstObjectByType<WorldMovementManager>();
        DifficultyManager dm = UnityEngine.Object.FindFirstObjectByType<DifficultyManager>();
        CameraTransitionController ct = UnityEngine.Object.FindFirstObjectByType<CameraTransitionController>();
        PlaneController pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        GameAudioController ac = UnityEngine.Object.FindFirstObjectByType<GameAudioController>();

        if (gm != null)
        {
            SerializedObject gmso = new SerializedObject(gm);
            SerializedProperty fadeProp = gmso.FindProperty("fadeController");
            if (fadeProp != null) fadeProp.objectReferenceValue = null;
            SerializedProperty autoRestProp = gmso.FindProperty("autoRestartEnabled");
            if (autoRestProp != null) autoRestProp.boolValue = false;
            gmso.ApplyModifiedPropertiesWithoutUndo();
        }

        so.FindProperty("gameManager").objectReferenceValue = gm;
        so.FindProperty("saveManager").objectReferenceValue = sm;
        so.FindProperty("worldMovement").objectReferenceValue = wm;
        so.FindProperty("difficultyManager").objectReferenceValue = dm;
        so.FindProperty("cameraTransition").objectReferenceValue = ct;
        so.FindProperty("playerController").objectReferenceValue = pc;
        if (pc != null)
        {
            so.FindProperty("shieldController").objectReferenceValue = pc.GetComponent<ShieldController>();
            so.FindProperty("speedPowerUpController").objectReferenceValue = pc.GetComponent<SpeedPowerUpController>();
        }
        so.FindProperty("audioController").objectReferenceValue = ac;

        // Build all 4 UI layers
        BuildStartPanel(canvasObj.transform, so);
        BuildGameplayHUD(canvasObj.transform, so);
        BuildPausePanel(canvasObj.transform, so);
        BuildEndPanel(canvasObj.transform, so);

        so.ApplyModifiedPropertiesWithoutUndo();
        SetLayerRecursive(canvasObj, 5);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("Disabled legacy UI and built custom greyscale Sea_Canvas in GameScene.unity.");
    }

    private static void DisableLegacyUI(Scene scene)
    {
        // Old Canvas -> rename and deactivate
        GameObject oldCanvas = FindRootOrChild(scene, "Canvas");
        if (oldCanvas != null)
        {
            oldCanvas.name = "Legacy_Canvas_Disabled";
            oldCanvas.SetActive(false);
            Log("Disabled legacy Canvas -> Legacy_Canvas_Disabled.");
        }

        GameObject alreadyLegacy = FindRootOrChild(scene, "Legacy_Canvas_Disabled");
        if (alreadyLegacy != null)
            alreadyLegacy.SetActive(false);

        // Old UI Manager (UIManager + FadeController)
        GameObject oldUiMgr = FindRootOrChild(scene, "UI Manager");
        if (oldUiMgr != null)
        {
            oldUiMgr.SetActive(false);
            Log("Disabled legacy UI Manager (UIManager & FadeController).");
        }

        // Old GameDurationProgress
        GameObject oldProg = FindRootOrChild(scene, "GameDurationProgress");
        if (oldProg != null)
        {
            oldProg.SetActive(false);
            Log("Disabled legacy GameDurationProgress.");
        }
    }

    // -------------------------------------------------------------------------
    // Start Panel (Open center for 3D vessels, crisp tactical dock at bottom)
    // -------------------------------------------------------------------------

    private static void BuildStartPanel(Transform parent, SerializedObject so)
    {
        GameObject root = CreateStretchPanel("StartPanel", parent);
        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        so.FindProperty("startPanel").objectReferenceValue = root;
        so.FindProperty("startCanvasGroup").objectReferenceValue = cg;

        // Top Header Strip
        GameObject topBar = CreateAnchoredBox("TopHeader", root.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -26f), new Vector2(1820f, 108f), new Color(0.08f, 0.09f, 0.11f, 0.80f));
        CreateAccentLine(topBar.transform, "BottomRule", new Vector2(0f, 0f), new Vector2(1f, 0f), 2f, new Color(0.85f, 0.87f, 0.90f, 0.35f));

        // Title Left/Center
        CreateEnglishText(topBar.transform, "GameTitle", "ENDLESS IN SEA", 42f, FontStyles.Bold,
            new Vector2(0f, 14f), new Vector2(720f, 52f), new Color(0.95f, 0.96f, 0.98f, 1f), TextAlignmentOptions.Center);
        CreatePersianText(topBar.transform, "GameSubtitle", "عملیات دریایی  •  انتخاب شناور و آغاز مأموریت", 22f,
            new Vector2(0f, -28f), new Vector2(720f, 34f), new Color(0.68f, 0.70f, 0.74f, 1f), TextAlignmentOptions.Center);

        // Records on right side of top bar
        TMP_Text bestTxt = CreateEnglishText(topBar.transform, "BestDistance", "BEST  0000 M", 20f, FontStyles.Bold,
            new Vector2(700f, 14f), new Vector2(360f, 32f), new Color(0.90f, 0.92f, 0.94f, 1f), TextAlignmentOptions.Right);
        TMP_Text scoreTxt = CreateEnglishText(topBar.transform, "TotalScore", "SCORE  0000", 17f, FontStyles.Normal,
            new Vector2(700f, -20f), new Vector2(360f, 28f), new Color(0.66f, 0.68f, 0.72f, 1f), TextAlignmentOptions.Right);
        so.FindProperty("startBestDistanceText").objectReferenceValue = bestTxt;
        so.FindProperty("startTotalScoreText").objectReferenceValue = scoreTxt;

        // Bottom Tactical Dock (leaves viewport center clear to view 3D greyscale vessel on the sea!)
        GameObject dock = CreateAnchoredBox("BottomDock", root.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 28f), new Vector2(1140f, 390f), new Color(0.08f, 0.09f, 0.11f, 0.86f));
        CreateAccentLine(dock.transform, "TopRule", new Vector2(0f, 1f), new Vector2(1f, 1f), 3f, new Color(0.92f, 0.94f, 0.96f, 0.55f));

        // 1. Vessel Cards Row
        CreateVesselCard(dock.transform, "Card_USV", "شهپاد  (USV)", "موج‌شکن • پایدار • فرمان‌پذیری دقیق واترجت",
            new Vector2(-270f, 118f), new Vector2(510f, 108f),
            out Button usvBtn, out Image usvBg, out Image usvAcc, out TMP_Text usvTitle, out TMP_Text usvSub);
        so.FindProperty("usvCardButton").objectReferenceValue = usvBtn;
        so.FindProperty("usvCardBg").objectReferenceValue = usvBg;
        so.FindProperty("usvCardAccent").objectReferenceValue = usvAcc;
        so.FindProperty("usvCardTitle").objectReferenceValue = usvTitle;
        so.FindProperty("usvCardSub").objectReferenceValue = usvSub;

        CreateVesselCard(dock.transform, "Card_Speedboat", "قایق تندرو  (SPEEDBOAT)", "سرعت بالا • پیچ تیز با زاویه • دریفت آبی",
            new Vector2(270f, 118f), new Vector2(510f, 108f),
            out Button boatBtn, out Image boatBg, out Image boatAcc, out TMP_Text boatTitle, out TMP_Text boatSub);
        so.FindProperty("speedboatCardButton").objectReferenceValue = boatBtn;
        so.FindProperty("speedboatCardBg").objectReferenceValue = boatBg;
        so.FindProperty("speedboatCardAccent").objectReferenceValue = boatAcc;
        so.FindProperty("speedboatCardTitle").objectReferenceValue = boatTitle;
        so.FindProperty("speedboatCardSub").objectReferenceValue = boatSub;

        // 2. Live Handling Stat Bars Row (3 columns)
        Image spdFill = CreateStatBar(dock.transform, "Stat_Speed", "سرعت / SPEED", new Vector2(-350f, 24f), 300f);
        Image aglFill = CreateStatBar(dock.transform, "Stat_Agility", "چابکی / AGILITY", new Vector2(0f, 24f), 300f);
        Image stbFill = CreateStatBar(dock.transform, "Stat_Stability", "پایداری / STABILITY", new Vector2(350f, 24f), 300f);
        so.FindProperty("speedStatFill").objectReferenceValue = spdFill;
        so.FindProperty("agilityStatFill").objectReferenceValue = aglFill;
        so.FindProperty("stabilityStatFill").objectReferenceValue = stbFill;

        TMP_Text summaryTxt = CreateEnglishText(dock.transform, "VesselSummary",
            "SPEEDBOAT  •  PLANING V-HULL  •  SHARP INWARD CARVE  •  HYDRO-DRIFT", 14f, FontStyles.Normal,
            new Vector2(0f, -20f), new Vector2(1060f, 24f), new Color(0.68f, 0.70f, 0.74f, 1f), TextAlignmentOptions.Center);
        so.FindProperty("vesselSummaryText").objectReferenceValue = summaryTxt;

        // 3. Difficulty + Launch Row
        CreateMinimalButton(dock.transform, "Diff_Easy", "آسان", 22f, new Vector2(-410f, -82f), new Vector2(165f, 56f),
            out Button easyBtn, out Image easyBg, out TMP_Text easyLbl);
        CreateMinimalButton(dock.transform, "Diff_Normal", "متوسط", 22f, new Vector2(-235f, -82f), new Vector2(165f, 56f),
            out Button normBtn, out Image normBg, out TMP_Text normLbl);
        CreateMinimalButton(dock.transform, "Diff_Hard", "سخت", 22f, new Vector2(-60f, -82f), new Vector2(165f, 56f),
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

        // Launch Button (Prominent bright greyscale)
        CreateMinimalButton(dock.transform, "LaunchButton", "شروع عملیات   ▶", 28f, new Vector2(280f, -82f), new Vector2(440f, 64f),
            out Button launchBtn, out Image launchBg, out TMP_Text launchLbl);
        launchBg.color = new Color(0.94f, 0.95f, 0.97f, 1f);
        launchLbl.color = new Color(0.08f, 0.09f, 0.11f, 1f);
        so.FindProperty("launchButton").objectReferenceValue = launchBtn;

        // Controls Hint Footer
        CreatePersianText(dock.transform, "ControlsHint",
            "هدایت چپ و راست:  A / D  یا  کلیدهای جهت   •   تغییر شناور:  1 / 2   •   شروع سریع:  Space", 17f,
            new Vector2(0f, -154f), new Vector2(1060f, 30f), new Color(0.56f, 0.58f, 0.62f, 1f), TextAlignmentOptions.Center);
    }

    // -------------------------------------------------------------------------
    // Gameplay HUD
    // -------------------------------------------------------------------------

    private static void BuildGameplayHUD(Transform parent, SerializedObject so)
    {
        GameObject root = CreateStretchPanel("GameplayHUD", parent);
        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        root.SetActive(false);
        so.FindProperty("hudPanel").objectReferenceValue = root;
        so.FindProperty("hudCanvasGroup").objectReferenceValue = cg;

        // Top-Left Telemetry Card
        GameObject tlCard = CreateAnchoredBox("TelemetryCard", root.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(32f, -28f), new Vector2(360f, 138f), new Color(0.08f, 0.09f, 0.11f, 0.78f));
        CreateAccentLine(tlCard.transform, "LeftRule", new Vector2(0f, 0f), new Vector2(0f, 1f), 4f, new Color(0.90f, 0.92f, 0.95f, 0.9f), vertical: true);

        TMP_Text vesselBadge = CreatePersianText(tlCard.transform, "VesselBadge", "قایق تندرو  |  SPEEDBOAT", 19f,
            new Vector2(8f, 44f), new Vector2(330f, 30f), new Color(0.88f, 0.90f, 0.92f, 1f), TextAlignmentOptions.Left);
        so.FindProperty("hudVesselBadge").objectReferenceValue = vesselBadge;

        // Speed / Dist / Score columns inside card
        CreateEnglishText(tlCard.transform, "LblSpd", "KM/H", 13f, FontStyles.Normal, new Vector2(-108f, 4f), new Vector2(100f, 20f), new Color(0.58f, 0.60f, 0.64f, 1f), TextAlignmentOptions.Center);
        TMP_Text spdVal = CreateEnglishText(tlCard.transform, "SpeedVal", "000", 30f, FontStyles.Bold, new Vector2(-108f, -26f), new Vector2(110f, 40f), Color.white, TextAlignmentOptions.Center);

        CreateEnglishText(tlCard.transform, "LblDist", "DIST (M)", 13f, FontStyles.Normal, new Vector2(4f, 4f), new Vector2(110f, 20f), new Color(0.58f, 0.60f, 0.64f, 1f), TextAlignmentOptions.Center);
        TMP_Text distVal = CreateEnglishText(tlCard.transform, "DistVal", "0000", 30f, FontStyles.Bold, new Vector2(4f, -26f), new Vector2(116f, 40f), Color.white, TextAlignmentOptions.Center);

        CreateEnglishText(tlCard.transform, "LblScore", "SCORE", 13f, FontStyles.Normal, new Vector2(116f, 4f), new Vector2(100f, 20f), new Color(0.58f, 0.60f, 0.64f, 1f), TextAlignmentOptions.Center);
        TMP_Text scoreVal = CreateEnglishText(tlCard.transform, "ScoreVal", "0000", 30f, FontStyles.Bold, new Vector2(116f, -26f), new Vector2(110f, 40f), Color.white, TextAlignmentOptions.Center);

        so.FindProperty("hudSpeedValue").objectReferenceValue = spdVal;
        so.FindProperty("hudDistanceValue").objectReferenceValue = distVal;
        so.FindProperty("hudScoreValue").objectReferenceValue = scoreVal;

        // Top-Center Mission Progress Strip
        GameObject progBox = CreateAnchoredBox("MissionProgress", root.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -28f), new Vector2(560f, 76f), new Color(0.08f, 0.09f, 0.11f, 0.78f));

        CreatePersianText(progBox.transform, "ProgTitle", "مسیر تا هدف دریایی", 17f,
            new Vector2(-140f, 18f), new Vector2(240f, 26f), new Color(0.76f, 0.78f, 0.82f, 1f), TextAlignmentOptions.Left);
        TMP_Text timerTxt = CreateEnglishText(progBox.transform, "TimerText", "01:05", 20f, FontStyles.Bold,
            new Vector2(180f, 18f), new Vector2(120f, 26f), Color.white, TextAlignmentOptions.Right);
        so.FindProperty("timerText").objectReferenceValue = timerTxt;

        GameObject trackBg = CreateAnchoredBox("ProgressTrack", progBox.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -14f), new Vector2(480f, 8f), new Color(0.24f, 0.26f, 0.29f, 1f));

        GameObject fillObj = CreateStretchPanel("ProgressFill", trackBg.transform);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = whiteSprite;
        fillImg.color = new Color(0.92f, 0.94f, 0.96f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;
        fillImg.raycastTarget = false;
        so.FindProperty("progressFill").objectReferenceValue = fillImg;

        GameObject markerObj = CreateAnchoredBox("ProgressMarker", trackBg.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-240f, 0f), new Vector2(14f, 18f), Color.white);
        so.FindProperty("progressMarker").objectReferenceValue = markerObj.GetComponent<RectTransform>();
        so.FindProperty("progressTrackWidth").floatValue = 480f;

        // Incoming Missile Warning Banner (below Progress)
        GameObject warnBox = CreateAnchoredBox("MissileWarningBanner", root.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -118f), new Vector2(360f, 44f), new Color(0.92f, 0.93f, 0.95f, 0.94f));
        CreatePersianText(warnBox.transform, "WarnText", "⚠  هشدار شلیک موشک  ⚠", 20f,
            Vector2.zero, new Vector2(340f, 34f), new Color(0.08f, 0.09f, 0.11f, 1f), TextAlignmentOptions.Center);
        warnBox.SetActive(false);
        so.FindProperty("warningBanner").objectReferenceValue = warnBox;
        so.FindProperty("warningBannerBg").objectReferenceValue = warnBox.GetComponent<Image>();

        // Top-Right Status Pills & Pause Button
        GameObject shieldPill = CreateAnchoredBox("ShieldPill", root.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-118f, -28f), new Vector2(160f, 46f), new Color(0.15f, 0.16f, 0.18f, 0.70f));
        TMP_Text shieldTxt = CreateEnglishText(shieldPill.transform, "Text", "SHIELD  OFF", 15f, FontStyles.Bold,
            Vector2.zero, new Vector2(150f, 34f), new Color(0.60f, 0.62f, 0.65f, 1f), TextAlignmentOptions.Center);
        so.FindProperty("shieldPillBg").objectReferenceValue = shieldPill.GetComponent<Image>();
        so.FindProperty("shieldPillText").objectReferenceValue = shieldTxt;

        GameObject boostPill = CreateAnchoredBox("BoostPill", root.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-118f, -84f), new Vector2(160f, 46f), new Color(0.15f, 0.16f, 0.18f, 0.70f));
        TMP_Text boostTxt = CreateEnglishText(boostPill.transform, "Text", "BOOST  OFF", 15f, FontStyles.Bold,
            Vector2.zero, new Vector2(150f, 34f), new Color(0.60f, 0.62f, 0.65f, 1f), TextAlignmentOptions.Center);
        so.FindProperty("boostPillBg").objectReferenceValue = boostPill.GetComponent<Image>();
        so.FindProperty("boostPillText").objectReferenceValue = boostTxt;

        GameObject pauseBtnObj = CreateAnchoredBox("PauseButton", root.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-32f, -28f), new Vector2(70f, 102f), new Color(0.12f, 0.13f, 0.15f, 0.85f));
        pauseBtnObj.GetComponent<Image>().raycastTarget = true;
        Button pauseBtn = pauseBtnObj.AddComponent<Button>();
        pauseBtn.transition = Selectable.Transition.None;
        CreateEnglishText(pauseBtnObj.transform, "Icon", "| |", 24f, FontStyles.Bold,
            Vector2.zero, new Vector2(60f, 50f), Color.white, TextAlignmentOptions.Center);
        so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;

        // Bottom-Center Live Rudder & Heel Meter (shows real handling difference between USV & Speedboat!)
        GameObject rudderBox = CreateAnchoredBox("RudderMeter", root.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 24f), new Vector2(300f, 54f), new Color(0.08f, 0.09f, 0.11f, 0.72f));

        GameObject rudderTrack = CreateAnchoredBox("Track", rudderBox.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 9f), new Vector2(220f, 4f), new Color(0.32f, 0.34f, 0.38f, 1f));
        CreateAnchoredBox("CenterTick", rudderTrack.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2f, 14f), new Color(0.65f, 0.67f, 0.70f, 0.8f));
        GameObject needle = CreateAnchoredBox("Needle", rudderTrack.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(18f, 14f), Color.white);

        TMP_Text heelTxt = CreateEnglishText(rudderBox.transform, "HeelAngle", "HEEL 00°", 15f, FontStyles.Bold,
            new Vector2(0f, -13f), new Vector2(240f, 22f), new Color(0.82f, 0.84f, 0.88f, 1f), TextAlignmentOptions.Center);

        so.FindProperty("rudderNeedle").objectReferenceValue = needle.GetComponent<RectTransform>();
        so.FindProperty("rudderHalfTrack").floatValue = 104f;
        so.FindProperty("rollAngleText").objectReferenceValue = heelTxt;
    }

    // -------------------------------------------------------------------------
    // Pause Panel
    // -------------------------------------------------------------------------

    private static void BuildPausePanel(Transform parent, SerializedObject so)
    {
        GameObject overlay = CreateStretchPanel("PausePanel", parent);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.05f, 0.06f, 0.74f);
        overlay.SetActive(false);
        so.FindProperty("pausePanel").objectReferenceValue = overlay;

        GameObject card = CreateAnchoredBox("ModalCard", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(480f, 380f), new Color(0.10f, 0.11f, 0.13f, 0.96f));
        CreateAccentLine(card.transform, "TopLine", new Vector2(0f, 1f), new Vector2(1f, 1f), 3f, Color.white);

        CreatePersianText(card.transform, "Title", "توقف بازی", 34f, new Vector2(0f, 128f), new Vector2(400f, 46f), Color.white, TextAlignmentOptions.Center);
        CreateEnglishText(card.transform, "Sub", "PAUSED", 16f, FontStyles.Normal, new Vector2(0f, 88f), new Vector2(300f, 24f), new Color(0.62f, 0.64f, 0.68f, 1f), TextAlignmentOptions.Center);

        CreateMinimalButton(card.transform, "ResumeBtn", "ادامه عملیات", 24f, new Vector2(0f, 22f), new Vector2(360f, 58f), out Button resumeBtn, out Image rBg, out TMP_Text rLbl);
        rBg.color = new Color(0.92f, 0.93f, 0.95f, 1f);
        rLbl.color = new Color(0.08f, 0.09f, 0.11f, 1f);

        CreateMinimalButton(card.transform, "RestartBtn", "شروع مجدد", 22f, new Vector2(0f, -52f), new Vector2(360f, 54f), out Button restartBtn, out _, out _);
        CreateMinimalButton(card.transform, "MenuBtn", "تغییر شناور / منو", 22f, new Vector2(0f, -122f), new Vector2(360f, 54f), out Button menuBtn, out _, out _);

        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("pauseRestartButton").objectReferenceValue = restartBtn;
        so.FindProperty("pauseMenuButton").objectReferenceValue = menuBtn;
    }

    // -------------------------------------------------------------------------
    // End Panel (Game Over / Victory)
    // -------------------------------------------------------------------------

    private static void BuildEndPanel(Transform parent, SerializedObject so)
    {
        GameObject overlay = CreateStretchPanel("EndPanel", parent);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.05f, 0.06f, 0.78f);
        overlay.SetActive(false);
        so.FindProperty("endPanel").objectReferenceValue = overlay;

        GameObject card = CreateAnchoredBox("EndCard", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(640f, 470f), new Color(0.10f, 0.11f, 0.13f, 0.96f));
        CreateAccentLine(card.transform, "TopLine", new Vector2(0f, 1f), new Vector2(1f, 1f), 4f, Color.white);

        TMP_Text title = CreatePersianText(card.transform, "EndTitle", "شناور منهدم شد", 38f, new Vector2(0f, 168f), new Vector2(560f, 52f), Color.white, TextAlignmentOptions.Center);
        TMP_Text sub = CreateEnglishText(card.transform, "EndSub", "VESSEL DESTROYED", 16f, FontStyles.Bold, new Vector2(0f, 126f), new Vector2(400f, 24f), new Color(0.64f, 0.66f, 0.70f, 1f), TextAlignmentOptions.Center);
        TMP_Text vessel = CreatePersianText(card.transform, "EndVessel", "قایق تندرو (SPEEDBOAT)", 22f, new Vector2(0f, 82f), new Vector2(500f, 34f), new Color(0.84f, 0.86f, 0.89f, 1f), TextAlignmentOptions.Center);

        so.FindProperty("endTitleText").objectReferenceValue = title;
        so.FindProperty("endSubtitleText").objectReferenceValue = sub;
        so.FindProperty("endVesselText").objectReferenceValue = vessel;

        // 3 Stat Tiles
        TMP_Text distVal = CreateEndStatTile(card.transform, "Tile_Dist", "DISTANCE", "0000 M", new Vector2(-190f, -2f));
        TMP_Text scoreVal = CreateEndStatTile(card.transform, "Tile_Score", "SCORE", "0000", new Vector2(0f, -2f));
        TMP_Text bestVal = CreateEndStatTile(card.transform, "Tile_Best", "BEST", "0000 M", new Vector2(190f, -2f));
        so.FindProperty("endDistanceText").objectReferenceValue = distVal;
        so.FindProperty("endScoreText").objectReferenceValue = scoreVal;
        so.FindProperty("endBestText").objectReferenceValue = bestVal;

        // Action Buttons
        CreateMinimalButton(card.transform, "PlayAgainBtn", "تلاش مجدد", 24f, new Vector2(-145f, -150f), new Vector2(265f, 64f), out Button playAgainBtn, out Image paBg, out TMP_Text paLbl);
        paBg.color = new Color(0.94f, 0.95f, 0.97f, 1f);
        paLbl.color = new Color(0.08f, 0.09f, 0.11f, 1f);

        CreateMinimalButton(card.transform, "ChangeVesselBtn", "تغییر شناور", 24f, new Vector2(145f, -150f), new Vector2(265f, 64f), out Button changeBtn, out _, out _);

        so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
        so.FindProperty("changeVesselButton").objectReferenceValue = changeBtn;
    }

    // =========================================================================
    // UI Primitive Builders
    // =========================================================================

    private static void CreateVesselCard(
        Transform parent,
        string name,
        string titleText,
        string subText,
        Vector2 pos,
        Vector2 size,
        out Button button,
        out Image bg,
        out Image topAccent,
        out TMP_Text title,
        out TMP_Text sub)
    {
        GameObject obj = CreateAnchoredBox(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, size, new Color(0.16f, 0.17f, 0.19f, 0.92f));
        bg = obj.GetComponent<Image>();
        bg.raycastTarget = true;

        button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        topAccent = CreateAccentLine(obj.transform, "Accent", new Vector2(0f, 1f), new Vector2(1f, 1f), 4f, Color.white);
        title = CreatePersianText(obj.transform, "Title", titleText, 27f, new Vector2(0f, 16f), new Vector2(size.x - 28f, 40f), Color.white, TextAlignmentOptions.Center);
        sub = CreatePersianText(obj.transform, "Sub", subText, 17f, new Vector2(0f, -24f), new Vector2(size.x - 28f, 28f), new Color(0.65f, 0.67f, 0.70f, 1f), TextAlignmentOptions.Center);
    }

    private static Image CreateStatBar(Transform parent, string name, string label, Vector2 pos, float width)
    {
        GameObject group = new GameObject(name, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform rt = group.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, 44f);

        CreatePersianText(group.transform, "Label", label, 16f, new Vector2(0f, 12f), new Vector2(width, 22f), new Color(0.76f, 0.78f, 0.82f, 1f), TextAlignmentOptions.Center);

        GameObject track = CreateAnchoredBox("Track", group.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -10f), new Vector2(width, 10f), new Color(0.22f, 0.24f, 0.27f, 1f));

        GameObject fillObj = CreateStretchPanel("Fill", track.transform);
        Image fill = fillObj.AddComponent<Image>();
        fill.sprite = whiteSprite;
        fill.color = new Color(0.90f, 0.92f, 0.95f, 1f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0.75f;
        fill.raycastTarget = false;
        return fill;
    }

    private static TMP_Text CreateEndStatTile(Transform parent, string name, string header, string value, Vector2 pos)
    {
        GameObject tile = CreateAnchoredBox(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, new Vector2(174f, 102f), new Color(0.15f, 0.16f, 0.18f, 0.94f));
        CreateEnglishText(tile.transform, "Header", header, 14f, FontStyles.Normal, new Vector2(0f, 24f), new Vector2(160f, 22f), new Color(0.62f, 0.64f, 0.68f, 1f), TextAlignmentOptions.Center);
        return CreateEnglishText(tile.transform, "Value", value, 26f, FontStyles.Bold, new Vector2(0f, -14f), new Vector2(166f, 40f), Color.white, TextAlignmentOptions.Center);
    }

    private static void CreateMinimalButton(
        Transform parent,
        string name,
        string label,
        float fontSize,
        Vector2 pos,
        Vector2 size,
        out Button button,
        out Image bg,
        out TMP_Text txt)
    {
        GameObject obj = CreateAnchoredBox(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            pos, size, new Color(0.18f, 0.19f, 0.22f, 0.94f));
        bg = obj.GetComponent<Image>();
        bg.raycastTarget = true;

        button = obj.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        txt = CreatePersianText(obj.transform, "Label", label, fontSize, Vector2.zero, size - new Vector2(16f, 8f), new Color(0.90f, 0.92f, 0.94f, 1f), TextAlignmentOptions.Center);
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

    private static GameObject CreateAnchoredBox(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = obj.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.color = color;
        img.raycastTarget = false;
        return obj;
    }

    private static Image CreateAccentLine(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float thickness, Color color, bool vertical = false)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = vertical ? new Vector2(0f, 0.5f) : new Vector2(0.5f, anchorMax.y);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = vertical ? new Vector2(thickness, 0f) : new Vector2(0f, thickness);

        Image img = obj.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreatePersianText(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RTLTextMeshPro));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        RTLTextMeshPro tmp = obj.GetComponent<RTLTextMeshPro>();
        if (persianFont != null) tmp.font = persianFont;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    private static TMP_Text CreateEnglishText(Transform parent, string name, string text, float size, FontStyles style, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (englishFont != null) tmp.font = englishFont;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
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
