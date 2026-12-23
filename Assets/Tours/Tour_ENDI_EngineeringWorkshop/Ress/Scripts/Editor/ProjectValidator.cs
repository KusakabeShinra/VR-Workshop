using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

public static class ProjectValidator
{
    private static readonly List<string> Errors = new();
    private static readonly List<string> Warnings = new();

    [MenuItem("Tools/VR Workshop/Validate Main Scenes")]
    public static void ValidateAll()
    {
        foreach (var scenePath in new[]
                 {
                     BuilderPaths.Scenes + "/Main_Stage2.unity",
                     BuilderPaths.Scenes + "/Main_Stage3.unity",
                     BuilderPaths.Scenes + "/Main_Stage4.unity",
                     BuilderPaths.Scenes + "/Main_Stage5.unity"
                 })
        {
            ValidateScene(scenePath);
            if (Errors.Count > 0) break;
        }
    }

    public static void ValidateStage5() => ValidateScene(BuilderPaths.Scenes + "/Main_Stage5.unity");

    private static void ValidateScene(string scenePath)
    {
        Errors.Clear();
        Warnings.Clear();

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();

        Debug.Log($"[Validate] ===== {scenePath} =====");

        int missingScripts = 0;
        foreach (var t in all)
        {
            foreach (var component in t.GetComponents<MonoBehaviour>())
            {
                if (component != null) continue;
                missingScripts++;
                Errors.Add($"Missing script on '{t.name}' (path: {GetPath(t)})");
            }
        }
        if (missingScripts > 0) Errors.Add($"Missing scripts: {missingScripts}");

        ValidateStructure();
        ValidateFonts();
        ValidateUiPrefabs();
        ValidateStageGraph(roots);
        ValidateLogic();
        ValidateUi(roots);
        ValidateScreens(roots, all);
        ValidateMechanics(roots, all);
        ValidateHighlights(roots);
        ValidateEnvironment(roots, all);
        ValidateGameModes(roots);
        ValidateXr(roots);
        ValidateControlsAndFields(roots);
        ValidateIntroVideo(roots);
        ValidateMotionAndCollisions(roots, all);
        ValidateAudioAndAssistant(roots);

        foreach (var warning in Warnings) Debug.LogWarning("[Validate] " + warning);
        foreach (var error in Errors) Debug.LogError("[Validate] " + error);
        Debug.Log($"[Validate] {scenePath}: ошибок {Errors.Count}, предупреждений {Warnings.Count}");

        if (Errors.Count > 0)
            throw new InvalidOperationException($"Валидация {scenePath} не пройдена: {Errors.Count} ошибок");
    }

    private static void ValidateStructure()
    {
        if (!AssetDatabase.IsValidFolder(BuilderPaths.Materials))
            Errors.Add($"Нет папки материалов: {BuilderPaths.Materials}");

        if (!AssetDatabase.IsValidFolder(BuilderPaths.ExternalAssets))
            Errors.Add($"Нет папки сторонних ассетов: {BuilderPaths.ExternalAssets}");

        int materialCount = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { BuilderPaths.Ress }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)) continue;
            materialCount++;
            if (!path.StartsWith(BuilderPaths.Materials + "/", StringComparison.Ordinal))
                Errors.Add($"Материал вне Materials Library: {path}");
        }

        if (materialCount == 0)
            Errors.Add("В Materials Library нет ни одного .mat");
    }

    private static void ValidateFonts()
    {
        foreach (var path in new[] { BuilderPaths.Fonts + "/FA_UI.asset", BuilderPaths.Fonts + "/FA_Title.asset" })
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                Errors.Add($"Не найден TMP Font Asset: {path}");
                continue;
            }

            if (font.sourceFontFile == null) Warnings.Add($"{font.name}: не задан sourceFontFile");
            if (font.material == null) Errors.Add($"{font.name}: нет материала");
            if (font.atlasTextures == null || font.atlasTextures.Length == 0 || font.atlasTextures[0] == null)
                Errors.Add($"{font.name}: нет атласа");
        }
    }

    private static void ValidateStageGraph(GameObject[] roots)
    {
        var manager = FindOne<StageManager>(roots, "StageManager");
        var assistant = FindOne<AssistantController>(roots, "AssistantController");
        if (manager == null || assistant == null) return;

        var serialized = new SerializedObject(manager);
        var stages = serialized.FindProperty("_stages");
        if (stages == null)
        {
            Errors.Add("StageManager: нет списка _stages");
            return;
        }

        if (stages.arraySize != 6) Errors.Add($"StageManager: этапов {stages.arraySize}, ожидалось 6");
        var ids = new List<string>();
        for (int i = 0; i < stages.arraySize; i++)
        {
            var data = stages.GetArrayElementAtIndex(i).FindPropertyRelative("data").objectReferenceValue as StageData;
            if (data == null)
            {
                Errors.Add($"StageManager: этап {i} без StageData");
                continue;
            }
            ids.Add(data.stageId);
            foreach (var lineId in data.entryLineIds)
            {
                if (!assistant.HasLine(lineId))
                    Errors.Add($"StageManager {data.stageId}: нет реплики '{lineId}'");
                // Исходы и финальная реплика запускаются только действиями игрока, а не входом в этап.
                if (lineId.EndsWith("_OK", StringComparison.Ordinal) || lineId.EndsWith("_FAIL", StringComparison.Ordinal) ||
                    lineId.EndsWith("_END", StringComparison.Ordinal))
                    Errors.Add($"StageManager {data.stageId}: реплика '{lineId}' не должна входить в entryLineIds");
            }

            // S01_L03 («Груз слишком тяжёлый…») звучит только после захвата груза (StageFlow.OnInteraction).
            if (data.stageId == "S01" && Array.IndexOf(data.entryLineIds ?? Array.Empty<string>(), "S01_L03") >= 0)
                Errors.Add("StageManager S01: реплика S01_L03 не должна входить в entryLineIds — она звучит после захвата груза");
        }
        if (string.Join(",", ids) != "S01,S02,S03,S04,S05,S06")
            Errors.Add($"Порядок этапов: {string.Join(",", ids)}");

        var assistantSerialized = new SerializedObject(assistant);
        if (assistantSerialized.FindProperty("_library").objectReferenceValue == null)
            Errors.Add("AssistantController: не назначена библиотека реплик");
        if (assistantSerialized.FindProperty("_subtitleText").objectReferenceValue == null)
            Errors.Add("AssistantController: не назначен текст субтитров");
        if (assistantSerialized.FindProperty("_audioSource").objectReferenceValue == null)
            Errors.Add("AssistantController: не назначен AudioSource");
        if (assistantSerialized.FindProperty("_animator").objectReferenceValue == null)
            Errors.Add("AssistantController: не назначен Animator робота для реакций");
    }

    private static void ValidateAudioAndAssistant(GameObject[] roots)
    {
        var assistant = FindOne<AssistantController>(roots, "AssistantController");
        if (assistant != null)
        {
            var animator = assistant.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Errors.Add("Assistant: нет модели робота с Animator");
            }
            else
            {
                var controller = animator.runtimeAnimatorController as AnimatorController;
                if (controller == null)
                {
                    Errors.Add("Assistant: у Animator не назначен контроллер анимации AC_AssistantRobot");
                }
                else
                {
                    var clips = controller.animationClips.Where(c => c != null).ToArray();
                    var idleClip = clips.FirstOrDefault(c => c.name == AssistantAssets.IdleClipName)
                                   ?? controller.layers.FirstOrDefault()?.stateMachine?.defaultState?.motion as AnimationClip;
                    if (idleClip == null)
                    {
                        Errors.Add("Assistant: контроллер анимации без клипа idle");
                    }
                    else
                    {
                        if (!AnimationUtility.GetAnimationClipSettings(idleClip).loopTime)
                            Errors.Add("Assistant: анимация idle не зациклена (loopTime = false)");
                        var defaultState = controller.layers.FirstOrDefault()?.stateMachine?.defaultState;
                        if (defaultState == null || defaultState.motion != idleClip)
                            Errors.Add("Assistant: состояние Idle не является состоянием по умолчанию");
                    }

                    // Реакции из NeuroBots_1: клип и триггер должны присутствовать для каждой роли.
                    foreach (var spec in AssistantAssets.ReactionStates)
                    {
                        string clipName = Path.GetFileNameWithoutExtension(spec.clipFile);
                        if (!clips.Any(c => c.name == clipName))
                            Errors.Add($"Assistant: в контроллере нет клипа реакции '{clipName}'");
                        if (!controller.parameters.Any(p => p.name == spec.trigger))
                            Errors.Add($"Assistant: в контроллере нет триггера '{spec.trigger}'");
                    }
                    if (clips.Length < 1 + AssistantAssets.ReactionStates.Length)
                        Errors.Add($"Assistant: в контроллере {clips.Length} клипов, ожидалось не меньше {1 + AssistantAssets.ReactionStates.Length}");
                }

                var renderers = animator.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    Errors.Add("Assistant: модель робота без Renderer");

                var bodyRenderers = renderers.Where(r => r.name != AssistantAssets.ScreenRendererName).ToArray();
                if (bodyRenderers.Length == 0)
                    Errors.Add("Assistant: у модели робота нет рендереров тела");
                foreach (var renderer in bodyRenderers)
                {
                    if (renderer.sharedMaterial == null)
                    {
                        Errors.Add($"Assistant/{renderer.name}: не назначен материал тела");
                        continue;
                    }
                    if (renderer.sharedMaterial.name != "M_AssistantRobot")
                        Errors.Add($"Assistant/{renderer.name}: материал '{renderer.sharedMaterial.name}', ожидался M_AssistantRobot");
                }

                var bodyMaterial = bodyRenderers.Select(r => r.sharedMaterial).FirstOrDefault(m => m != null);
                if (bodyMaterial == null)
                {
                    Errors.Add("Assistant: у модели робота не назначен материал тела");
                }
                else
                {
                    if (!bodyMaterial.HasProperty("_BaseMap") || bodyMaterial.GetTexture("_BaseMap") == null)
                        Errors.Add("Assistant: у материала робота не назначена основная текстура");
                    if (!bodyMaterial.HasProperty("_BumpMap") || bodyMaterial.GetTexture("_BumpMap") == null)
                        Errors.Add("Assistant: у материала робота не назначена карта нормалей");
                    if (!bodyMaterial.HasProperty("_EmissionMap") || bodyMaterial.GetTexture("_EmissionMap") == null)
                        Errors.Add("Assistant: у материала робота не назначена карта свечения");
                    if (bodyMaterial.HasProperty("_BaseColor"))
                    {
                        var tint = bodyMaterial.GetColor("_BaseColor");
                        if (tint.b <= tint.r + 0.1f || tint.b <= tint.g)
                            Errors.Add($"Assistant: цвет робота не синий (BaseColor {tint})");
                    }
                }

                // Экран лица из NeuroBots_1: отдельный рендерер Monitor_low с шейдером эмоций.
                var screenRenderer = renderers.FirstOrDefault(r => r.name == AssistantAssets.ScreenRendererName);
                if (screenRenderer == null)
                {
                    Errors.Add($"Assistant: не найден экран лица {AssistantAssets.ScreenRendererName}");
                }
                else
                {
                    var screenMaterial = screenRenderer.sharedMaterial;
                    if (screenMaterial == null || screenMaterial.shader == null ||
                        screenMaterial.shader.name != AssistantAssets.ScreenShaderName)
                        Errors.Add("Assistant: экран лица не использует шейдер Neuro/Animated Screen");
                    else if (screenMaterial.GetTexture("_BaseMap") == null ||
                             !screenMaterial.GetTexture("_BaseMap").name.Contains("ScreenEmotions"))
                        Errors.Add("Assistant: на экран лица не назначен атлас эмоций T_AssistantRobot_ScreenEmotions");
                }

                var screenEmotion = assistant.GetComponentInChildren<NeuroScreenEmotion>(true);
                if (screenEmotion == null)
                    Errors.Add("Assistant: нет компонента NeuroScreenEmotion (эмоции экрана)");
                else if (screenEmotion.ScreenRenderer == null)
                    Errors.Add("Assistant: NeuroScreenEmotion без рендерера экрана");
            }
        }

        var library = AssetDatabase.LoadAssetAtPath<LineLibrary>(
            BuilderPaths.Data + "/Lines/Lines_09.asset");
        if (library != null)
        {
            foreach (var line in library.All)
            {
                if (line == null) continue;
                if (line.audio == null)
                    Errors.Add($"Реплика '{line.id}': не назначена озвучка");
                else if (line.audio.length < 0.2f)
                    Errors.Add($"Реплика '{line.id}': слишком короткая озвучка ({line.audio.length:0.00} с)");
                else if (AssistantAssets.TryGetVoiceDuration(line.id, out float expectedLength) &&
                         Mathf.Abs(line.audio.length - expectedLength) > 0.02f)
                    Errors.Add($"Реплика '{line.id}': длительность озвучки {line.audio.length:0.00} с, " +
                               $"по границам VoiceSpecs ожидалось {expectedLength:0.00} с — клип не пересобран");
            }
        }

        var music = Object.FindObjectsByType<BackgroundMusic>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).FirstOrDefault();
        if (music == null)
        {
            Errors.Add("Нет объекта фоновой музыки BackgroundMusic");
            return;
        }

        var source = music.Source != null ? music.Source : music.GetComponent<AudioSource>();
        if (source == null || source.clip == null)
        {
            Errors.Add("Фоновая музыка: не назначен AudioClip");
        }
        else
        {
            if (!source.loop) Errors.Add("Фоновая музыка: не включено зацикливание");
            if (source.volume > 0.25f)
                Errors.Add($"Фоновая музыка: громкость {source.volume:0.00} больше 0,25");
        }

        var lowPass = music.GetComponent<AudioLowPassFilter>();
        if (lowPass == null)
            Errors.Add("Фоновая музыка: нет AudioLowPassFilter (приглушения)");
        else if (lowPass.cutoffFrequency > 1500f)
            Errors.Add($"Фоновая музыка: срез {lowPass.cutoffFrequency:0} Гц выше 1500 Гц");
    }

    private static void ValidateLogic()
    {
        var leverNear = LoadData<MechanismPart>("Parts", "Part_LeverNear");
        var leverFar = LoadData<MechanismPart>("Parts", "Part_LeverFar");
        var gearSmallBig = LoadData<MechanismPart>("Parts", "Part_GearSmallBig");
        var gearBigSmall = LoadData<MechanismPart>("Parts", "Part_GearBigSmall");
        var pulley = LoadData<MechanismPart>("Parts", "Part_Pulley2");
        var taskLever = LoadData<LiftTask>("Tasks", "Task_S02_Lever");
        var taskGears = LoadData<LiftTask>("Tasks", "Task_S03_Gears");
        var taskMain = LoadData<LiftTask>("Tasks", "Task_S05_Main");
        var taskTransfer = LoadData<LiftTask>("Tasks", "Task_S06_Transfer");
        if (leverNear == null || leverFar == null || gearSmallBig == null || gearBigSmall == null ||
            pulley == null || taskLever == null || taskGears == null || taskMain == null || taskTransfer == null)
            return;

        Expect("S02 · lever_near", MechanismModel.Evaluate(leverNear.effortMultiplier, taskLever).result, LiftResult.Ok);
        Expect("S02 · lever_far", MechanismModel.Evaluate(leverFar.effortMultiplier, taskLever).result, LiftResult.TooHeavy);
        Expect("S03 · gear_small_big", MechanismModel.Evaluate(gearSmallBig.effortMultiplier, taskGears).result, LiftResult.Ok);
        Expect("S03 · gear_big_small", MechanismModel.Evaluate(gearBigSmall.effortMultiplier, taskGears).result, LiftResult.TooFast);
        Expect("S03 · pulley_2", MechanismModel.Evaluate(pulley.effortMultiplier, taskGears).result, LiftResult.Ok);

        float twoParts = leverNear.effortMultiplier * pulley.effortMultiplier;
        Expect("S05 · две детали", MechanismModel.Evaluate(twoParts, taskMain).result, LiftResult.Ok);
        Expect("S05 · одна деталь", MechanismModel.Evaluate(leverNear.effortMultiplier, taskMain).result, LiftResult.TooHeavy);
        Expect("S05 · три детали", MechanismModel.Evaluate(twoParts * pulley.effortMultiplier, taskMain).result, LiftResult.TooFar);
        Expect("S06 · lever_far", MechanismModel.Evaluate(leverFar.effortMultiplier, taskTransfer).result, LiftResult.Ok);
        Expect("S06 · lever_near", MechanismModel.Evaluate(leverNear.effortMultiplier, taskTransfer).result, LiftResult.TooFar);

        CheckRules("Rules_S02");
        CheckRules("Rules_S03");
        CheckRules("Rules_Lift");
        CheckRules("Rules_S06");

        foreach (var prefab in new[] { "Screen_Question", "Screen_Journal", "Screen_Result", "Screen_Indicator" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BuilderPaths.UIPrefabs + "/" + prefab + ".prefab");
            if (asset == null) Errors.Add($"Нет префаба экрана '{prefab}'");
            else if (asset.GetComponent<Canvas>() == null) Errors.Add($"Префаб '{prefab}': нет Canvas в корне");
        }
    }

    private static void CheckRules(string fileName)
    {
        var table = LoadData<RuleTable>("Rules", fileName);
        if (table == null) return;
        foreach (var key in new[] { "ok", "too_heavy", "too_fast", "too_far" })
            if (!table.TryGet("lift", key, out _))
                Errors.Add($"{fileName}: нет правила '{key}'");
    }

    private static void Expect(string label, LiftResult actual, LiftResult expected)
    {
        if (actual != expected)
            Errors.Add($"{label}: ожидался {expected}, получен {actual}");
    }

    private static T LoadData<T>(string folder, string name) where T : Object
    {
        var path = $"{BuilderPaths.Data}/{folder}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Errors.Add($"Не найден ассет: {path}");
        return asset;
    }

    private static void ValidateUiPrefabs()
    {
        var screenBase = LoadPrefab("Screen_Base");
        if (screenBase != null)
        {
            if (screenBase.GetComponent<Canvas>() == null) Errors.Add("Screen_Base: нет Canvas");
            if (screenBase.GetComponent<CanvasGroup>() == null) Errors.Add("Screen_Base: нет CanvasGroup");
            if (screenBase.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
                Errors.Add("Screen_Base: нет TrackedDeviceGraphicRaycaster");
            else if (screenBase.GetComponent<TrackedDeviceGraphicRaycaster>().blockingMask.value != ~0)
                Errors.Add("Screen_Base: Blocking Mask не All");
            if (screenBase.GetComponent<UIScreen>() == null) Errors.Add("Screen_Base: нет UIScreen");
            var rect = screenBase.GetComponent<RectTransform>();
            if (rect != null && (rect.sizeDelta.x < 1000f || rect.sizeDelta.y < 600f))
                Errors.Add($"Screen_Base: размер {rect.sizeDelta}, ожидался 1000 × 600");
            CheckCanvasScale(screenBase, "Screen_Base");
        }

        var option = LoadPrefab("Button_Option");
        if (option != null)
        {
            var rect = option.GetComponent<RectTransform>();
            if (rect != null && rect.sizeDelta.y < 90f)
                Errors.Add($"Button_Option: высота {rect.sizeDelta.y} px меньше 90");
            if (option.GetComponent<Button>() == null) Errors.Add("Button_Option: нет Button");
            if (option.GetComponent<Image>() == null) Errors.Add("Button_Option: нет Image");
            if (option.GetComponentInChildren<TMP_Text>(true) == null) Errors.Add("Button_Option: нет TMP_Text");
            if (option.GetComponent<UIButtonRelay>() == null) Errors.Add("Button_Option: нет UIButtonRelay");
        }

        var panel = LoadPrefab("Panel_Value");
        if (panel != null)
        {
            if (panel.GetComponent<ValueDisplay>() == null) Errors.Add("Panel_Value: нет ValueDisplay");
            if (panel.GetComponentInChildren<TMP_Text>(true) == null) Errors.Add("Panel_Value: нет TMP_Text");
            if (panel.GetComponent<Image>() == null) Errors.Add("Panel_Value: нет Image");
        }

        var question = LoadPrefab("Screen_Question");
        if (question != null)
        {
            if (question.GetComponent<QuestionScreen>() == null) Errors.Add("Screen_Question: нет QuestionScreen");
            int buttons = question.GetComponentsInChildren<Button>(true).Length;
            if (buttons < 4) Errors.Add($"Screen_Question: кнопок {buttons}, ожидалось не меньше 4");
            ValidateScreenPrefab(question, "Screen_Question");
        }

        var journal = LoadPrefab("Screen_Journal");
        if (journal != null)
        {
            if (journal.GetComponent<JournalScreen>() == null)
                Errors.Add("Screen_Journal: нет JournalScreen");
            ValidateScreenPrefab(journal, "Screen_Journal");
            int rows = journal.GetComponentsInChildren<TMP_Text>(true).Count(t => t.name.StartsWith("Row"));
            if (rows < 6) Errors.Add($"Screen_Journal: строк {rows}, ожидалось не меньше 6");
        }

        var result = LoadPrefab("Screen_Result");
        if (result != null)
        {
            if (result.GetComponent<ResultScreen>() == null)
                Errors.Add("Screen_Result: нет ResultScreen");
            ValidateScreenPrefab(result, "Screen_Result");
        }

        var indicator = LoadPrefab("Screen_Indicator");
        if (indicator != null)
        {
            int panels = indicator.GetComponentsInChildren<ValueDisplay>(true).Length;
            if (panels < 3) Errors.Add($"Screen_Indicator: панелей значений {panels}, ожидалось 3");
        }
    }

    private static void ValidateScreenPrefab(GameObject prefab, string label)
    {
        CheckCanvasScale(prefab, label);

        foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font == null) Errors.Add($"{label}/{text.name}: не назначен TMP-шрифт");
            if (text.fontSize < 36f)
                Errors.Add($"{label}/{text.name}: шрифт {text.fontSize} px меньше 36");
            if (text.name == "Title" && text.fontSize < 48f)
                Errors.Add($"{label}/{text.name}: заголовок {text.fontSize} px меньше 48");
        }

        var raycaster = prefab.GetComponent<TrackedDeviceGraphicRaycaster>();
        if (raycaster != null && raycaster.blockingMask.value != ~0)
            Errors.Add($"{label}: Blocking Mask {raycaster.blockingMask.value}, ожидался All");

        foreach (var button in prefab.GetComponentsInChildren<Button>(true))
        {
            var rect = button.GetComponent<RectTransform>();
            if (rect != null && rect.rect.height < 90f)
                Errors.Add($"{label}/{button.name}: кнопка {rect.rect.height} px ниже 90");
            if (button.targetGraphic == null)
                Errors.Add($"{label}/{button.name}: не задан Target Graphic");
        }
    }

    private static void CheckCanvasScale(GameObject prefab, string label)
    {
        var rect = prefab.GetComponent<RectTransform>();
        if (rect == null)
        {
            Errors.Add($"{label}: нет RectTransform");
            return;
        }

        var scale = rect.localScale;
        if (Mathf.Abs(scale.x - 0.001f) > 0.0001f || Mathf.Abs(scale.y - 0.001f) > 0.0001f)
            Errors.Add($"{label}: масштаб {scale}, ожидался 0,001");
    }

    private static GameObject LoadPrefab(string name)
    {
        var path = BuilderPaths.UIPrefabs + "/" + name + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Errors.Add($"Не найден префаб: {path}");
        return prefab;
    }

    private static void ValidateUi(GameObject[] roots)
    {
        var eventSystems = roots.SelectMany(r => r.GetComponentsInChildren<EventSystem>(true)).ToArray();
        if (eventSystems.Length != 1)
            Errors.Add($"EventSystem: найдено {eventSystems.Length}, ожидался 1");
        else
        {
            var eventSystem = eventSystems[0].gameObject;
            if (eventSystem.GetComponent<XRUIInputModule>() == null)
                Errors.Add("EventSystem: нет XRUIInputModule");
            if (eventSystem.GetComponent<StandaloneInputModule>() != null)
                Errors.Add("EventSystem: лишний StandaloneInputModule");
        }

        var canvases = roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).ToArray();
        foreach (var canvas in canvases)
        {
            // Подписи полей-окантовок (подсказки мест установки и поля груза) намеренно
            // без рейкастеров, чтобы не перехватывать луч UI-взаимодействия.
            if (canvas.GetComponentInParent<PlacementField>(true) != null || canvas.name == "LoadFieldLabel")
                continue;
            if (canvas.renderMode != RenderMode.WorldSpace)
                Warnings.Add($"{canvas.name}: Render Mode не World Space");
            var raycaster = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (raycaster == null)
                Errors.Add($"{canvas.name}: нет TrackedDeviceGraphicRaycaster");
            else if (raycaster.blockingMask.value != ~0)
                Errors.Add($"{canvas.name}: Blocking Mask не All");
            if (canvas.GetComponent<GraphicRaycaster>() == null)
                Errors.Add($"{canvas.name}: нет GraphicRaycaster для мыши");
            if (canvas.worldCamera == null)
                Warnings.Add($"{canvas.name}: не задана Event Camera");
            var scale = canvas.transform.localScale;
            if (Mathf.Abs(scale.x - 0.001f) > 0.0001f)
                Errors.Add($"{canvas.name}: масштаб {scale}, ожидался 0,001");
        }

        var rays = roots.SelectMany(r => r.GetComponentsInChildren<XRRayInteractor>(true)).ToArray();
        if (rays.Length == 0) Errors.Add("Нет XRRayInteractor в сцене");
        foreach (var ray in rays)
            if (!ray.enableUIInteraction)
                Errors.Add($"{ray.name}: Enable UI Interaction выключен");
    }

    private static void ValidateScreens(GameObject[] roots, Transform[] all)
    {
        var question = FindOne<QuestionScreen>(roots, "QuestionScreen");
        var journal = FindOne<JournalScreen>(roots, "JournalScreen");
        var result = FindOne<ResultScreen>(roots, "ResultScreen");
        var runner = FindOne<QuestionRunner>(roots, "QuestionRunner");
        var presenter = FindOne<ScenarioPresenter>(roots, "ScenarioPresenter");
        var flow = FindOne<StageFlow>(roots, "StageFlow");
        if (question == null) Errors.Add("Нет QuestionScreen");
        if (journal == null) Errors.Add("Нет JournalScreen");
        if (result == null) Errors.Add("Нет ResultScreen");
        if (runner == null) Errors.Add("Нет QuestionRunner");
        if (presenter == null) Errors.Add("Нет ScenarioPresenter");
        if (flow == null) Errors.Add("Нет StageFlow");

        foreach (var text in roots.SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true)))
            if (text.font == null)
                Errors.Add($"{text.name}: не назначен TMP-шрифт");

        var screens = new Component[] { question, journal, result };
        foreach (var go in screens.Where(c => c != null).Select(c => c.gameObject))
        {
            var status = PrefabUtility.GetPrefabInstanceStatus(go);
            if (status != PrefabInstanceStatus.Connected)
                Errors.Add($"{go.name}: экран не является prefab instance ({status})");
            if (go.GetComponent<CanvasGroup>() == null)
                Errors.Add($"{go.name}: нет CanvasGroup");
        }

        foreach (var id in new[]
                 {
                     "screen_indicator", "screen_journal", "screen_scheme", "screen_question"
                 })
        {
            if (!all.Any(t => t.name == id)) Errors.Add($"Нет объекта экрана '{id}'");
        }

        if (runner != null)
        {
            var so = new SerializedObject(runner);
            if (so.FindProperty("_set").objectReferenceValue == null) Errors.Add("QuestionRunner: нет QuestionSet");
            if (so.FindProperty("_screen").objectReferenceValue == null) Errors.Add("QuestionRunner: нет QuestionScreen");
        }
    }

    private static void ValidateMechanics(GameObject[] roots, Transform[] all)
    {
        var lift = FindOne<LiftMechanic>(roots, "LiftMechanic");
        var journal = FindOne<JournalService>(roots, "JournalService");
        var stats = FindOne<AttemptStats>(roots, "AttemptStats");
        var outcomes = FindOne<OutcomePlayer>(roots, "OutcomePlayer");
        var move = FindOne<LoadMover>(roots, "LoadMover");
        if (lift == null) Errors.Add("Нет LiftMechanic");
        if (journal == null) Errors.Add("Нет JournalService");
        if (stats == null) Errors.Add("Нет AttemptStats");
        if (outcomes == null) Errors.Add("Нет OutcomePlayer");
        if (move == null) Errors.Add("Нет LoadMover");

        if (move != null)
        {
            var moveSo = new SerializedObject(move);
            Check(moveSo, "_load", "LoadMover");
            Check(moveSo, "_platformPoint", "LoadMover");
        }

        if (lift != null)
        {
            var so = new SerializedObject(lift);
            Check(so, "_rules", "LiftMechanic");
            Check(so, "_task", "LiftMechanic");
            Check(so, "_load", "LiftMechanic");
            Check(so, "_effortText", "LiftMechanic");
            Check(so, "_pathText", "LiftMechanic");
            Check(so, "_speedText", "LiftMechanic");
            var slots = so.FindProperty("_slots");
            if (slots == null || slots.arraySize != 3)
                Errors.Add("LiftMechanic: слотов не 3");
            var setups = so.FindProperty("_stageSetups");
            if (setups == null || setups.arraySize != 4)
                Errors.Add("LiftMechanic: настроек этапов не 4");
        }

        var partHolders = roots.SelectMany(r => r.GetComponentsInChildren<PartHolder>(true)).ToArray();
        if (partHolders.Length != 5) Errors.Add($"PartHolder: найдено {partHolders.Length}, ожидалось 5");
        foreach (var holder in partHolders)
            if (holder.Part == null) Errors.Add($"{holder.name}: не назначена MechanismPart");

        var sockets = roots.SelectMany(r => r.GetComponentsInChildren<FilteredSocket>(true)).ToArray();
        if (sockets.Length != 3) Errors.Add($"FilteredSocket: найдено {sockets.Length}, ожидалось 3");

        foreach (var id in new[] { "item_load", "item_lever_near", "item_lever_far", "item_gear_small_big",
                     "item_gear_big_small", "item_pulley_2" })
        {
            if (!all.Any(t => t.name == id)) Errors.Add($"Нет объекта '{id}'");
        }

        foreach (var name in new[] { "socket_slot_1", "socket_slot_2", "socket_slot_3", "btn_test" })
            if (!all.Any(t => t.name == name)) Errors.Add($"Нет объекта '{name}'");
    }

    private static void ValidateEnvironment(GameObject[] roots, Transform[] all)
    {
        var lighting = roots.FirstOrDefault(r => r.name == "LevelLighting");
        if (lighting == null)
            Errors.Add("Нет корневого объекта LevelLighting");
        else if (lighting.GetComponentsInChildren<Light>(true).Length < 4)
            Errors.Add("LevelLighting: ожидалось не меньше четырёх источников света");

        foreach (var light in all.Select(t => t.GetComponent<Light>()).Where(l => l != null))
        {
            if (lighting != null && light.transform.IsChildOf(lighting.transform)) continue;
            if (light.GetComponentInParent<EffectTarget>() != null) continue;
            Errors.Add($"Свет '{light.name}' находится вне LevelLighting");
        }

        int staticCount = 0;
        foreach (var t in all)
        {
            var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
            if (flags == 0) continue;
            staticCount++;
            if (t.GetComponentInParent<Rigidbody>() != null ||
                t.GetComponentInParent<XRBaseInteractable>() != null ||
                t.GetComponentInParent<XRBaseInteractor>() != null)
                Errors.Add($"Динамический объект '{t.name}' помечен Static");
        }

        if (staticCount < 20)
            Errors.Add($"Static-объектов: {staticCount}, ожидалось не меньше 20");

        var cameras = all.Select(t => t.GetComponent<Camera>()).Where(c => c != null).ToArray();
        if (cameras.Length != 1)
            Errors.Add($"Камер в сцене: {cameras.Length}, ожидалась одна (XR Origin)");
        else if (cameras[0].GetComponentInParent<XROrigin>() == null)
            Errors.Add($"Камера '{cameras[0].name}' не принадлежит XR Origin");
    }

    private static void ValidateGameModes(GameObject[] roots)
    {
        var manager = roots.SelectMany(r => r.GetComponentsInChildren<StageManager>(true)).FirstOrDefault();
        if (manager != null)
        {
            var so = new SerializedObject(manager);
            var autoStart = so.FindProperty("_autoStart");
            if (autoStart == null) Errors.Add("StageManager: нет поля _autoStart");
            else if (autoStart.boolValue)
                Errors.Add("StageManager: автозапуск должен быть выключен до выбора режима");
        }

        var mode = FindOne<GameModeController>(roots, "GameModeController");
        if (mode != null)
        {
            var so = new SerializedObject(mode);
            Check(so, "_stages", "GameModeController");
            Check(so, "_menuCanvas", "GameModeController");
            Check(so, "_simulator", "GameModeController");
            Check(so, "_desktopPlayer", "GameModeController");
            Check(so, "_desktopInteractor", "GameModeController");
            Check(so, "_uiInput", "GameModeController");
            Check(so, "_introVideo", "GameModeController");
            var xrObjects = so.FindProperty("_xrObjects");
            if (xrObjects == null || xrObjects.arraySize < 3)
                Errors.Add("GameModeController: не назначены XR-контроллеры и locomotion");

            // Сценарий должен запускаться только после ролика: GoTo(0) — внутри BeginScenario,
            // который передаётся колбэком в IntroVideoController.Play.
            var script = AssetDatabase.FindAssets("GameModeController t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MonoScript>)
                .FirstOrDefault(m => m != null && m.GetClass() == typeof(GameModeController));
            if (script == null)
            {
                Errors.Add("GameModeController: не найден исходный файл");
            }
            else
            {
                string source = File.ReadAllText(AssetDatabase.GetAssetPath(script));
                int play = source.IndexOf("_introVideo.Play(BeginScenario)", StringComparison.Ordinal);
                int goTo = source.IndexOf("_stages.GoTo(0)", StringComparison.Ordinal);
                if (play < 0)
                    Errors.Add("GameModeController: ролик не запускается перед стартом сценария");
                if (goTo >= 0 && goTo < play)
                    Errors.Add("GameModeController: сценарий запускается до показа ролика");
            }
        }

        var menu = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "Menu_Main");
        if (menu == null)
            Errors.Add("Нет стартового меню Menu_Main");
        else
        {
            var canvas = menu.GetComponent<Canvas>();
            if (canvas == null) Errors.Add("Menu_Main: нет Canvas");
            else
            {
                if (canvas.renderMode != RenderMode.WorldSpace)
                    Errors.Add("Menu_Main: Render Mode не World Space");
                if (Mathf.Abs(canvas.transform.localScale.x - 0.001f) > 0.0001f)
                    Errors.Add($"Menu_Main: масштаб {canvas.transform.localScale}, ожидался 0,001");
                if (canvas.GetComponent<GraphicRaycaster>() == null)
                    Errors.Add("Menu_Main: нет GraphicRaycaster");
            }

            int buttons = menu.GetComponentsInChildren<Button>(true).Length;
            if (buttons < 2) Errors.Add($"Menu_Main: кнопок {buttons}, ожидалось 2");
            foreach (var name in new[] { "Button_VR", "Button_Desktop" })
                if (menu.Find(name) == null) Errors.Add($"Menu_Main: нет кнопки {name}");
        }

        var desktopPlayer = FindOne<DesktopPlayerController>(roots, "DesktopPlayerController");
        FindOne<DesktopInteractor>(roots, "DesktopInteractor");
        if (desktopPlayer != null && desktopPlayer.GetComponent<CharacterController>() == null)
            Errors.Add("DesktopPlayerController: нет CharacterController на XR Origin");

        if (!roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Any(t => t.name == "XR Device Simulator"))
            Errors.Add("Нет XR Device Simulator");
    }

    private static void ValidateXr(GameObject[] roots)
    {
        foreach (var problem in XrProjectSetup.GetProblems())
            Errors.Add(problem);
        foreach (var problem in GraphicsProjectSetup.GetProblems())
            Errors.Add(problem);

        var mainCamera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(c => c != null && c.CompareTag("MainCamera"));
        if (mainCamera == null)
        {
            Errors.Add("Графика: нет камеры с тегом MainCamera");
        }
        else
        {
            var cameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null)
            {
                Errors.Add("Графика: у Main Camera нет UniversalAdditionalCameraData");
            }
            else
            {
                if (!cameraData.renderPostProcessing)
                    Errors.Add("Графика: у Main Camera выключена постобработка");
                if (cameraData.antialiasing != AntialiasingMode.SubpixelMorphologicalAntiAliasing)
                    Errors.Add($"Графика: у Main Camera сглаживание {cameraData.antialiasing}, ожидалось SMAA");
            }
        }

        var volumes = roots.SelectMany(r => r.GetComponentsInChildren<Volume>(true)).ToArray();
        if (!volumes.Any(v => v != null && v.isGlobal && v.sharedProfile != null &&
                             AssetDatabase.GetAssetPath(v.sharedProfile) == GraphicsProjectSetup.PostProfilePath))
            Errors.Add($"Графика: Global Volume не использует пост-профиль {GraphicsProjectSetup.PostProfilePath}");

        // D3D12 в редакторе/сборке под Windows давал падение «Device removed» при исчерпании
        // Non-Local memory в Play Mode; проект зафиксирован на Direct3D 11.
        var windowsTarget = BuildTarget.StandaloneWindows64;
        var graphicsApis = PlayerSettings.GetGraphicsAPIs(windowsTarget);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(windowsTarget) ||
            graphicsApis.Length != 1 ||
            graphicsApis[0] != UnityEngine.Rendering.GraphicsDeviceType.Direct3D11)
            Errors.Add("Графика Windows: должен быть явно задан только Direct3D 11 (без D3D12 — иначе Play Mode падает с D3D12 Device removed)");

        int itemsLayer = LayerMask.NameToLayer("Items");
        if (itemsLayer < 0)
        {
            Errors.Add("XR: в TagManager нет слоя Items");
            itemsLayer = 8;
        }

        int itemsBit = 1 << itemsLayer;
        int uiBit = 1 << 5;

        var nearFarInteractors = roots.SelectMany(r => r.GetComponentsInChildren<NearFarInteractor>(true)).ToArray();
        if (nearFarInteractors.Length < 2)
            Errors.Add($"XR: NearFarInteractor найдено {nearFarInteractors.Length}, ожидались левый и правый контроллеры");

        foreach (var interactor in nearFarInteractors)
        {
            if (!interactor.enableUIInteraction)
                Errors.Add($"XR/{interactor.name}: выключено Enable UI Interaction");
            if ((interactor.interactionLayers.value & 1) == 0)
                Errors.Add($"XR/{interactor.name}: Interaction Layers {interactor.interactionLayers.value} не включают слой Default");

            var casters = interactor.GetComponentsInChildren<CurveInteractionCaster>(true);
            if (casters.Length == 0)
                Errors.Add($"XR/{interactor.name}: нет CurveInteractionCaster");
            foreach (var caster in casters)
            {
                int mask = caster.raycastMask.value;
                if ((mask & itemsBit) == 0)
                    Errors.Add($"XR/{interactor.name}: маска лучей {mask} не включает слой Items ({itemsLayer}) — предметы не видны контроллеру");
                if ((mask & uiBit) == 0)
                    Errors.Add($"XR/{interactor.name}: маска лучей {mask} не включает слой UI (5) — кнопки не нажимаются лучом");
            }

            foreach (var nearCaster in interactor.GetComponentsInChildren<SphereInteractionCaster>(true))
            {
                int mask = nearCaster.physicsLayerMask.value;
                if ((mask & itemsBit) == 0)
                    Errors.Add($"XR/{interactor.name}: ближний захват (SphereInteractionCaster) с маской {mask} не видит слой Items ({itemsLayer})");
            }
        }

        foreach (var ray in roots.SelectMany(r => r.GetComponentsInChildren<XRRayInteractor>(true)))
        {
            if (!ray.enableUIInteraction)
                Errors.Add($"XR/{ray.name}: выключено Enable UI Interaction");
            int mask = ray.raycastMask.value;
            if ((mask & itemsBit) == 0)
                Errors.Add($"XR/{ray.name}: маска лучей {mask} не включает слой Items ({itemsLayer})");
        }

        var origin = roots.SelectMany(r => r.GetComponentsInChildren<XROrigin>(true)).FirstOrDefault();
        if (origin == null)
        {
            Errors.Add("XR: нет XR Origin");
        }
        else
        {
            var inputActions = origin.GetComponentInChildren<InputActionManager>(true);
            if (inputActions == null || inputActions.actionAssets == null ||
                !inputActions.actionAssets.Any(a => a != null))
                Errors.Add("XR Origin: нет InputActionManager с действиями ввода XRI");
        }

        var modeScript = AssetDatabase.FindAssets("GameModeController t:MonoScript")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<MonoScript>)
            .FirstOrDefault(m => m != null && m.GetClass() == typeof(GameModeController));
        if (modeScript != null)
        {
            string source = File.ReadAllText(AssetDatabase.GetAssetPath(modeScript));
            if (!source.Contains("ShouldUseSimulator") || !source.Contains("!XRSettings.isDeviceActive") ||
                !source.Contains("#if UNITY_EDITOR"))
                Errors.Add("GameModeController: XR Device Simulator должен включаться только в редакторе без активной гарнитуры");
        }
    }

    private static void ValidateInputBindings()
    {
        var asset = AssetDatabase.FindAssets("XRI Default Input Actions t:InputActionAsset")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<InputActionAsset>)
            .FirstOrDefault(a => a != null);
        if (asset == null)
        {
            Errors.Add("Не найден XRI Default Input Actions для проверки привязок");
            return;
        }

        foreach (var mapName in new[] { "XRI Left Interaction", "XRI Right Interaction" })
        {
            var map = asset.FindActionMap(mapName, false);
            if (map == null)
            {
                Errors.Add($"Input Actions: нет карты '{mapName}'");
                continue;
            }

            foreach (var actionName in new[] { "Select", "Select Value", "UI Press" })
            {
                var action = map.FindAction(actionName, false);
                if (action == null)
                {
                    Errors.Add($"Input Actions/{mapName}: нет действия '{actionName}'");
                    continue;
                }

                bool hasControllerTrigger = false;
                bool hasControllerGrip = false;
                var paths = new List<string>();
                foreach (var binding in action.bindings)
                {
                    string path = binding.path ?? string.Empty;
                    paths.Add(path);
                    if (!path.Contains("<XRController>")) continue;
                    if (path.Contains("Trigger")) hasControllerTrigger = true;
                    if (path.Contains("Grip")) hasControllerGrip = true;
                }

                string details = string.Join(" | ", paths);
                if (!hasControllerTrigger)
                    Errors.Add($"Input Actions/{mapName}/{actionName}: нет привязки к курку (Trigger) контроллера [{details}]");
                if (hasControllerGrip)
                    Errors.Add($"Input Actions/{mapName}/{actionName}: осталась привязка к Grip (G) — взаимодействия должны быть на курке [{details}]");
            }
        }
    }

    private static void ValidateGrabAndReturn()
    {
        foreach (var name in new[]
                 {
                     "SM_ItemLoad", "SM_ItemLeverNear", "SM_ItemLeverFar",
                     "SM_ItemGearSmallBig", "SM_ItemGearBigSmall", "SM_ItemPulley2"
                 })
        {
            string path = BuilderPaths.Prefabs + "/Interactables/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Errors.Add($"Нет префаба предмета: {path}");
                continue;
            }

            var home = prefab.GetComponent<ReturnToHome>();
            if (home == null)
            {
                Errors.Add($"{name}: нет ReturnToHome");
            }
            else
            {
                var so = new SerializedObject(home);
                var flag = so.FindProperty("_returnOnRelease");
                if (flag == null || !flag.boolValue)
                    Errors.Add($"{name}: ReturnToHome._returnOnRelease выключен — предмет останется висеть после отпускания");
                var seconds = so.FindProperty("_returnOnReleaseSeconds");
                if (seconds == null || seconds.floatValue <= 0.05f)
                    Errors.Add($"{name}: ReturnToHome._returnOnReleaseSeconds должен быть больше 0,05 с");
            }
        }

        var loadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.Prefabs + "/Interactables/SM_ItemLoad.prefab");
        if (loadPrefab == null) return;

        var clamp = loadPrefab.GetComponent<FieldClampGrabTransformer>();
        if (clamp == null)
        {
            Errors.Add("SM_ItemLoad: нет FieldClampGrabTransformer — груз можно вытащить из поля");
            return;
        }

        var clampSo = new SerializedObject(clamp);
        var half = clampSo.FindProperty("_fieldHalfExtents");
        if (half == null)
        {
            Errors.Add("FieldClampGrabTransformer: нет _fieldHalfExtents");
        }
        else
        {
            var h = half.vector3Value;
            if (h.x <= 0.01f || h.y <= 0.01f || h.z <= 0.01f)
                Errors.Add($"FieldClampGrabTransformer: поле груза пустое ({h})");
            else if (h.x > 0.6f || h.y > 0.6f || h.z > 0.6f)
                Errors.Add($"FieldClampGrabTransformer: поле груза слишком большое ({h})");
        }

        var grab = loadPrefab.GetComponent<XRGrabInteractable>();
        if (grab != null)
        {
            if (grab.addDefaultGrabTransformers)
                Errors.Add("SM_ItemLoad: addDefaultGrabTransformers должен быть выключен, иначе стандартный трансформер перезапишет ограничение поля");
            if (!grab.startingSingleGrabTransformers.Contains(clamp))
                Errors.Add("SM_ItemLoad: FieldClampGrabTransformer не зарегистрирован в startingSingleGrabTransformers");
        }
    }

    private static void ValidateControlsAndFields(GameObject[] roots)
    {
        ValidateInputBindings();
        ValidateGrabAndReturn();

        var sockets = roots.SelectMany(r => r.GetComponentsInChildren<FilteredSocket>(true)).ToArray();
        if (sockets.Length < 3)
            Errors.Add($"Гнёзда: найдено {sockets.Length}, ожидалось 3");

        int fields = 0;
        foreach (var socket in sockets)
        {
            var so = new SerializedObject(socket);
            var fieldProp = so.FindProperty("_placementField");
            var field = fieldProp != null ? fieldProp.objectReferenceValue as GameObject : null;
            if (field == null)
            {
                Errors.Add($"Гнездо {socket.name}: не назначено поле-окантовка (_placementField)");
                continue;
            }

            fields++;
            if (field.activeSelf)
                Errors.Add($"Гнездо {socket.name}: поле-окантовка должно быть скрыто до удержания Grip");
            if (field.GetComponent<PlacementField>() == null)
                Errors.Add($"Гнездо {socket.name}: на поле-окантовке нет PlacementField");
            if (field.GetComponentsInChildren<Renderer>(true).Length < 5)
                Errors.Add($"Гнездо {socket.name}: рамка поля-окантовки не собрана");
            if (field.GetComponentInChildren<TMP_Text>(true) == null)
                Errors.Add($"Гнездо {socket.name}: у поля-окантовки нет подписи");
            if (field.GetComponentInChildren<GraphicRaycaster>(true) != null)
                Errors.Add($"Гнездо {socket.name}: подпись поля-окантовки не должна перехватывать UI-луч (GraphicRaycaster)");
        }
        if (fields == 0) Errors.Add("Ни у одного гнезда нет поля-окантовки");

        var hint = roots.SelectMany(r => r.GetComponentsInChildren<PlacementFieldController>(true)).FirstOrDefault();
        if (hint == null)
        {
            Errors.Add("Нет PlacementFieldController (подсказка места установки по Grip)");
        }
        else
        {
            var so = new SerializedObject(hint);
            var socketsProp = so.FindProperty("_sockets");
            if (socketsProp == null || socketsProp.arraySize < 3)
                Errors.Add("PlacementFieldController: не назначены гнёзда");
            var camProp = so.FindProperty("_camera");
            if (camProp == null || camProp.objectReferenceValue == null)
                Errors.Add("PlacementFieldController: не назначена камера");
        }

        var loadField = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "LoadField");
        if (loadField == null)
            Errors.Add("Нет видимой разметки поля груза LoadField");
        else if (loadField.GetComponentInChildren<TMP_Text>(true) == null)
            Errors.Add("LoadField: нет подписи поля груза");
    }

    private static void ValidateIntroVideo(GameObject[] roots)
    {
        var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(AssistantAssets.VideoPath);
        if (clip == null)
        {
            Errors.Add($"Не найден обучающий ролик: {AssistantAssets.VideoPath}");
        }
        else
        {
            if (clip.width < 1280 || clip.height < 720)
                Errors.Add($"Обучающий ролик: разрешение {clip.width}×{clip.height}, ожидалось не меньше 1280×720");
            if (clip.length < 10f)
                Errors.Add($"Обучающий ролик: длительность {clip.length:0.0} с, ожидался полноценный ролик");
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BuilderPaths.UIPrefabs + "/Screen_Video.prefab");
        if (prefab == null)
        {
            Errors.Add("Нет префаба Screen_Video");
        }
        else
        {
            CheckCanvasScale(prefab, "Screen_Video");
            foreach (var required in new[]
                     {
                         typeof(Canvas), typeof(CanvasGroup), typeof(IntroVideoController), typeof(ScreenPlacer),
                         typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster)
                     })
                if (prefab.GetComponent(required) == null)
                    Errors.Add($"Screen_Video: нет компонента {required.Name}");

            var raycaster = prefab.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (raycaster != null && raycaster.blockingMask.value != ~0)
                Errors.Add("Screen_Video: Blocking Mask не All");

            var controller = prefab.GetComponent<IntroVideoController>();
            if (controller != null)
            {
                var controllerSo = new SerializedObject(controller);
                Check(controllerSo, "_videoPlayer", "IntroVideoController");
                Check(controllerSo, "_videoImage", "IntroVideoController");
                Check(controllerSo, "_skipButton", "IntroVideoController");
            }

            var player = prefab.GetComponent<VideoPlayer>();
            if (player == null)
            {
                Errors.Add("Screen_Video: нет VideoPlayer");
            }
            else
            {
                if (player.playOnAwake) Errors.Add("Screen_Video: playOnAwake должен быть выключен");
                if (player.source != VideoSource.VideoClip || player.clip == null)
                    Errors.Add("Screen_Video: не назначен VideoClip обучающего ролика");
                if (player.renderMode != VideoRenderMode.RenderTexture || player.targetTexture == null)
                    Errors.Add("Screen_Video: ролик не выводится в RenderTexture");
                else if (player.targetTexture.width != 1280 || player.targetTexture.height != 720)
                    Errors.Add($"Screen_Video: RenderTexture {player.targetTexture.width}×{player.targetTexture.height}, ожидалось 1280×720");
            }

            var raw = prefab.GetComponentInChildren<RawImage>(true);
            if (raw == null || raw.texture == null)
                Errors.Add("Screen_Video: RawImage без RenderTexture для показа ролика");

            var skip = prefab.transform.Find("ui_video_skip");
            if (skip == null)
            {
                Errors.Add("Screen_Video: нет кнопки ui_video_skip");
            }
            else
            {
                var button = skip.GetComponent<Button>();
                var rect = skip.GetComponent<RectTransform>();
                if (button == null) Errors.Add("Screen_Video/ui_video_skip: нет Button");
                else if (button.targetGraphic == null) Errors.Add("Screen_Video/ui_video_skip: не задан Target Graphic");
                if (rect != null && rect.rect.height < 90f)
                    Errors.Add($"Screen_Video/ui_video_skip: кнопка {rect.rect.height} px ниже 90");
            }

            foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font == null) Errors.Add($"Screen_Video/{text.name}: не назначен TMP-шрифт");
                if (text.name == "Title" && text.fontSize < 48f)
                    Errors.Add($"Screen_Video/{text.name}: заголовок {text.fontSize} px меньше 48");
            }
        }

        var intro = FindOne<IntroVideoController>(roots, "IntroVideoController");
        if (intro != null)
        {
            if (PrefabUtility.GetPrefabInstanceStatus(intro.gameObject) != PrefabInstanceStatus.Connected)
                Errors.Add("Screen_Video: экран не является prefab instance");
            if (intro.Player == null || intro.Player.clip == null)
                Errors.Add("Screen_Video: в сцене не назначен ролик");
            var group = intro.GetComponent<CanvasGroup>();
            if (group == null || !group.blocksRaycasts)
                Errors.Add("Screen_Video: CanvasGroup не пропускает клики по кнопке «Пропустить»");
        }

        var mode = FindOne<GameModeController>(roots, "GameModeController");
        if (mode != null)
        {
            var so = new SerializedObject(mode);
            var inline = so.FindProperty("_introVideo");
            if (inline != null && inline.objectReferenceValue == null)
                Errors.Add("GameModeController: не назначен IntroVideoController");
        }
    }

    private static void ValidateMotionAndCollisions(GameObject[] roots, Transform[] all)
    {
        int meshColliders = all.Count(t => t.GetComponent<MeshCollider>() != null);
        int colliders = all.Count(t => t.GetComponent<Collider>() != null);
        Debug.Log($"[Validate] Коллайдеров: {colliders}, MeshCollider: {meshColliders}");
        if (meshColliders < 200)
            Errors.Add($"MeshCollider в мастерской: {meshColliders}, ожидалось не меньше 200");

        var drawers = all.Where(t => t.GetComponent<SlidingDrawer>() != null).ToArray();
        if (drawers.Length != 3) Errors.Add($"SlidingDrawer: найдено {drawers.Length}, ожидалось 3");
        foreach (var drawer in drawers)
        {
            int meshes = drawer.GetComponentsInChildren<MeshFilter>(true).Length;
            if (meshes < 6) Errors.Add($"{drawer.name}: пустой ящик ({meshes} мешей)");
            if (drawer.GetComponentsInChildren<Collider>(true).Length == 0)
                Errors.Add($"{drawer.name}: нет коллайдеров");
        }

        int spinners = roots.SelectMany(r => r.GetComponentsInChildren<GearSpinner>(true)).Count();
        int mechanisms = roots.SelectMany(r => r.GetComponentsInChildren<MechanismAnimator>(true)).Count();
        if (spinners < 5) Errors.Add($"GearSpinner в сцене: {spinners}, ожидалось не меньше 5");
        if (mechanisms < 3) Errors.Add($"MechanismAnimator в сцене: {mechanisms}, ожидалось не меньше 3");

        foreach (var (prefabName, minSpinners) in new[]
                 {
                     ("SM_ItemGearSmallBig", 2),
                     ("SM_ItemGearBigSmall", 2),
                     ("SM_ItemPulley2", 1)
                 })
        {
            var path = BuilderPaths.Prefabs + "/Interactables/" + prefabName + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Errors.Add($"Нет префаба {prefabName}");
                continue;
            }
            if (prefab.GetComponentsInChildren<GearSpinner>(true).Length < minSpinners)
                Errors.Add($"{prefabName}: нет анимации вращения ({minSpinners} GearSpinner)");
            if (prefab.GetComponentInChildren<MechanismAnimator>(true) == null)
                Errors.Add($"{prefabName}: нет MechanismAnimator");
        }
    }

    private static void ValidateHighlights(GameObject[] roots)
    {
        var targets = roots.SelectMany(r => r.GetComponentsInChildren<HighlightTarget>(true)).ToArray();
        var ids = new HashSet<string>(targets.Where(t => !string.IsNullOrEmpty(t.Id)).Select(t => t.Id));
        Debug.Log($"[Validate] HighlightTarget ids: {string.Join(", ", ids.OrderBy(x => x))}");

        var stages = AssetDatabase.FindAssets("t:StageData", new[] { BuilderPaths.Data + "/Stages" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<StageData>)
            .Where(data => data != null);
        foreach (var stage in stages)
        {
            foreach (var id in stage.highlightIds)
                if (!ids.Contains(id))
                    Errors.Add($"{stage.stageId}: нет HighlightTarget с id '{id}'");
        }
    }

    private static void Check(SerializedObject so, string property, string owner)
    {
        var found = so.FindProperty(property);
        if (found == null) Errors.Add($"{owner}: нет поля {property}");
        else if (found.objectReferenceValue == null) Errors.Add($"{owner}: не назначено {property}");
    }

    private static string GetPath(Transform t)
    {
        var parts = new List<string>();
        while (t != null)
        {
            parts.Add(t.name);
            t = t.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static T FindOne<T>(GameObject[] roots, string label) where T : Component
    {
        var item = roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
        if (item == null) Errors.Add($"Не найден {label}");
        return item;
    }
}
