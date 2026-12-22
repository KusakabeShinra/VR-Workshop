using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Подготовка ассетов робота-помощника: модель, текстуры, анимации (idle + реакции),
/// нарезка голоса робота из режима в отдельные WAV-фоны и фоновая музыка.
/// </summary>
public static class AssistantAssets
{
    public const string ModelPath = BuilderPaths.Art + "/Models/Assistant/SM_AssistantRobot.fbx";
    public const string AnimationDir = BuilderPaths.Art + "/Models/Assistant/Animations";
    public const string IdleClipPath = AnimationDir + "/Anim_Idle_1.anim";
    public const string IdleClipName = "Anim_Idle_1";
    public const string BaseColorPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Albedo.png";
    public const string NormalPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Normal.png";
    public const string EmissionPath = BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_Emission.png";
    public const string MetallicSmoothnessPath =
        BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_MetallicSmoothness.png";
    public const string ScreenEmotionPath =
        BuilderPaths.Art + "/Textures/Assistant/T_AssistantRobot_ScreenEmotions.png";
    public const string ScreenShaderName = "Neuro/Animated Screen";
    public const string ScreenMaterialPath = BuilderPaths.Materials + "/M_AssistantRobot_Screen.mat";
    public const string ControllerPath = BuilderPaths.Art + "/Models/Assistant/AC_AssistantRobot.controller";
    public const string VideoPath = BuilderPaths.Ress + "/Video/AV_Onboarding.webm";
    public const string RenderTexturePath = BuilderPaths.Ress + "/Video/RT_VideoTutorial.renderTexture";
    public const string VoiceFullPath = BuilderPaths.Ress + "/Audio/Voices/AV_Robot_Full.mp3";
    public const string MusicPath = BuilderPaths.Ress + "/Audio/Music/AV_Music_Workshop.mp3";
    public const float RobotHeight = 1.95f;
    public const string ScreenRendererName = "Monitor_low";

    // Нейтральная ячейка атласа 4×4 (как в исходном материале M_Neuro_ScreenEmotions).
    public static readonly Vector2 ScreenUVCenter = new Vector2(0.500035f, 0.50681f);
    public const float ScreenUVSpan = 0.99191f;

    public struct ReactionState
    {
        public string trigger;
        public string clipFile;
        public NeuroScreenEmotion.Emotion emotion;

        public ReactionState(string trigger, string clipFile, NeuroScreenEmotion.Emotion emotion)
        {
            this.trigger = trigger;
            this.clipFile = clipFile;
            this.emotion = emotion;
        }
    }

    // Реакции робота из NeuroBots_1 (Anim_*_1): запускаются триггерами из AssistantController
    // и возвращаются в idle по окончании клипа.
    public static readonly ReactionState[] ReactionStates =
    {
        new("Yes", "Anim_Yes_1.anim", NeuroScreenEmotion.Emotion.Happy),
        new("No", "Anim_No_1.anim", NeuroScreenEmotion.Emotion.Angry),
        new("Thinking", "Anim_Thinking_1.anim", NeuroScreenEmotion.Emotion.Thinking),
        new("Curious", "Anim_Curious_1.anim", NeuroScreenEmotion.Emotion.Curious),
        new("Surprised", "Anim_Surprised_1.anim", NeuroScreenEmotion.Emotion.Surprised),
        new("Delight", "Anim_Delight_1.anim", NeuroScreenEmotion.Emotion.Excited),
        new("Laugh", "Anim_Laugh_1.anim", NeuroScreenEmotion.Emotion.Laugh)
    };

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
    // Спецификация совпадает с вызовами Line() в ProjectDataBuilder.CreateLines().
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
        // «Да.» из S04_OK звучит в полной записи раньше — до паузы перед «Нужно сочетать…»,
        // поэтому граница сдвинута: иначе «Да» попадало в конец AV_S04_L02.wav.
        new("S04_L02", 76.500f, 83.400f),
        new("S04_OK", 83.480f, 89.960f),
        new("S04_FAIL", 90.340f, 95.030f),
        new("S05_L01", 95.450f, 103.160f),
        new("S05_L02", 103.570f, 110.430f),
        new("S05_OK", 110.860f, 114.060f),
        new("S05_FAIL", 114.480f, 119.780f),
        // «Помните:» относится к S06_L02 и в записи начинается до паузы перед «усилие, путь…».
        new("S06_L01", 120.200f, 125.150f),
        new("S06_L02", 125.200f, 128.730f),
        new("S06_OK", 129.160f, 133.360f),
        new("S06_FAIL", 133.720f, 136.540f),
        new("S06_END", 136.990f, 142.020f)
    };

    /// <summary>Запас тишины с каждой стороны при нарезке реплики из полной записи.</summary>
    public const float VoicePadSeconds = 0.05f;

    /// <summary>Ожидаемая длительность клипа реплики по границам VoiceSpecs (с запасом по краям).</summary>
    public static bool TryGetVoiceDuration(string lineId, out float duration)
    {
        foreach (var spec in VoiceSpecs)
        {
            if (spec.id != lineId) continue;
            duration = spec.end - spec.start + VoicePadSeconds * 2f;
            return true;
        }
        duration = 0f;
        return false;
    }

    public static void PrepareAll()
    {
        BuilderPaths.EnsureFolder(BuilderPaths.Art + "/Models/Assistant");
        BuilderPaths.EnsureFolder(AnimationDir);
        BuilderPaths.EnsureFolder(BuilderPaths.Art + "/Textures/Assistant");
        BuilderPaths.EnsureFolder(BuilderPaths.Ress + "/Video");
        PrepareVoiceClips();
        PrepareMusic();
        PrepareRobotTextures();
        PrepareRobotModel();
        PrepareRobotClips();
        EnsureAssistantController();
    }

    public static string VoiceClipPath(string lineId) =>
        BuilderPaths.Ress + "/Audio/Voices/AV_" + lineId + ".wav";

    public static string ReactionClipPath(string clipFile) => AnimationDir + "/" + clipFile;

    public static RuntimeAnimatorController EnsureAssistantController()
    {
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        if (idle == null)
        {
            Debug.LogError($"[AssistantAssets] Не найден клип idle робота: {IdleClipPath}");
            return null;
        }

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddMotion(idle);
        var root = controller.layers[0].stateMachine;
        var idleState = root.defaultState;
        if (idleState != null)
        {
            idleState.name = "Idle";
            SetStateEmotion(idleState, NeuroScreenEmotion.Emotion.Neutral);
        }

        foreach (var spec in ReactionStates)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ReactionClipPath(spec.clipFile));
            if (clip == null)
            {
                Debug.LogError($"[AssistantAssets] Не найден клип реакции: {spec.clipFile}");
                continue;
            }

            controller.AddParameter(spec.trigger, AnimatorControllerParameterType.Trigger);
            var state = root.AddState(spec.trigger);
            state.motion = clip;

            var enter = root.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = 0.15f;
            enter.exitTime = 0f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, spec.trigger);

            if (idleState != null)
            {
                var back = state.AddTransition(idleState);
                back.hasExitTime = true;
                back.exitTime = 0.92f;
                back.hasFixedDuration = true;
                back.duration = 0.25f;
            }

            SetStateEmotion(state, spec.emotion);
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void SetStateEmotion(AnimatorState state, NeuroScreenEmotion.Emotion emotion)
    {
        var behaviour = state.AddStateMachineBehaviour<NeuroAnimationEmotion>();
        behaviour.emotion = emotion;
        EditorUtility.SetDirty(behaviour);
        EditorUtility.SetDirty(state);
    }

    private static void PrepareRobotClips()
    {
        SetClipLoop(AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath), true);
        foreach (var spec in ReactionStates)
            SetClipLoop(AssetDatabase.LoadAssetAtPath<AnimationClip>(ReactionClipPath(spec.clipFile)), false);
        AssetDatabase.SaveAssets();
    }

    private static void SetClipLoop(AnimationClip clip, bool loop)
    {
        if (clip == null) return;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        if (settings.loopTime == loop) return;
        settings.loopTime = loop;
        settings.loopBlend = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    // ------------------------------------------------------------------ модель

    private static void PrepareRobotModel()
    {
        var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError($"[AssistantAssets] Не найден импортер модели робота: {ModelPath}");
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
        if (changed) importer.SaveAndReimport();
    }

    // ---------------------------------------------------------------- текстуры

    private static void PrepareRobotTextures()
    {
        // Стиль Aqua Laboratory (синий) из NeuroBots_1: Albedo, Normal, Emission и MetallicSmoothness.
        ConfigureTexture(BaseColorPath, true, TextureImporterType.Default, 2048, false);
        ConfigureTexture(NormalPath, false, TextureImporterType.NormalMap, 2048, false);
        ConfigureTexture(EmissionPath, true, TextureImporterType.Default, 1024, false);
        ConfigureTexture(MetallicSmoothnessPath, false, TextureImporterType.Default, 2048, false);
        // Атлас эмоций экрана 4×4: нужен Clamp, чтобы билинейная фильтрация не задевала соседние лица.
        ConfigureTexture(ScreenEmotionPath, true, TextureImporterType.Default, 2048, false, TextureWrapMode.Clamp);
    }

    private static void ConfigureTexture(string path, bool sRGB, TextureImporterType type, int maxSize,
        bool readable, TextureWrapMode wrapMode = TextureWrapMode.Clamp)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[AssistantAssets] Не найден импортер текстуры: {path}");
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
        if (importer.wrapMode != wrapMode)
        {
            importer.wrapMode = wrapMode;
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------- фоны

    public static void PrepareVoiceClips()
    {
        var full = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceFullPath);
        if (full == null)
        {
            Debug.LogError($"[AssistantAssets] Не найдена полная запись голоса: {VoiceFullPath}");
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
                Debug.LogError("[AssistantAssets] Не удалось загрузить полную запись после импорта");
                return;
            }

            int channels = full.channels;
            int frequency = full.frequency;
            int totalSamples = full.samples;
            var data = new float[totalSamples * channels];
            if (!full.GetData(data, 0))
            {
                Debug.LogError("[AssistantAssets] AudioClip.GetData не вернул данные записи");
                return;
            }

            int padSamples = Mathf.RoundToInt(VoicePadSeconds * frequency);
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
            Debug.Log($"[AssistantAssets] Нарезаны реплики голоса: {VoiceSpecs.Length}");
        }

        foreach (var spec in VoiceSpecs)
        {
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceClipPath(spec.id)) == null)
                Debug.LogError($"[AssistantAssets] Не сгенерирована реплика: {VoiceClipPath(spec.id)}");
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
            Debug.LogError($"[AssistantAssets] Не найден импортер фоновой музыки: {MusicPath}");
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
