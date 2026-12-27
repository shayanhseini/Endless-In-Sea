using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class BuildWebGL
{
    private const string TriggerPath = "Temp/trigger_webgl_build.txt";
    private const string StatusPath = "Temp/webgl_build_status.txt";
    private const string OutputFolder = "Builds/WebGL";

    static BuildWebGL()
    {
        EditorApplication.update += CheckTrigger;
    }

    [MenuItem("Build/Build WebGL (Optimized)")]
    public static void TriggerFromMenu()
    {
        File.WriteAllText(TriggerPath, "manual");
        Debug.Log("[BuildWebGL] Build triggered from Menu.");
    }

    private static void CheckTrigger()
    {
        if (EditorApplication.isCompiling)
            return;

        if (!File.Exists(TriggerPath))
            return;

        string content = "";
        try
        {
            content = File.ReadAllText(TriggerPath).Trim();
            File.Delete(TriggerPath);
        }
        catch
        {
            return;
        }

        if (content == "check_mirage")
        {
            Debug.Log("[BuildWebGL] Checking Mirage status...");
            CheckFinalChunkMirage.RunDiagnostic();
            File.WriteAllText(StatusPath, "MIRAGE_CHECKED");
            return;
        }

        if (content == "bake_mirage")
        {
            Debug.Log("[BuildWebGL] Baking Mirage impostors for final chunk...");
            MirageFinalChunkBaker.BakeAll();
            File.WriteAllText(StatusPath, "MIRAGE_BAKED");
            return;
        }

        if (content == "profile_meshes")
        {
            Debug.Log("[BuildWebGL] Profiling meshes...");
            MeshVertexProfiler.ProfileMeshes();
            File.WriteAllText(StatusPath, "MESH_PROFILED");
            return;
        }

        if (content == "opt_heavy_meshes")
        {
            Debug.Log("[BuildWebGL] Optimizing heavy meshes...");
            MeshVertexProfiler.OptimizeHeavyMeshes();
            File.WriteAllText(StatusPath, "HEAVY_MESHES_OPTIMIZED");
            return;
        }

        if (content == "font_only")
        {
            Debug.Log("[BuildWebGL] Running FixFontAsset only...");
            PopulateIranSansGlyphs.FixFontAsset();
            File.WriteAllText(StatusPath, "FONT_FIXED");
            return;
        }

        if (content == "upgrade_vfx_audio_lens")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before upgrading Engine Audio, Lens Refraction & Particle Pack Burn VFX...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "upgrade_vfx_audio_lens");
                return;
            }
            Debug.Log("[BuildWebGL] Running SeaAudioAndShieldUpgrader.UpgradeVfxAudioAndLensPack()...");
            SeaAudioAndShieldUpgrader.UpgradeVfxAudioAndLensPack();
            EnsureDroneVisionInScene();
            AssetDatabase.SaveAssets();
            File.WriteAllText(StatusPath, "VFX_AUDIO_LENS_UPGRADED");
            return;
        }

        if (content == "polish_map_and_clean_trails")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before polishing Tactical Map & cleaning trails...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "polish_map_and_clean_trails");
                return;
            }
            Debug.Log("[BuildWebGL] Polishing Top-Center Tactical Naval Map + Removing Sky Wind Lines & Sideways Boat TrailRenderers...");
            CleanLegacySkyLinesAndBoatTrailsInScene();
            NavalCombatUIBuilder.BuildAll();
            EnsureDroneVisionInScene();
            AssetDatabase.SaveAssets();
            File.WriteAllText(StatusPath, "MAP_AND_TRAILS_POLISHED");
            return;
        }

        if (content == "apply_visual_lane_and_map")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before applying Visual Lane & Tactical Map Pack...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "apply_visual_lane_and_map");
                return;
            }
            Debug.Log("[BuildWebGL] Applying Visual Lane Halo + Gentle Turns + Digital Green Tactical Map...");
            PersianGulfWorldBuilder.BuildPersianGulfWorld();
            PersianGulfWaterUpgrader.ApplyToWaterMaterial();
            NavalCombatUIBuilder.BuildAll();
            EnsureDroneVisionInScene();
            AssetDatabase.SaveAssets();
            File.WriteAllText(StatusPath, "VISUAL_LANE_AND_MAP_APPLIED");
            return;
        }

        if (content == "clean_legacy_audio")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before cleaning legacy aircraft audio...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "clean_legacy_audio");
                return;
            }
            Debug.Log("[BuildWebGL] Running SeaAudioAndShieldUpgrader.CleanLegacyAudioOnly()...");
            SeaAudioAndShieldUpgrader.CleanLegacyAudioOnly();
            File.WriteAllText(StatusPath, "LEGACY_AUDIO_CLEANED");
            return;
        }

        if (content == "upgrade_audio_and_shield")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before upgrading Audio & Energy Shield...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "upgrade_audio_and_shield");
                return;
            }
            Debug.Log("[BuildWebGL] Running SeaAudioAndShieldUpgrader.Execute()...");
            SeaAudioAndShieldUpgrader.Execute();
            File.WriteAllText(StatusPath, "AUDIO_AND_SHIELD_UPGRADED");
            return;
        }

        if (content == "apply_sea_polish_pack")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before applying Sea Polish Pack...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "apply_sea_polish_pack");
                return;
            }
            Debug.Log("[BuildWebGL] Applying Sea Polish Pack (Chunks + Horizon/FarClip + S-Curve + Ocean Water + Pure Wheel CV)...");
            PersianGulfWorldBuilder.BuildPersianGulfWorld();
            PersianGulfWaterUpgrader.ApplyToWaterMaterial();
            AssetDatabase.SaveAssets();
            EnsureDroneVisionInScene();
            File.WriteAllText(StatusPath, "SEA_POLISH_PACK_APPLIED");
            return;
        }

        if (content == "setup_steering_wheel_cv")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before configuring Steering Wheel CV...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "setup_steering_wheel_cv");
                return;
            }
            Debug.Log("[BuildWebGL] Configuring Steering Wheel CV in GameScene...");
            EnsureDroneVisionInScene();
            File.WriteAllText(StatusPath, "STEERING_WHEEL_CV_CONFIGURED");
            return;
        }

        if (content == "upgrade_ocean_water")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before upgrading Persian Gulf water...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "upgrade_ocean_water");
                return;
            }
            Debug.Log("[BuildWebGL] Running PersianGulfWaterUpgrader.UpgradeOceanWater()...");
            PersianGulfWaterUpgrader.UpgradeOceanWater();
            File.WriteAllText(StatusPath, "OCEAN_WATER_UPGRADED");
            return;
        }

        if (content == "build_persian_gulf")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before running PersianGulfWorldBuilder...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "build_persian_gulf");
                return;
            }
            Debug.Log("[BuildWebGL] Running PersianGulfWorldBuilder.BuildPersianGulfWorld()...");
            PersianGulfWorldBuilder.BuildPersianGulfWorld();
            File.WriteAllText(StatusPath, "PERSIAN_GULF_BUILT");
            return;
        }

        if (content == "setup_curved_world")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before running CurvedSeaWorldSetup...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "setup_curved_world");
                return;
            }
            Debug.Log("[BuildWebGL] Running CurvedSeaWorldSetup.Apply()...");
            CurvedSeaWorldSetup.Apply();
            File.WriteAllText(StatusPath, "CURVED_WORLD_APPLIED");
            return;
        }

        if (content == "build_sea_strait")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before running SeaStraitCourseBuilder...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "build_sea_strait");
                return;
            }
            Debug.Log("[BuildWebGL] Running SeaStraitCourseBuilder.BuildCourse()...");
            SeaStraitCourseBuilder.BuildCourse();
            File.WriteAllText(StatusPath, "SEA_STRAIT_BUILT");
            return;
        }

        if (content == "build_local_test")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before building local WebGL test...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "build_local_test");
                return;
            }
            Debug.Log("[BuildWebGL] Running PerformLocalTestBuild()...");
            PerformLocalTestBuild();
            return;
        }

        if (content == "build_naval_ui")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before running NavalCombatUIBuilder...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "build_naval_ui");
                return;
            }
            Debug.Log("[BuildWebGL] Running NavalCombatUIBuilder.BuildAll()...");
            NavalCombatUIBuilder.BuildAll();
            File.WriteAllText(StatusPath, "NAVAL_UI_BUILT");
            return;
        }

        if (content == "fix_audio_and_sea_ui")
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BuildWebGL] Exiting Play Mode before running SeaUIGeneratorAndAudioFix...");
                EditorApplication.isPlaying = false;
                File.WriteAllText(TriggerPath, "fix_audio_and_sea_ui");
                return;
            }
            Debug.Log("[BuildWebGL] Running SeaUIGeneratorAndAudioFix.Execute()...");
            SeaUIGeneratorAndAudioFix.Execute();
            File.WriteAllText(StatusPath, "SEA_UI_AND_AUDIO_FIXED");
            return;
        }

        if (content == "convert_sea")
        {
            Debug.Log("[BuildWebGL] Running SeaConversionBuilder.ConvertProjectToSeaGreybox()...");
            SeaConversionBuilder.ConvertProjectToSeaGreybox();
            File.WriteAllText(StatusPath, "SEA_CONVERTED");
            return;
        }

        if (content == "install_storm_run")
        {
            Debug.Log("[BuildWebGL] Running StormRunGraphicsInstaller.Install()...");
            StormRunGraphicsInstaller.Install();
            File.WriteAllText(StatusPath, "STORM_RUN_INSTALLED");
            return;
        }

        if (content == "refresh")
        {
            Debug.Log("[BuildWebGL] AssetDatabase.Refresh() requested...");
            AssetDatabase.Refresh();
            File.WriteAllText(StatusPath, "REFRESHED");
            return;
        }

        if (content != "build" && content != "manual")
        {
            Debug.LogWarning($"[BuildWebGL] Ignored unknown trigger '{content}'.");
            File.WriteAllText(StatusPath, $"UNKNOWN_TRIGGER:{content}");
            return;
        }

        AssetDatabase.Refresh();
        if (EditorApplication.isCompiling)
        {
            Debug.Log("[BuildWebGL] Compiling scripts before build...");
            File.WriteAllText(TriggerPath, "build");
            return;
        }

        PerformBuild();
    }

    [MenuItem("Build/Build Local WebGL Test (Endless In Sea)")]
    public static void PerformLocalTestBuild()
    {
        const string localOutputFolder = "Builds/WebGL_LocalTest";
        try
        {
            File.WriteAllText(StatusPath, "BUILDING_LOCAL_TEST");
            Debug.Log("[BuildWebGL] Configuring Endless In Sea Local WebGL Test Build...");

            // Ensure high-res sea plane mesh (in-place GUID preserved) & Steering Wheel CV in GameScene
            CurvedSeaWorldSetup.EnsureHighResSeaPlaneMeshInPlace();
            EnsureDroneVisionInScene();

            PlayerSettings.productName = "Endless In Sea";
            PlayerSettings.bundleVersion = "0.2." + DateTime.UtcNow.ToString("yyMMddHHmm");
            PlayerSettings.WebGL.template = "PROJECT:SeaLocal";

            // Fast, zero-friction WebGL settings (Gzip + DecompressionFallback works natively on GitHub Pages AND any local HTTP server!)
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);
            PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Release);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.memorySize = 256;

            string[] scenes = { "Assets/Scenes/GameScene.unity" };
            string fullOutputPath = Path.GetFullPath(localOutputFolder);
            if (Directory.Exists(fullOutputPath))
            {
                string buildSub = Path.Combine(fullOutputPath, "Build");
                if (Directory.Exists(buildSub))
                {
                    foreach (string f in Directory.GetFiles(buildSub))
                        File.Delete(f);
                }
            }
            else
            {
                Directory.CreateDirectory(fullOutputPath);
            }

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                WriteLocalTestRunners(fullOutputPath);
                string nojekyll = Path.Combine(fullOutputPath, ".nojekyll");
                if (!File.Exists(nojekyll)) File.WriteAllText(nojekyll, "");
                string info = $"LOCAL_SUCCESS:{summary.totalSize}:{summary.totalTime.TotalSeconds:F1}:{fullOutputPath}";
                File.WriteAllText(StatusPath, info);
                Debug.Log($"[BuildWebGL] LOCAL WEBGL BUILD SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s! Output: {fullOutputPath}");
            }
            else
            {
                File.WriteAllText(StatusPath, $"LOCAL_FAILED:{summary.totalErrors}");
                Debug.LogError($"[BuildWebGL] LOCAL WEBGL BUILD FAILED with {summary.totalErrors} errors!");
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(StatusPath, $"LOCAL_ERROR:{ex.Message}");
            Debug.LogException(ex);
        }
    }

    private static void WriteLocalTestRunners(string outputDir)
    {
        // Copy root serve_webgl.py as self-contained serve_local.py inside the build folder
        string rootServer = Path.GetFullPath("serve_webgl.py");
        string localServer = Path.Combine(outputDir, "serve_local.py");
        if (File.Exists(rootServer))
        {
            File.Copy(rootServer, localServer, true);
        }

        string batContent =
            "@echo off\r\n" +
            "title Endless In Sea - Local Web Test Server\r\n" +
            "cd /d \"%~dp0\"\r\n" +
            "echo ===============================================\r\n" +
            "echo   Endless In Sea - Local WebGL Test Server\r\n" +
            "echo ===============================================\r\n" +
            "where python >nul 2>nul\r\n" +
            "if %errorlevel%==0 (\r\n" +
            "  python serve_local.py\r\n" +
            "  goto :end\r\n" +
            ")\r\n" +
            "where py >nul 2>nul\r\n" +
            "if %errorlevel%==0 (\r\n" +
            "  py -3 serve_local.py\r\n" +
            "  goto :end\r\n" +
            ")\r\n" +
            "where npx >nul 2>nul\r\n" +
            "if %errorlevel%==0 (\r\n" +
            "  start \"\" http://localhost:8085\r\n" +
            "  npx --yes http-server . -p 8085 -c-1 --cors\r\n" +
            "  goto :end\r\n" +
            ")\r\n" +
            "echo [ERROR] Python or Node.js is required to serve WebGL locally.\r\n" +
            "echo Install Python 3 from https://www.python.org/ or use VS Code Live Server on index.html.\r\n" +
            "pause\r\n" +
            ":end\r\n";

        File.WriteAllText(Path.Combine(outputDir, "Run_Local_Test.bat"), batContent);
    }

    public static void PerformBuild()
    {
        try
        {
            File.WriteAllText(StatusPath, "BUILDING");
            Debug.Log("[BuildWebGL] Applying high-quality optimizations and configuring WebGL settings...");

            // Ensure DroneVision is set up in GameScene
            EnsureDroneVisionInScene();

            // Explicitly set WebGL template to DroneVision
            PlayerSettings.WebGL.template = "PROJECT:DroneVision";

            // Unique version per build so Chrome HTTP cache and UnityCache IndexedDB never serve stale assets
            PlayerSettings.bundleVersion = "0.1." + DateTime.UtcNow.ToString("yyMMddHHmm");
            Debug.Log($"[BuildWebGL] Build version set to {PlayerSettings.bundleVersion}");

            // 1. Settings, Textures, Audio, and Mesh Optimizations
            WebGLOptimizer.ApplyOptimizations();
            ApplyAllOptimizations.ExecuteAll();
            PopulateIranSansGlyphs.FixFontAsset();

            // 2. Gather active scenes
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                string fallback = "Assets/Scenes/GameScene.unity";
                if (File.Exists(fallback))
                    scenes = new[] { fallback };
                else
                    throw new Exception("No valid scenes found to build!");
            }

            string fullOutputPath = Path.GetFullPath(OutputFolder);
            if (!Directory.Exists(fullOutputPath))
            {
                Directory.CreateDirectory(fullOutputPath);
            }

            // Clean old Build/ artifacts so hashed filenames and compression switches don't leave stale files
            string buildSubdir = Path.Combine(fullOutputPath, "Build");
            if (Directory.Exists(buildSubdir))
            {
                foreach (string oldFile in Directory.GetFiles(buildSubdir))
                {
                    File.Delete(oldFile);
                }
            }

            Debug.Log($"[BuildWebGL] Starting BuildPlayer with CleanBuildCache to: {fullOutputPath}");
            Debug.Log($"[BuildWebGL] Scenes ({scenes.Length}): {string.Join(", ", scenes)}");

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                // Ensure .nojekyll for GitHub Pages
                string nojekyllPath = Path.Combine(fullOutputPath, ".nojekyll");
                if (!File.Exists(nojekyllPath))
                {
                    File.WriteAllText(nojekyllPath, "");
                }

                // Update index.html
                string indexPath = Path.Combine(fullOutputPath, "index.html");
                if (File.Exists(indexPath))
                {
                    string html = File.ReadAllText(indexPath);

                    if (!html.Contains("unity-progress-text") && !html.Contains("loading-text"))
                    {
                        if (html.Contains("<div id=\"loading\"><div></div></div>"))
                        {
                            html = html.Replace("<div id=\"loading\"><div></div></div>",
                                "<div id=\"loading\"><div></div><div id=\"loading-text\" style=\"color: #f2c14e; font-family: sans-serif; font-size: 13px; font-weight: bold; margin-top: 10px; text-align: center;\">0%</div></div>");
                            html = html.Replace("function (p) { bar.style.width = (100 * p) + '%'; }",
                                "function (p) { bar.style.width = (100 * p) + '%'; var lt = document.getElementById('loading-text'); if (lt) lt.textContent = Math.round(100 * p) + '%'; }");
                        }
                        else if (html.Contains("<div id=\"unity-progress-bar-full\"></div>"))
                        {
                            html = html.Replace("<div id=\"unity-progress-bar-full\"></div>\n        </div>",
                                "<div id=\"unity-progress-bar-full\"></div>\n        </div>\n        <div id=\"unity-progress-text\" style=\"color: #00e5ff; font-family: sans-serif; font-size: 15px; font-weight: bold; margin-top: 12px; text-shadow: 0 0 10px rgba(0,229,255,0.7); text-align: center;\">0%</div>");
                            html = html.Replace("document.querySelector(\"#unity-progress-bar-full\").style.width = 100 * progress + \"%\";",
                                "document.querySelector(\"#unity-progress-bar-full\").style.width = 100 * progress + \"%\";\n          var pt = document.querySelector(\"#unity-progress-text\");\n          if (pt) pt.textContent = Math.round(100 * progress) + \"%\";");
                        }
                    }
                    File.WriteAllText(indexPath, html);
                }

                string info = $"SUCCESS:{summary.totalSize}:{summary.totalTime.TotalSeconds:F1}";
                File.WriteAllText(StatusPath, info);
                Debug.Log($"[BuildWebGL] BUILD SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s! Output size: {summary.totalSize / (1024 * 1024)}MB");
            }
            else
            {
                string err = $"FAILED:{summary.totalErrors}";
                File.WriteAllText(StatusPath, err);
                Debug.LogError($"[BuildWebGL] BUILD FAILED with {summary.totalErrors} errors!");
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(StatusPath, $"ERROR:{ex.Message}");
            Debug.LogException(ex);
        }
    }

    [MenuItem("Tools/Sea/Setup Steering Wheel CV")]
    public static void EnsureDroneVisionInScene()
    {
        try
        {
            string scenePath = "Assets/Scenes/GameScene.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

            GameObject existing = GameObject.Find("DroneVision");
            if (existing == null)
            {
                existing = new GameObject("DroneVision");
                existing.AddComponent<DroneVision.DroneVisionInput>();
                Debug.Log("[BuildWebGL] Created DroneVision GameObject in GameScene.");
            }
            else
            {
                if (existing.GetComponent<DroneVision.DroneVisionInput>() == null)
                {
                    existing.AddComponent<DroneVision.DroneVisionInput>();
                    Debug.Log("[BuildWebGL] Added DroneVisionInput to existing DroneVision GameObject.");
                }
            }

            // Attach native Unity webcam Steering-Wheel tracker (runs in Editor & Desktop; dormant on WebGL)
            var wheelTracker = existing.GetComponent<SeaWebcamWheelTracker>();
            if (wheelTracker == null)
            {
                wheelTracker = existing.AddComponent<SeaWebcamWheelTracker>();
                Debug.Log("[BuildWebGL] Added SeaWebcamWheelTracker to DroneVision GameObject.");
            }

            // Best-of-both-worlds Exhibition Steering-Wheel CV:
            // - Fast Shahed Drone pipeline (lite CPU worker, 320x240 -> 256px direct input, wrist-height roll + L/R swap guard)
            // - 7-Layer Exhibition Single-Player Foreground Lock (numPoses=3, Pose NMS, foreground dominance, crowd template freeze)
            var vision = existing.GetComponent<DroneVision.DroneVisionInput>();
            vision.cameraWidth = 320;
            vision.cameraHeight = 240;
            vision.model = "lite";
            vision.modelDelegate = "CPU";
            vision.maxFps = 18;
            vision.startupDelaySeconds = 0.5f;
            vision.numPoses = 3;

            // Exhibition podium & foreground depth dominance gate (ignores bystanders & hallway walkers; live-tunable via Alt+[/] & Alt+-/=)
            vision.stageZone = 0.50f;
            vision.minPlayerSize = 0.135f;
            vision.strictForegroundGate = true;
            vision.foregroundDominanceRatio = 0.78f;
            vision.acquireConfirmMs = 220f;

            // Steering wheel mode settings (Shahed Drone wrist-height difference calibrated for steering wheel span)
            vision.steeringWheelMode = true;
            vision.wheelRollEnter = 0.26f;
            vision.wheelRollFull = 0.78f;
            vision.wheelDeadzoneDeg = 7f;
            vision.wheelEnterDeg = 11f;
            vision.wheelFullDeg = 26f;
            vision.holdLine = 0.90f;
            vision.lockMs = 450f;
            vision.lockGraceMs = 1000f;
            vision.invert = false;

            // Clean non-intrusive Top-Left corner preview (below Pause/BestTime HUD bar)
            vision.autoPreview = false;
            vision.previewMode = DroneVision.PreviewMode.Corner;
            vision.previewCorner = DroneVision.PreviewCorner.TopLeft;
            vision.previewLabels = true;
            vision.statusBox = true;

            // Wire native ILandmarkSource; disable virtual arrow-key fallback so keyboard never double-inputs
            vision.landmarkSource = wheelTracker;
            vision.keyboardFallback = false;

            EditorUtility.SetDirty(wheelTracker);
            EditorUtility.SetDirty(vision);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log("[BuildWebGL] GameScene saved with Steering Wheel CV (Native WebCam + WebGL MediaPipe)!");
        }
        catch (Exception ex)
        {
            Debug.LogError("[BuildWebGL] Error setting up DroneVision: " + ex.Message);
        }
    }

    private static void CleanLegacySkyLinesAndBoatTrailsInScene()
    {
        try
        {
            string scenePath = "Assets/Scenes/GameScene.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

            int cleaned = 0;

            // 1. Permanently disable/remove legacy aircraft sky wind-line ParticleSystem ("Speed Lines Particle")
            var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tr in allTransforms)
            {
                if (tr == null) continue;
                string n = tr.name;
                if (n == "Speed Lines Particle" || n == "Boat_WakeL" || n == "Boat_WakeR" || n == "USV_WakeL" || n == "USV_WakeR")
                {
                    var ps = tr.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        var em = ps.emission;
                        em.enabled = false;
                    }
                    var trComp = tr.GetComponent<TrailRenderer>();
                    if (trComp != null)
                    {
                        trComp.Clear();
                        trComp.emitting = false;
                        trComp.enabled = false;
                    }
                    tr.gameObject.SetActive(false);
                    EditorUtility.SetDirty(tr.gameObject);
                    cleaned++;
                }
            }

            // 2. Clear serialized refs on SpeedLineController & SpeedPowerUpController & PlaneController
            var speedLineCtrl = UnityEngine.Object.FindFirstObjectByType<SpeedLineController>(FindObjectsInactive.Include);
            if (speedLineCtrl != null)
            {
                var so = new SerializedObject(speedLineCtrl);
                var prop = so.FindProperty("speedLine");
                if (prop != null) prop.objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                speedLineCtrl.enabled = false;
                EditorUtility.SetDirty(speedLineCtrl);
            }

            var speedPower = UnityEngine.Object.FindFirstObjectByType<SpeedPowerUpController>(FindObjectsInactive.Include);
            if (speedPower != null)
            {
                var so = new SerializedObject(speedPower);
                var prop = so.FindProperty("speedParticle");
                if (prop != null) prop.objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(speedPower);
            }

            var pc = UnityEngine.Object.FindFirstObjectByType<PlaneController>(FindObjectsInactive.Include);
            if (pc != null)
            {
                var so = new SerializedObject(pc);
                var usvProp = so.FindProperty("usvWakeTrails");
                if (usvProp != null) usvProp.ClearArray();
                var boatProp = so.FindProperty("speedboatWakeTrails");
                if (boatProp != null) boatProp.ClearArray();
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pc);
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BuildWebGL] Cleaned {cleaned} legacy sky wind-line / sideways boat TrailRenderer objects in GameScene.unity.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[BuildWebGL] Error cleaning legacy sky lines & trails: " + ex.Message);
        }
    }
}
