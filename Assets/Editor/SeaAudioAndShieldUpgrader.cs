using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Processes real royalty-free Mixkit marine recordings into seamlessly crossfade-looped,
/// normalized, WebGL-safe audio clips under Assets/Sounds/Sea/, wires them into GameScene,
/// balances the naval audio mix, and upgrades the player's Energy Shield to the custom
/// URP Fresnel Hexagonal Energy Shield Dome + Waterline Halo.
/// </summary>
public static class SeaAudioAndShieldUpgrader
{
    private const string CandidateDir = @"C:\Users\shoss\.gemini\antigravity\brain\7a92ed34-dd7f-42dd-814d-5608fb282054\scratch\audio_candidates";
    private const string SeaSoundFolder = "Assets/Sounds/Sea";
    private const string RawTempFolder = "Assets/Sounds/Sea/_Raw";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string ShieldMatPath = "Assets/GreyscaleSea/Materials/ShieldGlass_Gray.mat";
    private const string HaloMatPath = "Assets/GreyscaleSea/Materials/ShieldHaloRing.mat";
    private const string ReportPath = "Temp/sea_audio_shield_report.txt";

    private const int TargetSampleRate = 22050;

    [MenuItem("Tools/Sea/Upgrade Real Audio & Energy Shield")]
    public static void Execute()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== Endless In Sea: Real Audio & Tactical Shield Upgrade ===");

        try
        {
            EnsureFolders();

            // 1. Process real audio recordings into seamless loops & crisp trimmed one-shots
            ProcessRealMarineAudio(sb);

            // 2. Configure ShieldGlass_Gray.mat (custom Fresnel Hex shader) & ShieldHaloRing.mat
            Material shieldMat = UpgradeShieldMaterial(sb);
            Material haloMat = CreateOrUpdateHaloRingMaterial(sb);

            // 3. Wire everything cleanly into GameScene.unity
            WireGameScene(shieldMat, haloMat, sb);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            sb.AppendLine("STATUS: SUCCESS");
            Debug.Log("[SeaAudioAndShieldUpgrader] SUCCESS! See " + ReportPath);
        }
        catch (Exception ex)
        {
            sb.AppendLine("STATUS: ERROR - " + ex.Message);
            sb.AppendLine(ex.StackTrace);
            Debug.LogException(ex);
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, sb.ToString());
        }
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Sounds"))
            AssetDatabase.CreateFolder("Assets", "Sounds");
        if (!AssetDatabase.IsValidFolder(SeaSoundFolder))
            AssetDatabase.CreateFolder("Assets/Sounds", "Sea");
        if (!AssetDatabase.IsValidFolder("Assets/GreyscaleSea/Materials"))
            AssetDatabase.CreateFolder("Assets/GreyscaleSea", "Materials");
    }

    // =========================================================================
    // 1. Real Audio Processing (Decode -> Analyze -> Trim / Seamless Crossfade Loop -> WAV)
    // =========================================================================

    private static void ProcessRealMarineAudio(StringBuilder sb)
    {
        if (!Directory.Exists(CandidateDir))
        {
            sb.AppendLine("WARNING: Candidate audio dir missing (" + CandidateDir + "). Keeping existing Assets/Sounds/Sea clips.");
            return;
        }

        string[] sourcesNeeded =
        {
            "motorboat_1183.mp3",
            "ship_engine_loop_3077.mp3",
            "game_ship_hum_3079.mp3",
            "close_sea_waves_loop_1195.mp3",
            "shield_hum_2133.mp3",
            "sea_water_splash_1198.mp3",
            "water_splash_1311.mp3",
            "jump_into_water_1180.mp3",
            "shield_shatter_2599.mp3",
            "shield_extend_3160.mp3",
            "boost_power_3184.mp3",
            "radar_ping_1583.mp3"
        };

        string rawFullDir = Path.GetFullPath(RawTempFolder);
        Directory.CreateDirectory(rawFullDir);

        foreach (string fname in sourcesNeeded)
        {
            string src = Path.Combine(CandidateDir, fname);
            if (File.Exists(src))
                File.Copy(src, Path.Combine(rawFullDir, fname), true);
            else
                sb.AppendLine("MISSING CANDIDATE: " + fname);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Ensure all temporary raw clips are DecompressOnLoad so GetData() succeeds cleanly
        foreach (string fname in sourcesNeeded)
        {
            string assetPath = RawTempFolder + "/" + fname;
            AudioImporter imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (imp != null)
            {
                AudioImporterSampleSettings ss = imp.defaultSampleSettings;
                ss.loadType = AudioClipLoadType.DecompressOnLoad;
                ss.compressionFormat = AudioCompressionFormat.PCM;
                ss.preloadAudioData = true;
                imp.defaultSampleSettings = ss;
                imp.SaveAndReimport();
            }
        }

        // Build seamlessly crossfaded marine loops
        ExportSeamlessLoop("motorboat_1183.mp3", "Speedboat_Engine_Loop.wav", targetDurSec: 7.0f, crossfadeSec: 0.50f, stereo: false, targetPeak: 0.82f, sb);
        ExportSeamlessLoop("game_ship_hum_3079.mp3", "USV_Waterjet_Loop.wav", targetDurSec: 5.0f, crossfadeSec: 0.45f, stereo: false, targetPeak: 0.80f, sb);
        ExportSeamlessLoop("close_sea_waves_loop_1195.mp3", "Sea_Waves_Rush_Loop.wav", targetDurSec: 9.0f, crossfadeSec: 0.65f, stereo: true, targetPeak: 0.78f, sb);
        ExportSeamlessLoop("shield_hum_2133.mp3", "Shield_Active_Hum_Loop.wav", targetDurSec: 4.0f, crossfadeSec: 0.45f, stereo: false, targetPeak: 0.72f, sb);

        // Build crisp silence-trimmed one-shot SFX
        ExportTrimmedOneShot("sea_water_splash_1198.mp3", "Wave_Slam_Splash_01.wav", maxDurSec: 1.15f, targetPeak: 0.88f, sb);
        ExportTrimmedOneShot("water_splash_1311.mp3", "Wave_Slam_Splash_02.wav", maxDurSec: 1.15f, targetPeak: 0.88f, sb);
        ExportTrimmedOneShot("jump_into_water_1180.mp3", "Wave_Slam_Splash_03.wav", maxDurSec: 1.35f, targetPeak: 0.88f, sb);
        ExportTrimmedOneShot("shield_shatter_2599.mp3", "Shield_Shatter_Impact.wav", maxDurSec: 1.60f, targetPeak: 0.90f, sb);
        ExportTrimmedOneShot("shield_extend_3160.mp3", "Shield_Extend_Chime.wav", maxDurSec: 1.25f, targetPeak: 0.85f, sb);
        ExportTrimmedOneShot("boost_power_3184.mp3", "Boost_Extend_Surge.wav", maxDurSec: 1.30f, targetPeak: 0.86f, sb);
        ExportTrimmedOneShot("radar_ping_1583.mp3", "Target_Lock_Ping.wav", maxDurSec: 1.05f, targetPeak: 0.84f, sb);

        // Remove temporary raw MP3 folder cleanly
        AssetDatabase.DeleteAsset(RawTempFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Configure WebGL + FMOD crash-proof import settings on every clip in Assets/Sounds/Sea/
        string[] seaClips = Directory.GetFiles(Path.GetFullPath(SeaSoundFolder), "*.wav");
        long totalWavBytes = 0;
        foreach (string fullPath in seaClips)
        {
            totalWavBytes += new FileInfo(fullPath).Length;
            string relPath = SeaSoundFolder + "/" + Path.GetFileName(fullPath);
            AudioImporter imp = AssetImporter.GetAtPath(relPath) as AudioImporter;
            if (imp != null)
            {
                AudioImporterSampleSettings ss = imp.defaultSampleSettings;
                ss.loadType = AudioClipLoadType.DecompressOnLoad;
                ss.compressionFormat = AudioCompressionFormat.Vorbis;
                ss.quality = 0.68f;
                ss.preloadAudioData = true;
                imp.defaultSampleSettings = ss;
                imp.SaveAndReimport();
            }
        }

        sb.AppendLine($"Processed {seaClips.Length} real marine WAV assets (raw disk size: {totalWavBytes / 1024f:F1} KB; Vorbis-compressed in WebGL).");
    }

    private static void ExportSeamlessLoop(
        string rawFileName,
        string outWavName,
        float targetDurSec,
        float crossfadeSec,
        bool stereo,
        float targetPeak,
        StringBuilder sb)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(RawTempFolder + "/" + rawFileName);
        if (clip == null)
        {
            sb.AppendLine($"ERROR loading raw clip: {rawFileName}");
            return;
        }

        clip.LoadAudioData();
        int srcRate = clip.frequency;
        int srcCh = clip.channels;
        int srcFrames = clip.samples;
        float[] raw = new float[srcFrames * srcCh];
        clip.GetData(raw, 0);

        int outCh = stereo && srcCh >= 2 ? 2 : 1;
        float[] resampled = ResampleAudio(raw, srcFrames, srcCh, srcRate, TargetSampleRate, outCh);
        int totalFrames = resampled.Length / outCh;

        int fadeFrames = Mathf.Clamp(Mathf.RoundToInt(crossfadeSec * TargetSampleRate), 512, totalFrames / 5);
        int desiredFrames = Mathf.RoundToInt(targetDurSec * TargetSampleRate);
        int windowFrames = Mathf.Min(desiredFrames, totalFrames - fadeFrames - 1);
        if (windowFrames < TargetSampleRate)
        {
            windowFrames = Mathf.Max(1024, totalFrames - fadeFrames);
            fadeFrames = Mathf.Min(fadeFrames, windowFrames / 4);
        }

        // Find the steadiest high-energy window (avoids fade-in / fade-out / quiet tails)
        int bestStart = FindSteadiestWindowStart(resampled, totalFrames, outCh, windowFrames + fadeFrames);

        float[] loopData = new float[windowFrames * outCh];
        for (int f = 0; f < windowFrames; f++)
        {
            int srcIdx = (bestStart + f) * outCh;
            for (int c = 0; c < outCh; c++)
                loopData[f * outCh + c] = resampled[srcIdx + c];
        }

        // Equal-power cosine crossfade of tail [bestStart + windowFrames .. +fadeFrames] into start [0 .. fadeFrames]
        for (int f = 0; f < fadeFrames; f++)
        {
            float t = f / (float)fadeFrames;
            float wIn = Mathf.Sin(t * Mathf.PI * 0.5f);
            float wOut = Mathf.Cos(t * Mathf.PI * 0.5f);
            int tailFrame = Mathf.Min(totalFrames - 1, bestStart + windowFrames + f);
            for (int c = 0; c < outCh; c++)
            {
                float headSample = loopData[f * outCh + c];
                float tailSample = resampled[tailFrame * outCh + c];
                loopData[f * outCh + c] = headSample * wIn + tailSample * wOut;
            }
        }

        float rmsBefore = ComputeRms(loopData);
        NormalizePeak(loopData, targetPeak);
        float rmsAfter = ComputeRms(loopData);

        string outPath = Path.GetFullPath(SeaSoundFolder + "/" + outWavName);
        WriteWav16(outPath, loopData, TargetSampleRate, outCh);

        sb.AppendLine($"LOOP  {outWavName,-28} <- {rawFileName} ({clip.length:F1}s) | start={bestStart / (float)TargetSampleRate:F2}s dur={windowFrames / (float)TargetSampleRate:F2}s ch={outCh} rms={rmsBefore:F3}->{rmsAfter:F3}");
    }

    private static void ExportTrimmedOneShot(
        string rawFileName,
        string outWavName,
        float maxDurSec,
        float targetPeak,
        StringBuilder sb)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(RawTempFolder + "/" + rawFileName);
        if (clip == null)
        {
            sb.AppendLine($"ERROR loading raw clip: {rawFileName}");
            return;
        }

        clip.LoadAudioData();
        int srcRate = clip.frequency;
        int srcCh = clip.channels;
        int srcFrames = clip.samples;
        float[] raw = new float[srcFrames * srcCh];
        clip.GetData(raw, 0);

        float[] mono = ResampleAudio(raw, srcFrames, srcCh, srcRate, TargetSampleRate, 1);

        // Measure peak to detect active envelope above -36 dB
        float peak = 0.0001f;
        for (int i = 0; i < mono.Length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(mono[i]));

        float thresh = peak * 0.018f;
        int start = 0;
        while (start < mono.Length - 1 && Mathf.Abs(mono[start]) < thresh)
            start++;
        start = Mathf.Max(0, start - Mathf.RoundToInt(0.012f * TargetSampleRate));

        int end = mono.Length - 1;
        while (end > start + 256 && Mathf.Abs(mono[end]) < thresh * 0.5f)
            end--;
        end = Mathf.Min(mono.Length - 1, end + Mathf.RoundToInt(0.06f * TargetSampleRate));

        int maxFrames = Mathf.RoundToInt(maxDurSec * TargetSampleRate);
        int len = Mathf.Clamp(end - start + 1, 512, maxFrames);
        if (start + len > mono.Length)
            len = mono.Length - start;

        float[] trimmed = new float[len];
        Array.Copy(mono, start, trimmed, 0, len);

        // Smooth 8ms attack micro-fade & 90ms tail fade (prevents any clicks even when capped at maxDurSec)
        int fadeIn = Mathf.Min(Mathf.RoundToInt(0.008f * TargetSampleRate), len / 6);
        for (int i = 0; i < fadeIn; i++)
            trimmed[i] *= i / (float)fadeIn;

        int fadeOut = Mathf.Min(Mathf.RoundToInt(0.11f * TargetSampleRate), len / 3);
        for (int i = 0; i < fadeOut; i++)
            trimmed[len - 1 - i] *= i / (float)fadeOut;

        NormalizePeak(trimmed, targetPeak);
        float rms = ComputeRms(trimmed);

        string outPath = Path.GetFullPath(SeaSoundFolder + "/" + outWavName);
        WriteWav16(outPath, trimmed, TargetSampleRate, 1);

        sb.AppendLine($"SFX   {outWavName,-28} <- {rawFileName} ({clip.length:F2}s) | trimmed={len / (float)TargetSampleRate:F2}s rms={rms:F3}");
    }

    private static int FindSteadiestWindowStart(float[] data, int totalFrames, int ch, int spanFrames)
    {
        int maxStart = totalFrames - spanFrames;
        if (maxStart <= 0) return 0;

        int step = Mathf.Max(1, TargetSampleRate / 4); // 0.25s grid
        int subBlocks = 6;
        int blockFrames = Mathf.Max(1, spanFrames / subBlocks);

        // Margin: avoid first & last 8% if clip is long enough
        int margin = totalFrames > spanFrames + TargetSampleRate * 2 ? Mathf.RoundToInt(totalFrames * 0.08f) : 0;
        int minS = Mathf.Min(margin, maxStart);
        int maxS = Mathf.Max(minS, maxStart - margin);

        int bestStart = minS;
        float bestScore = float.NegativeInfinity;

        for (int s = minS; s <= maxS; s += step)
        {
            float meanRms = 0f;
            float[] blockRms = new float[subBlocks];
            for (int b = 0; b < subBlocks; b++)
            {
                int bStart = s + b * blockFrames;
                double sumSq = 0;
                int count = 0;
                for (int f = 0; f < blockFrames; f += 4)
                {
                    int idx = (bStart + f) * ch;
                    float v = data[idx];
                    sumSq += v * v;
                    count++;
                }
                blockRms[b] = Mathf.Sqrt((float)(sumSq / Mathf.Max(1, count)));
                meanRms += blockRms[b];
            }
            meanRms /= subBlocks;
            if (meanRms < 0.01f) continue;

            float variance = 0f;
            for (int b = 0; b < subBlocks; b++)
            {
                float d = (blockRms[b] - meanRms) / meanRms;
                variance += d * d;
            }
            float cv = Mathf.Sqrt(variance / subBlocks);
            // Prefer strong loudness AND minimal loudness variation across the window
            float score = meanRms * 1.4f - cv * 0.65f;
            if (score > bestScore)
            {
                bestScore = score;
                bestStart = s;
            }
        }

        return bestStart;
    }

    private static float[] ResampleAudio(float[] src, int srcFrames, int srcCh, int srcRate, int dstRate, int dstCh)
    {
        int dstFrames = Math.Max(1, (int)Math.Round(srcFrames * (dstRate / (double)srcRate)));
        float[] dst = new float[dstFrames * dstCh];
        double ratio = srcFrames / (double)dstFrames;

        for (int f = 0; f < dstFrames; f++)
        {
            double pos = f * ratio;
            int i0 = Mathf.Clamp((int)pos, 0, srcFrames - 1);
            int i1 = Mathf.Min(srcFrames - 1, i0 + 1);
            float frac = (float)(pos - i0);

            if (dstCh == 1)
            {
                float s0 = 0f, s1 = 0f;
                for (int c = 0; c < srcCh; c++)
                {
                    s0 += src[i0 * srcCh + c];
                    s1 += src[i1 * srcCh + c];
                }
                s0 /= srcCh;
                s1 /= srcCh;
                dst[f] = Mathf.Lerp(s0, s1, frac);
            }
            else
            {
                for (int c = 0; c < dstCh; c++)
                {
                    int sc = Mathf.Min(c, srcCh - 1);
                    float v0 = src[i0 * srcCh + sc];
                    float v1 = src[i1 * srcCh + sc];
                    dst[f * dstCh + c] = Mathf.Lerp(v0, v1, frac);
                }
            }
        }

        return dst;
    }

    private static void NormalizePeak(float[] data, float targetPeak)
    {
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));

        float gain = targetPeak / peak;
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Clamp(data[i] * gain, -0.98f, 0.98f);
    }

    private static float ComputeRms(float[] data)
    {
        double sum = 0;
        for (int i = 0; i < data.Length; i++)
            sum += data[i] * data[i];
        return Mathf.Sqrt((float)(sum / Mathf.Max(1, data.Length)));
    }

    private static void WriteWav16(string path, float[] samples, int sampleRate, int channels)
    {
        using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)channels);
            bw.Write(sampleRate);
            bw.Write(sampleRate * channels * 2);
            bw.Write((short)(channels * 2));
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < samples.Length; i++)
            {
                short s = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), -32768, 32767);
                bw.Write(s);
            }
        }
    }

    // =========================================================================
    // 2. Tactical Energy Shield Material & Halo Ring Material
    // =========================================================================

    private static Material UpgradeShieldMaterial(StringBuilder sb)
    {
        Shader shader = Shader.Find("EndlessInSea/URP Tactical Energy Shield");
        if (shader == null)
            throw new Exception("Shader 'EndlessInSea/URP Tactical Energy Shield' not found or failed to compile!");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ShieldMatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, ShieldMatPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetColor("_RimColor", new Color(0.14f, 0.94f, 1.0f, 1.0f));
        mat.SetColor("_HexColor", new Color(0.30f, 0.98f, 1.0f, 1.0f));
        mat.SetColor("_CoreTint", new Color(0.04f, 0.42f, 0.65f, 1.0f));
        mat.SetColor("_WarningColor", new Color(1.0f, 0.62f, 0.12f, 1.0f));
        mat.SetColor("_HitColor", new Color(0.86f, 0.99f, 1.0f, 1.0f));

        mat.SetFloat("_FresnelPower", 3.1f);
        mat.SetFloat("_RimIntensity", 1.45f);
        mat.SetFloat("_CenterOpacity", 0.018f);

        mat.SetFloat("_HexScale", 13.5f);
        mat.SetFloat("_HexLineWidth", 0.048f);
        mat.SetFloat("_HexOpacity", 0.58f);

        mat.SetFloat("_ScanSpeed", 1.35f);
        mat.SetFloat("_ScanWidth", 0.12f);

        mat.SetFloat("_WaterlineCutoff", -0.22f);
        mat.SetFloat("_WaterlineSoftness", 0.065f);
        mat.SetFloat("_WaterlineGlow", 1.15f);

        mat.SetFloat("_DeployProgress", 1.0f);
        mat.SetFloat("_WarningFactor", 0.0f);
        mat.SetFloat("_HitFlash", 0.0f);
        mat.SetFloat("_RechargePos", -1.5f);
        mat.SetFloat("_Dissolve", 0.0f);
        mat.SetFloat("_OverallAlpha", 1.0f);

        mat.renderQueue = (int)RenderQueue.Transparent + 20;
        EditorUtility.SetDirty(mat);
        sb.AppendLine("Upgraded ShieldGlass_Gray.mat to EndlessInSea/URP Tactical Energy Shield.");
        return mat;
    }

    private static Material CreateOrUpdateHaloRingMaterial(StringBuilder sb)
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(HaloMatPath);
        if (mat == null)
        {
            mat = new Material(unlit);
            AssetDatabase.CreateAsset(mat, HaloMatPath);
        }
        else
        {
            mat.shader = unlit;
        }

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)CullMode.Off);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.22f, 0.95f, 1.0f, 0.52f));
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.22f, 0.95f, 1.0f, 0.52f));
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + 25;

        EditorUtility.SetDirty(mat);
        sb.AppendLine("Created/Updated ShieldHaloRing.mat (URP Transparent Unlit).");
        return mat;
    }

    // =========================================================================
    // 3. Wire Real Audio + Tactical Shield into GameScene.unity
    // =========================================================================

    private static void WireGameScene(Material shieldMat, Material haloMat, StringBuilder sb)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 3a. Wire SeaDynamicAudio GameObject with all 11 real marine recordings
        SeaDynamicAudioController seaAudio = UnityEngine.Object.FindFirstObjectByType<SeaDynamicAudioController>();
        if (seaAudio == null)
        {
            GameObject mgr = GameObject.Find("Manager");
            GameObject audioObj = new GameObject("SeaDynamicAudio");
            if (mgr != null) audioObj.transform.SetParent(mgr.transform, false);
            seaAudio = audioObj.AddComponent<SeaDynamicAudioController>();
        }

        SerializedObject audioSo = new SerializedObject(seaAudio);
        audioSo.FindProperty("speedboatEngineClip").objectReferenceValue = LoadSeaClip("Speedboat_Engine_Loop.wav");
        audioSo.FindProperty("usvEngineClip").objectReferenceValue = LoadSeaClip("USV_Waterjet_Loop.wav");
        audioSo.FindProperty("seaRushClip").objectReferenceValue = LoadSeaClip("Sea_Waves_Rush_Loop.wav");
        audioSo.FindProperty("shieldHumClip").objectReferenceValue = LoadSeaClip("Shield_Active_Hum_Loop.wav");

        SerializedProperty slamProp = audioSo.FindProperty("waveSlamClips");
        AudioClip[] slams =
        {
            LoadSeaClip("Wave_Slam_Splash_01.wav"),
            LoadSeaClip("Wave_Slam_Splash_02.wav"),
            LoadSeaClip("Wave_Slam_Splash_03.wav")
        };
        slamProp.arraySize = slams.Length;
        for (int i = 0; i < slams.Length; i++)
            slamProp.GetArrayElementAtIndex(i).objectReferenceValue = slams[i];

        audioSo.FindProperty("shieldShatterClip").objectReferenceValue = LoadSeaClip("Shield_Shatter_Impact.wav");
        audioSo.FindProperty("shieldExtendClip").objectReferenceValue = LoadSeaClip("Shield_Extend_Chime.wav");
        audioSo.FindProperty("boostExtendClip").objectReferenceValue = LoadSeaClip("Boost_Extend_Surge.wav");
        audioSo.FindProperty("targetLockPingClip").objectReferenceValue = LoadSeaClip("Target_Lock_Ping.wav");
        audioSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(seaAudio);
        sb.AppendLine("Wired all 11 real marine audio clips into SeaDynamicAudioController in GameScene.");

        // 3b. Balance GameMusicController & GameAudioController mix so marine SFX & combat audio pop cleanly
        GameMusicController musicCtrl = UnityEngine.Object.FindFirstObjectByType<GameMusicController>();
        if (musicCtrl != null)
        {
            SerializedObject mso = new SerializedObject(musicCtrl);
            mso.FindProperty("waitingVolume").floatValue = 0.46f;
            mso.FindProperty("gameVolume").floatValue = 0.50f;
            mso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(musicCtrl);
            sb.AppendLine("Balanced GameMusicController volumes (waiting=0.46, game=0.50).");
        }

        GameAudioController gameAudio = UnityEngine.Object.FindFirstObjectByType<GameAudioController>();
        if (gameAudio != null)
        {
            SerializedObject gso = new SerializedObject(gameAudio);
            RaiseAudioSourceVol(gso, "shieldSource", 0.68f);
            RaiseAudioSourceVol(gso, "speedBoostSource", 0.68f);
            sb.AppendLine("Raised GameAudioController Shield & SpeedBoost source volumes to 0.68.");
        }

        // 3c. Remove legacy Shahed-136 airplane propeller ("Engine Sound") & blizzard ("Wind Sound") from GameScene
        RemoveLegacyAircraftAudio(scene, sb);

        // 3d. Configure ShieldController & GreyscaleShieldBubble in GameScene
        ShieldController shieldCtrl = UnityEngine.Object.FindFirstObjectByType<ShieldController>();
        if (shieldCtrl != null)
        {
            SerializedObject sso = new SerializedObject(shieldCtrl);
            sso.FindProperty("shieldScale").floatValue = 1.0f;
            sso.FindProperty("scaleDuration").floatValue = 0.28f;
            sso.FindProperty("visualLeadTime").floatValue = 0.28f;
            sso.FindProperty("warningThreshold").floatValue = 2.5f;
            sso.FindProperty("haloRingMaterial").objectReferenceValue = haloMat;

            GameObject shieldVisual = sso.FindProperty("shieldVisual").objectReferenceValue as GameObject;
            sso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shieldCtrl);

            if (shieldVisual != null)
            {
                shieldVisual.transform.localPosition = Vector3.zero;
                shieldVisual.transform.localRotation = Quaternion.identity;
                shieldVisual.transform.localScale = Vector3.one;

                Transform bubbleTf = shieldVisual.transform.Find("GreyscaleShieldBubble");
                if (bubbleTf != null)
                {
                    bubbleTf.localPosition = new Vector3(0f, 0.62f, 0.25f);
                    bubbleTf.localRotation = Quaternion.identity;
                    bubbleTf.localScale = new Vector3(2.55f, 2.25f, 5.20f);

                    MeshRenderer mr = bubbleTf.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.sharedMaterial = shieldMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        EditorUtility.SetDirty(mr);
                    }
                    EditorUtility.SetDirty(bubbleTf);
                }
                EditorUtility.SetDirty(shieldVisual);
                sb.AppendLine("Configured Shield Interface & GreyscaleShieldBubble with Tactical Energy Shield shader, fitted scale, and zero shadows.");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        sb.AppendLine("Saved GameScene.unity.");
    }

    [MenuItem("Tools/Sea/Remove Legacy Aircraft Audio & Reimport Sea Audio")]
    public static void CleanLegacyAudioOnly()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== Cleaning Legacy Aircraft Audio & Reimporting Mastered Vessel Engines ===");
        try
        {
            // Reimport all mastered WAVs in Assets/Sounds/Sea with WebGL-safe Vorbis + DecompressOnLoad
            string[] seaClips = Directory.GetFiles(Path.GetFullPath(SeaSoundFolder), "*.wav");
            foreach (string fullPath in seaClips)
            {
                string relPath = SeaSoundFolder + "/" + Path.GetFileName(fullPath);
                AssetDatabase.ImportAsset(relPath, ImportAssetOptions.ForceUpdate);
                AudioImporter imp = AssetImporter.GetAtPath(relPath) as AudioImporter;
                if (imp != null)
                {
                    AudioImporterSampleSettings ss = imp.defaultSampleSettings;
                    ss.loadType = AudioClipLoadType.DecompressOnLoad;
                    ss.compressionFormat = AudioCompressionFormat.Vorbis;
                    ss.quality = 0.68f;
                    ss.preloadAudioData = true;
                    imp.defaultSampleSettings = ss;
                    imp.SaveAndReimport();
                }
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RemoveLegacyAircraftAudio(scene, sb);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // Delete obsolete airplane propeller & blizzard wind audio assets so they can never play or bloat WebGL
            string[] legacyAssets =
            {
                "Assets/Enviroment/Sounds/Firefly_audio_Ultra-realistic_Shahed-136___Geran-2_UAV_engine_id_variation1.wav",
                "Assets/Enviroment/Sounds/dragon-studio-heavy-blizzard-wind-gust-515271.mp3",
                "Assets/Sounds/SFX/Carier-Drone-Sound.wav"
            };
            foreach (string asset in legacyAssets)
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset) != null)
                {
                    AssetDatabase.DeleteAsset(asset);
                    sb.AppendLine("Deleted legacy aircraft audio asset: " + asset);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine("STATUS: SUCCESS");
            Debug.Log("[SeaAudioAndShieldUpgrader] Legacy aircraft audio removed & mastered vessel engines reimported!");
        }
        catch (Exception ex)
        {
            sb.AppendLine("STATUS: ERROR - " + ex.Message);
            Debug.LogException(ex);
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, sb.ToString());
        }
    }

    private static void RemoveLegacyAircraftAudio(Scene scene, StringBuilder sb)
    {
        AudioSource[] allSources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int removed = 0;
        foreach (AudioSource src in allSources)
        {
            if (src == null) continue;
            string goName = src.gameObject.name;
            string clipName = src.clip != null ? src.clip.name : "";
            bool isLegacyPropOrWind =
                string.Equals(goName, "Engine Sound", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(goName, "Wind Sound", StringComparison.OrdinalIgnoreCase) ||
                clipName.IndexOf("Shahed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                clipName.IndexOf("blizzard", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isLegacyPropOrWind)
            {
                sb.AppendLine($"Removed legacy aircraft AudioSource GO '{goName}' (clip='{clipName}') from GameScene.");
                UnityEngine.Object.DestroyImmediate(src.gameObject);
                removed++;
            }
        }
        sb.AppendLine($"Total legacy aircraft AudioSources removed: {removed}");
    }

    private static AudioClip LoadSeaClip(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(SeaSoundFolder + "/" + fileName);
    }

    private static void RaiseAudioSourceVol(SerializedObject so, string propName, float vol)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null && p.objectReferenceValue is AudioSource src)
        {
            src.volume = vol;
            EditorUtility.SetDirty(src);
        }
    }

    // =========================================================================
    // 4. Engine Boost + Non-Lethal Hull Impacts + Refraction Lens Droplets + Particle Pack Fire Catalog
    // =========================================================================

    [MenuItem("Tools/Sea/Upgrade Engine Mix, Lens Refraction & Particle Pack Burn VFX")]
    public static void UpgradeVfxAudioAndLensPack()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== Endless In Sea: Engine Boost + Hull Impacts + Refraction Droplets + Particle Pack Fire ===");

        try
        {
            EnsureFolders();

            // 1. Convert newly downloaded Mixkit non-lethal hull collision / scrape MP3s into normalized WAVs
            if (Directory.Exists(CandidateDir))
            {
                string[] impactSources =
                {
                    "hull_wood_thud_2182.mp3",
                    "hull_metal_hit_2980.mp3",
                    "hull_rock_scrape_756.mp3",
                    "hull_heavy_crunch_1687.mp3"
                };

                string rawFullDir = Path.GetFullPath(RawTempFolder);
                Directory.CreateDirectory(rawFullDir);

                bool copiedAny = false;
                foreach (string fname in impactSources)
                {
                    string src = Path.Combine(CandidateDir, fname);
                    if (File.Exists(src))
                    {
                        File.Copy(src, Path.Combine(rawFullDir, fname), true);
                        copiedAny = true;
                    }
                }

                if (copiedAny)
                {
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    foreach (string fname in impactSources)
                    {
                        string assetPath = RawTempFolder + "/" + fname;
                        AudioImporter imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                        if (imp != null)
                        {
                            AudioImporterSampleSettings ss = imp.defaultSampleSettings;
                            ss.loadType = AudioClipLoadType.DecompressOnLoad;
                            ss.compressionFormat = AudioCompressionFormat.PCM;
                            ss.preloadAudioData = true;
                            imp.defaultSampleSettings = ss;
                            imp.SaveAndReimport();
                        }
                    }

                    ExportTrimmedOneShot("hull_wood_thud_2182.mp3", "Hull_Bump_Wood.wav", maxDurSec: 0.75f, targetPeak: 0.94f, sb);
                    ExportTrimmedOneShot("hull_metal_hit_2980.mp3", "Hull_Bump_Metal.wav", maxDurSec: 0.95f, targetPeak: 0.94f, sb);
                    ExportTrimmedOneShot("hull_rock_scrape_756.mp3", "Hull_Rock_Scrape.wav", maxDurSec: 0.90f, targetPeak: 0.92f, sb);
                    ExportTrimmedOneShot("hull_heavy_crunch_1687.mp3", "Hull_Heavy_Crunch.wav", maxDurSec: 1.35f, targetPeak: 0.95f, sb);

                    AssetDatabase.DeleteAsset(RawTempFolder);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }

            // 2. Reimport ALL WAVs in Assets/Sounds/Sea/ (including loud-mastered Engine Loops & new Hull Impacts)
            string[] seaClips = Directory.GetFiles(Path.GetFullPath(SeaSoundFolder), "*.wav");
            foreach (string fullPath in seaClips)
            {
                string relPath = SeaSoundFolder + "/" + Path.GetFileName(fullPath);
                AssetDatabase.ImportAsset(relPath, ImportAssetOptions.ForceUpdate);
                AudioImporter imp = AssetImporter.GetAtPath(relPath) as AudioImporter;
                if (imp != null)
                {
                    AudioImporterSampleSettings ss = imp.defaultSampleSettings;
                    ss.loadType = AudioClipLoadType.DecompressOnLoad;
                    ss.compressionFormat = AudioCompressionFormat.Vorbis;
                    ss.quality = 0.70f;
                    ss.preloadAudioData = true;
                    imp.defaultSampleSettings = ss;
                    imp.SaveAndReimport();
                }
            }
            sb.AppendLine($"Reimported {seaClips.Length} Sea WAV clips with DecompressOnLoad + Vorbis.");

            // 3. Create / update real-time URP Camera Lens Water Droplet refraction material
            const string dropletMatPath = "Assets/GreyscaleSea/Materials/CameraLensDroplet.mat";
            Shader dropletShader = Shader.Find("Custom/URP_CameraLensDroplet");
            Material dropletMat = AssetDatabase.LoadAssetAtPath<Material>(dropletMatPath);
            if (dropletShader != null)
            {
                if (dropletMat == null)
                {
                    dropletMat = new Material(dropletShader);
                    AssetDatabase.CreateAsset(dropletMat, dropletMatPath);
                }
                else
                {
                    dropletMat.shader = dropletShader;
                }
                dropletMat.SetFloat("_RefractStrength", 0.030f);
                dropletMat.SetFloat("_ChromaticSplit", 0.0038f);
                dropletMat.SetFloat("_BlurSpread", 0.0022f);
                dropletMat.SetColor("_WaterTint", new Color(0.95f, 0.99f, 1.0f, 1.0f));
                EditorUtility.SetDirty(dropletMat);
                sb.AppendLine("Configured CameraLensDroplet.mat with Custom/URP_CameraLensDroplet.");
            }
            else
            {
                sb.AppendLine("WARNING: Custom/URP_CameraLensDroplet shader not found!");
            }

            // 4. Ensure Mobile_RPAsset also has RequireOpaqueTexture enabled so WebGL gets live lens refraction!
            string[] rpPaths = { "Assets/Settings/Mobile_RPAsset.asset", "Assets/Settings/PC_RPAsset.asset" };
            foreach (string rpPath in rpPaths)
            {
                UnityEngine.Object rpAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rpPath);
                if (rpAsset != null)
                {
                    SerializedObject rpso = new SerializedObject(rpAsset);
                    SerializedProperty pOp = rpso.FindProperty("m_RequireOpaqueTexture");
                    if (pOp != null && !pOp.boolValue)
                    {
                        pOp.boolValue = true;
                        rpso.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(rpAsset);
                        sb.AppendLine($"Enabled m_RequireOpaqueTexture on {rpPath}.");
                    }
                }
            }

            // 5. Load & URP-audit all 7 Unity Particle Pack prefabs (upgrade any legacy/pink shader automatically)
            string ppBase = "Assets/UnityTechnologies/ParticlePack/EffectExamples";
            GameObject pSmallExp = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Fire & Explosion Effects/Prefabs/SmallExplosion.prefab");
            GameObject pBigExp = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Fire & Explosion Effects/Prefabs/BigExplosion.prefab");
            GameObject pMedFlames = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Fire & Explosion Effects/Prefabs/MediumFlames.prefab");
            GameObject pLargeFlames = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Fire & Explosion Effects/Prefabs/LargeFlames.prefab");
            GameObject pSmoke = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab");
            GameObject pMetalImp = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Weapon Effects/Prefabs/MetalImpacts.prefab");
            GameObject pStoneImp = AssetDatabase.LoadAssetAtPath<GameObject>($"{ppBase}/Weapon Effects/Prefabs/StoneImpacts.prefab");

            GameObject[] allPackPrefabs = { pSmallExp, pBigExp, pMedFlames, pLargeFlames, pSmoke, pMetalImp, pStoneImp };
            int upgradedMats = AuditAndUpgradeParticlePackMaterialsForURP(allPackPrefabs, sb);
            sb.AppendLine($"URP Particle Pack shader audit complete (upgraded {upgradedMats} legacy material(s)).");

            // 6. Wire GameScene.unity: SeaDynamicAudio, GameMusicController ducking, CameraWaterSplashOverlay, SeaVfxCatalog
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject mgr = GameObject.Find("Manager");

            // 6a. Wire new hull impact clips & ensure engine loops are wired in SeaDynamicAudio
            SeaDynamicAudioController seaAudio = UnityEngine.Object.FindFirstObjectByType<SeaDynamicAudioController>(FindObjectsInactive.Include);
            if (seaAudio != null)
            {
                SerializedObject aso = new SerializedObject(seaAudio);
                aso.FindProperty("speedboatEngineClip").objectReferenceValue = LoadSeaClip("Speedboat_Engine_Loop.wav");
                aso.FindProperty("usvEngineClip").objectReferenceValue = LoadSeaClip("USV_Waterjet_Loop.wav");

                SerializedProperty bumpArr = aso.FindProperty("hullBumpClips");
                AudioClip woodBump = LoadSeaClip("Hull_Bump_Wood.wav");
                AudioClip metalBump = LoadSeaClip("Hull_Bump_Metal.wav");
                bumpArr.arraySize = 2;
                bumpArr.GetArrayElementAtIndex(0).objectReferenceValue = woodBump;
                bumpArr.GetArrayElementAtIndex(1).objectReferenceValue = metalBump;

                aso.FindProperty("hullRockScrapeClip").objectReferenceValue = LoadSeaClip("Hull_Rock_Scrape.wav");
                aso.FindProperty("hullHeavyCrunchClip").objectReferenceValue = LoadSeaClip("Hull_Heavy_Crunch.wav");
                aso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(seaAudio);
                sb.AppendLine("Wired boosted Engine clips + 4 real Hull Impact/Scrape clips into SeaDynamicAudio.");
            }

            // 6b. Duck background music cleanly so Speedboat & USV engines are unmistakably loud & punchy!
            GameMusicController musicCtrl = UnityEngine.Object.FindFirstObjectByType<GameMusicController>(FindObjectsInactive.Include);
            if (musicCtrl != null)
            {
                SerializedObject mso = new SerializedObject(musicCtrl);
                mso.FindProperty("waitingVolume").floatValue = 0.26f;
                mso.FindProperty("gameVolume").floatValue = 0.30f;
                mso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(musicCtrl);
                sb.AppendLine("Balanced GameMusicController (waiting=0.26, game=0.30) so vessel engines stand out clearly.");
            }

            // 6c. Wire persistent CameraWaterSplashOverlay with CameraLensDroplet.mat so WebGL never strips the shader!
            CameraWaterSplashController splashCtrl = UnityEngine.Object.FindFirstObjectByType<CameraWaterSplashController>(FindObjectsInactive.Include);
            if (splashCtrl == null)
            {
                GameObject spGo = new GameObject("CameraWaterSplashOverlay");
                splashCtrl = spGo.AddComponent<CameraWaterSplashController>();
            }
            if (dropletMat != null)
            {
                SerializedObject spso = new SerializedObject(splashCtrl);
                spso.FindProperty("dropletRefractionMaterial").objectReferenceValue = dropletMat;
                spso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(splashCtrl);
                sb.AppendLine("Wired CameraWaterSplashOverlay with CameraLensDroplet.mat in GameScene.");
            }

            // 6d. Wire SeaVfxCatalog with all 7 Unity Particle Pack prefabs!
            SeaVfxCatalog vfxCat = UnityEngine.Object.FindFirstObjectByType<SeaVfxCatalog>(FindObjectsInactive.Include);
            if (vfxCat == null)
            {
                GameObject vfxGo = new GameObject("SeaVfxCatalog");
                if (mgr != null) vfxGo.transform.SetParent(mgr.transform, false);
                vfxCat = vfxGo.AddComponent<SeaVfxCatalog>();
            }
            SerializedObject vso = new SerializedObject(vfxCat);
            vso.FindProperty("smallExplosionPrefab").objectReferenceValue = pSmallExp;
            vso.FindProperty("bigExplosionPrefab").objectReferenceValue = pBigExp;
            vso.FindProperty("mediumFlamesPrefab").objectReferenceValue = pMedFlames;
            vso.FindProperty("largeFlamesPrefab").objectReferenceValue = pLargeFlames;
            vso.FindProperty("smokeEffectPrefab").objectReferenceValue = pSmoke;
            vso.FindProperty("metalImpactsPrefab").objectReferenceValue = pMetalImp;
            vso.FindProperty("stoneImpactsPrefab").objectReferenceValue = pStoneImp;
            vso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(vfxCat);
            sb.AppendLine("Wired SeaVfxCatalog in GameScene with 7 Unity Particle Pack prefabs.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine("STATUS: SUCCESS");
            Debug.Log("[SeaAudioAndShieldUpgrader] VFX + Audio + Refraction Droplets Upgrade SUCCESS!");
        }
        catch (Exception ex)
        {
            sb.AppendLine("STATUS: ERROR - " + ex.Message + "\n" + ex.StackTrace);
            Debug.LogException(ex);
        }
        finally
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, sb.ToString());
        }
    }

    private static int AuditAndUpgradeParticlePackMaterialsForURP(GameObject[] prefabs, StringBuilder sb)
    {
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpUnlit == null) return 0;

        int upgraded = 0;
        var visited = new System.Collections.Generic.HashSet<Material>();

        foreach (GameObject prefab in prefabs)
        {
            if (prefab == null) continue;
            ParticleSystemRenderer[] renderers = prefab.GetComponentsInChildren<ParticleSystemRenderer>(true);
            foreach (ParticleSystemRenderer r in renderers)
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !visited.Add(m)) continue;

                    string shName = m.shader != null ? m.shader.name : "NULL";
                    bool isUrp = shName.StartsWith("Universal Render Pipeline/", StringComparison.OrdinalIgnoreCase)
                              || shName.StartsWith("Shader Graphs/", StringComparison.OrdinalIgnoreCase)
                              || shName.StartsWith("Custom/", StringComparison.OrdinalIgnoreCase);

                    if (!isUrp)
                    {
                        Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                        Color tint = m.HasProperty("_TintColor") ? m.GetColor("_TintColor")
                                   : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                        bool additive = shName.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0;

                        m.shader = urpUnlit;
                        if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2f : 0f);
                        if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                        if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
                        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        if (additive) m.EnableKeyword("_BLENDMODE_ADD");
                        m.renderQueue = 3000;
                        EditorUtility.SetDirty(m);
                        upgraded++;
                        sb.AppendLine($"  Upgraded ParticlePack material '{m.name}' from '{shName}' -> URP Particles/Unlit (additive={additive}).");
                    }
                }
            }
        }
        return upgraded;
    }
}
