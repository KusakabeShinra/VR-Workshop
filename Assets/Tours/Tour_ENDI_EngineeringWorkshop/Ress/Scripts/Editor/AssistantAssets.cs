using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Подготовка ассетов робота-помощника: модель, текстуры, зацикленная анимация idle,
/// нарезка полной озвучки на реплики и настройка фоновой музыки.
/// </summary>
public static class AssistantAssets
{
    public const string ModelPath = BuilderPaths.Art + "/Models/Assistant/SM_AssistantRobot.fbx";
    public const string BaseColorPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_BaseColor.png";
    public const string MetallicPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Metallic.png";
    public const string NormalPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Normal.png";
    public const string RoughnessPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Roughness.png";
    public const string MetallicSmoothnessPath =
        BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_MetallicSmoothness.png";
    public const string ControllerPath = BuilderPaths.Art + "/Models/Assistant/AC_AssistantRobot.controller";
    public const string VoiceFullPath = BuilderPaths.Ress + "/Audio/Voices/AV_Robot_Full.mp3";
    public const string MusicPath = BuilderPaths.Ress + "/Audio/Music/AV_Music_Workshop.mp3";
    public const string IdleClipSuffix = "|idol";
    public const float RobotHeight = 1.95f;

    private struct VoiceSpec
    {
        public string id;
        public float start;
        public float end;

        public VoiceSpec(string id, float start, float end)
        {
            this.id = id;
            this.start = start;
            this.end = end;
        }
    }

    // Границы реплик в полной записи AV_Robot_Full.mp3 (секунды).
    // Порядок совпадает с порядком реплик в ProjectDataBuilder.CreateLines().
    private static readonly VoiceSpec[] VoiceSpecs =
    {
        new("S01_L01", 0.080f, 5.510f),
        new("S01_L02", 5.920f, 9.930f),
        new("S01_L03", 10.330f, 15.450f),
        new("S01_OK", 15.810f, 18.590f),
        new("S01_FAIL", 18.970f, 22.180f),
        new("S02_L01", 22.620f, 28.420f),
        new("S02_L02", 28.890f, 35.390f),
        new("S02_OK", 35.810f, 40.830f),
        new("S02_FAIL", 41.290f, 46.070f),
        new("S03_L01", 46.520f, 53.270f),
        new("S03_L02", 53.670f, 59.540f),
        new("S03_OK", 59.880f, 65.490f),
        new("S03_FAIL", 65.930f, 70.580f),
        new("S04_L01", 71.050f, 76.050f),
        new("S04_L02", 76.500f, 83.920f),
        new("S04_OK", 84.200f, 89.960f),
        new("S04_FAIL", 90.340f, 95.030f),
        new("S05_L01", 95.450f, 103.160f),
        new("S05_L02", 103.570f, 110.430f),
        new("S05_OK", 110.860f, 114.060f),
        new("S05_FAIL", 114.480f, 119.780f),
        new("S06_L01", 120.200f, 125.850f),
        new("S06_L02", 126.090f, 128.730f),
        new("S06_OK", 129.160f, 133.360f),
        new("S06_FAIL", 133.720f, 136.540f),
        new("S06_END", 136.990f, 142.020f)
    };

    public static void PrepareAll()
    {
        BuilderPaths.EnsureFolder(BuilderPaths.Art + "/Models/Assistant");
        BuilderPaths.EnsureFolder(BuilderPaths.Art + "/Textures/Assistant");
        PrepareVoiceClips();
        PrepareMusic();
        PrepareRobotTextures();
        PrepareRobotModel();
        EnsureIdleController();
    }

    public static string VoiceClipPath(string lineId) =>
        BuilderPaths.Ress + "/Audio/Voices/AV_" + lineId + ".wav";

    public static RuntimeAnimatorController EnsureIdleController()
    {
        var clip = LoadIdleClip();
        if (clip == null)
        {
            Debug.LogError("[AssistantAssets] В модели робота не найдена анимация idle/idol");
            return null;
        }

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddMotion(clip);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static AnimationClip LoadIdleClip()
    {
        AnimationClip fallback = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
        {
            if (asset is not AnimationClip clip) continue;
            if (clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
            if (clip.name.EndsWith(IdleClipSuffix, StringComparison.OrdinalIgnoreCase) ||
                clip.name.Equals("idol", StringComparison.OrdinalIgnoreCase))
                return clip;
            if (fallback == null) fallback = clip;
        }
        return fallback;
    }

    // ------------------------------------------------------------------ модель

    private static void PrepareRobotModel()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError($"[AssistantAssets] Не найдена модель робота: {ModelPath}");
            return;
        }

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }
        if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
        if (importer.importCameras) { importer.importCameras = false; changed = true; }
        if (importer.importLights) { importer.importLights = false; changed = true; }
        if (importer.importBlendShapes) { importer.importBlendShapes = false; changed = true; }
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            changed = true;
        }
        if (importer.meshCompression != ModelImporterMeshCompression.Off)
        {
            importer.meshCompression = ModelImporterMeshCompression.Off;
            changed = true;
        }

        var clips = importer.clipAnimations.Length > 0
            ? importer.clipAnimations
            : importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            bool isIdle = clip.name.EndsWith(IdleClipSuffix, StringComparison.OrdinalIgnoreCase) ||
                          clip.name.Equals("idol", StringComparison.OrdinalIgnoreCase);
            if (!isIdle) continue;
            if (!clip.loopTime || !clip.loopPose)
            {
                clip.loopTime = true;
                clip.loopPose = true;
                changed = true;
            }
        }
        if (changed)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    // ---------------------------------------------------------------- текстуры

    private static void PrepareRobotTextures()
    {
        ConfigureTexture(BaseColorPath, true, TextureImporterType.Default, 2048, false);
        ConfigureTexture(NormalPath, false, TextureImporterType.NormalMap, 2048, false);
        ConfigureTexture(MetallicPath, false, TextureImporterType.Default, 2048, true);
        ConfigureTexture(RoughnessPath, false, TextureImporterType.Default, 2048, true);

        CreateMetallicSmoothnessTexture();
        ConfigureTexture(MetallicSmoothnessPath, false, TextureImporterType.Default, 2048, false);

        // Исходные metallic/roughness после сборки общей карты читать не нужно.
        ConfigureTexture(MetallicPath, false, TextureImporterType.Default, 2048, false);
        ConfigureTexture(RoughnessPath, false, TextureImporterType.Default, 2048, false);
    }

    private static void ConfigureTexture(string path, bool sRGB, TextureImporterType type, int maxSize,
        bool readable)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[AssistantAssets] Не найдена текстура: {path}");
            return;
        }

        bool changed = false;
        if (importer.sRGBTexture != sRGB) { importer.sRGBTexture = sRGB; changed = true; }
        if (importer.textureType != type) { importer.textureType = type; changed = true; }
        if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
        {
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            changed = true;
        }
        if (importer.isReadable != readable) { importer.isReadable = readable; changed = true; }
        if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
        if (importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    private static void CreateMetallicSmoothnessTexture()
    {
        var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(MetallicPath);
        var roughness = AssetDatabase.LoadAssetAtPath<Texture2D>(RoughnessPath);
        if (metallic == null || roughness == null)
        {
            Debug.LogError("[AssistantAssets] Не удалось загрузить metallic/roughness для карты робота");
            return;
        }

        int width = metallic.width;
        int height = metallic.height;
        Color32[] metalPixels;
        Color32[] roughPixels;
        try
        {
            metalPixels = metallic.GetPixels32();
            roughPixels = roughness.GetPixels32();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AssistantAssets] Не удалось прочитать текстуры робота: {ex.Message}");
            return;
        }

        bool sameSize = roughness.width == width && roughness.height == height;
        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte m = metalPixels[i].r;
            byte smoothness;
            if (sameSize)
            {
                smoothness = (byte)(255 - roughPixels[i].r);
            }
            else
            {
                int x = i % width;
                int y = i / width;
                var r = roughness.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
                smoothness = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - r.grayscale) * 255f), 0, 255);
            }
            pixels[i] = new Color32(m, 0, 0, smoothness);
        }

        var combined = new Texture2D(width, height, TextureFormat.RGBA32, false);
        combined.SetPixels32(pixels);
        combined.Apply();
        var png = combined.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(combined);

        string fullPath = Path.GetFullPath(MetallicSmoothnessPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
        File.WriteAllBytes(fullPath, png);
        AssetDatabase.ImportAsset(MetallicSmoothnessPath, ImportAssetOptions.ForceUpdate);
    }

    // ------------------------------------------------------------------- звук

    public static void PrepareVoiceClips()
    {
        var full = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceFullPath);
        if (full == null)
        {
            Debug.LogError($"[AssistantAssets] Не найдена полная озвучка: {VoiceFullPath}");
            return;
        }

        var specsSignature = string.Join(";", VoiceSpecs.Select(s => $"{s.id}:{s.start:0.000}-{s.end:0.000}"));
        string stampPath = Path.Combine(Application.dataPath, "..", "Library", "AssistantVoiceSegments.txt");
        bool upToDate = File.Exists(stampPath) && File.ReadAllText(stampPath) == specsSignature;
        foreach (var spec in VoiceSpecs)
        {
            if (!File.Exists(VoiceClipPath(spec.id)))
            {
                upToDate = false;
                break;
            }
        }

        if (!upToDate)
        {
            ConfigureFullVoiceImporter();
            full = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceFullPath);
            if (full == null)
            {
                Debug.LogError("[AssistantAssets] Не удалось загрузить полную озвучку после импорта");
                return;
            }

            int channels = full.channels;
            int frequency = full.frequency;
            int totalSamples = full.samples;
            var data = new float[totalSamples * channels];
            if (!full.GetData(data, 0))
            {
                Debug.LogError("[AssistantAssets] AudioClip.GetData не вернул данные озвучки");
                return;
            }

            const float padSeconds = 0.05f;
            int padSamples = Mathf.RoundToInt(padSeconds * frequency);
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(0.008f * frequency));

            foreach (var spec in VoiceSpecs)
            {
                int startSample = Mathf.Clamp(Mathf.RoundToInt(spec.start * frequency) - padSamples, 0, totalSamples);
                int endSample = Mathf.Clamp(Mathf.RoundToInt(spec.end * frequency) + padSamples, 0, totalSamples);
                int length = Mathf.Max(0, endSample - startSample);
                var mono = new float[length];
                for (int i = 0; i < length; i++)
                {
                    int sourceIndex = (startSample + i) * channels;
                    float sum = 0f;
                    for (int ch = 0; ch < channels; ch++) sum += data[sourceIndex + ch];
                    float value = sum / channels;
                    float gain = 1f;
                    if (i < fadeSamples) gain = i / (float)fadeSamples;
                    else if (i >= length - fadeSamples) gain = (length - 1 - i) / (float)fadeSamples;
                    mono[i] = value * gain;
                }

                string path = VoiceClipPath(spec.id);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
                WriteWav(path, mono, frequency);
            }

            File.WriteAllText(stampPath, specsSignature);
            AssetDatabase.Refresh();
            foreach (var spec in VoiceSpecs)
                ConfigureVoiceClipImporter(VoiceClipPath(spec.id));
            AssetDatabase.SaveAssets();
            Debug.Log($"[AssistantAssets] Нарезано реплик озвучки: {VoiceSpecs.Length}");
        }

        foreach (var spec in VoiceSpecs)
        {
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceClipPath(spec.id)) == null)
                Debug.LogError($"[AssistantAssets] Не импортирована озвучка: {VoiceClipPath(spec.id)}");
        }
    }

    private static void ConfigureFullVoiceImporter()
    {
        var importer = AssetImporter.GetAtPath(VoiceFullPath) as AudioImporter;
        if (importer == null) return;
        var settings = importer.defaultSampleSettings;
        bool changed = false;
        if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            changed = true;
        }
        if (settings.compressionFormat != AudioCompressionFormat.PCM)
        {
            settings.compressionFormat = AudioCompressionFormat.PCM;
            changed = true;
        }
        if (!settings.preloadAudioData) { settings.preloadAudioData = true; changed = true; }
        if (importer.loadInBackground) { importer.loadInBackground = false; changed = true; }
        if (changed)
        {
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    private static void ConfigureVoiceClipImporter(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return;
        var settings = importer.defaultSampleSettings;
        bool changed = false;
        if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            changed = true;
        }
        if (settings.compressionFormat != AudioCompressionFormat.PCM)
        {
            settings.compressionFormat = AudioCompressionFormat.PCM;
            changed = true;
        }
        if (!settings.preloadAudioData) { settings.preloadAudioData = true; changed = true; }
        if (changed)
        {
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    private static void WriteWav(string path, float[] mono, int frequency)
    {
        int byteCount = mono.Length * 2;
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + byteCount);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(frequency);
        writer.Write(frequency * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(byteCount);
        for (int i = 0; i < mono.Length; i++)
        {
            float value = Mathf.Clamp(mono[i], -1f, 1f);
            writer.Write((short)Mathf.RoundToInt(value * 32767f));
        }
    }

    public static void PrepareMusic()
    {
        var importer = AssetImporter.GetAtPath(MusicPath) as AudioImporter;
        if (importer == null)
        {
            Debug.LogError($"[AssistantAssets] Не найдена фоновая музыка: {MusicPath}");
            return;
        }

        var settings = importer.defaultSampleSettings;
        bool changed = false;
        if (settings.loadType != AudioClipLoadType.CompressedInMemory)
        {
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            changed = true;
        }
        if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
        {
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            changed = true;
        }
        if (Mathf.Abs(settings.quality - 0.6f) > 0.001f)
        {
            settings.quality = 0.6f;
            changed = true;
        }
        if (!settings.preloadAudioData) { settings.preloadAudioData = true; changed = true; }
        if (importer.loadInBackground) { importer.loadInBackground = false; changed = true; }
        if (changed)
        {
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
