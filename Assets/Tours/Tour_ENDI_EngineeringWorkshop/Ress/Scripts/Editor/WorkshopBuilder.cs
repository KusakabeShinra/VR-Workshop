using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

public static class WorkshopBuilder
{
    private const string AssistantPrefabPath = "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/Prefabs/Assistant/Assistant.prefab";
    private const string XrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    private const string SimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.7.0/XR Device Simulator/XR Device Simulator.prefab";

    private static int _itemsLayer;
    private static Materials _materials;

    private sealed class Materials
    {
        public Material Floor;
        public Material Wall;
        public Material Wood;
        public Material Metal;
        public Material Dark;
        public Material Accent;
        public Material Danger;
        public Material Success;
        public Material Screen;
        public Material Button;
        public Material Highlight;
        public Material Slot1;
        public Material Slot2;
        public Material Slot3;
        public Material WoodTexture;
        public Material Crate;
        public Material Lever;
        public Material Gear;
        public Material Rope;
        public Material Ceiling;
        public Material AssistantRobot;
        public Material AssistantRobotScreen;
        public Material PlacementField;
        public Material LoadField;
    }

    private static readonly Vector3 LoadFieldOffset = new(0f, 0.10f, 0f);
    private static readonly Vector3 LoadFieldHalfExtents = new(0.12f, 0.12f, 0.12f);

    private sealed class ScreenRefs
    {
        public QuestionScreen Question;
        public JournalScreen Journal;
        public ResultScreen Result;
        public IntroVideoController Video;
        public TMP_Text Effort;
        public TMP_Text Path;
        public TMP_Text Speed;
        public ValueDisplay EffortState;
        public ValueDisplay PathState;
        public ValueDisplay SpeedState;
        public TMP_Text StageLabel;
    }

    [MenuItem("Tools/VR Workshop/Build All")]
    public static void BuildAll()
    {
        try
        {
            BuilderPaths.EnsureAllFolders();
            BuilderPaths.EnsureFonts();
            GraphicsProjectSetup.Apply();
            AssistantAssets.PrepareAll();
            ProjectDataBuilder.Build();
            XrProjectSetup.Apply();

            _itemsLayer = EnsureLayer("Items");
            _materials = CreateMaterials();

            GameObject assistantPrefab = BuildAssistantPrefab();
            Dictionary<string, GameObject> partPrefabs = BuildPartPrefabs();
            GameObject loadPrefab = BuildLoadPrefab();

            BuildScenes(assistantPrefab, partPrefabs, loadPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WorkshopBuilder] Проект собран: префабы, данные и сцены.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static int EnsureLayer(string layerName)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("[WorkshopBuilder] Не удалось открыть TagManager.asset");
            return 0;
        }

        var tagManager = new SerializedObject(assets[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var layer = layers.GetArrayElementAtIndex(i);
            if (layer.stringValue == layerName) return i;
        }

        for (int i = 8; i < layers.arraySize; i++)
        {
            var layer = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(layer.stringValue)) continue;
            layer.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return i;
        }

        Debug.LogError($"[WorkshopBuilder] Нет свободного слоя для '{layerName}'");
        return 0;
    }

    private static Materials CreateMaterials()
    {
        var materials = new Materials
        {
            Wood = BuilderPaths.GetOrCreateMaterial("M_Wood", new Color(0.48f, 0.30f, 0.15f), 0f, 0.3f),
            Metal = BuilderPaths.GetOrCreateMaterial("M_Metal", new Color(0.56f, 0.59f, 0.62f), 0.8f, 0.55f),
            Dark = BuilderPaths.GetOrCreateMaterial("M_Dark", new Color(0.07f, 0.08f, 0.09f), 0.2f, 0.3f),
            Accent = BuilderPaths.GetOrCreateMaterial("M_Accent", new Color(0.95f, 0.48f, 0.08f), 0.2f, 0.4f,
                new Color(0.9f, 0.35f, 0.03f)),
            Danger = BuilderPaths.GetOrCreateMaterial("M_Danger", new Color(0.8f, 0.12f, 0.10f), 0.1f, 0.35f,
                new Color(0.8f, 0.05f, 0.03f)),
            Success = BuilderPaths.GetOrCreateMaterial("M_Success", new Color(0.10f, 0.65f, 0.28f), 0.1f, 0.35f,
                new Color(0.05f, 0.8f, 0.25f)),
            Screen = BuilderPaths.GetOrCreateMaterial("M_Screen", new Color(0.015f, 0.035f, 0.055f), 0.2f, 0.4f,
                new Color(0.01f, 0.08f, 0.12f)),
            Button = BuilderPaths.GetOrCreateMaterial("M_Button", new Color(0.9f, 0.28f, 0.08f), 0.1f, 0.4f,
                new Color(0.7f, 0.12f, 0.02f)),
            Highlight = BuilderPaths.GetOrCreateMaterial("M_Highlight", new Color(0.1f, 0.75f, 1f), 0.1f, 0.5f,
                new Color(0.15f, 1.2f, 1.8f)),
            Slot1 = BuilderPaths.GetOrCreateMaterial("M_Slot1", new Color(0.85f, 0.42f, 0.08f), 0.3f, 0.4f,
                new Color(0.8f, 0.3f, 0.02f)),
            Slot2 = BuilderPaths.GetOrCreateMaterial("M_Slot2", new Color(0.10f, 0.55f, 0.75f), 0.3f, 0.4f,
                new Color(0.03f, 0.5f, 0.8f)),
            Slot3 = BuilderPaths.GetOrCreateMaterial("M_Slot3", new Color(0.20f, 0.65f, 0.30f), 0.3f, 0.4f,
                new Color(0.05f, 0.65f, 0.25f)),
            WoodTexture = BuilderPaths.GetOrCreateTexturedMaterial("M_Wood_Textured",
                BuilderPaths.ImportedWorkshop + "/Workshop/textures/TexturesCom_WoodFine0012_seamless_S.jpg",
                Color.white, 0f, 0.3f, 2f),
            Crate = BuilderPaths.GetOrCreateTexturedMaterial("M_Crate",
                BuilderPaths.ImportedWorkshop + "/WoodBox/texures/Material.001_baseColor.jpeg",
                new Color(0.55f, 0.38f, 0.24f), 0.05f, 0.35f, 1f,
                BuilderPaths.ImportedWorkshop + "/WoodBox/texures/Material.001_normal.png"),
            Lever = BuilderPaths.GetOrCreateTexturedMaterial("M_Lever",
                BuilderPaths.ImportedWorkshop + "/Lever/aiStandardSurface1_baseColor.png",
                Color.white, 0.25f, 0.4f, 1f,
                BuilderPaths.ImportedWorkshop + "/Lever/aiStandardSurface1_normal.png"),
            Gear = BuilderPaths.GetOrCreateTexturedMaterial("M_Gear",
                BuilderPaths.ImportedWorkshop + "/Workshop/textures/MetalBar_1001_BaseColor.png",
                new Color(0.62f, 0.65f, 0.7f), 0.7f, 0.55f, 1f,
                BuilderPaths.ImportedWorkshop + "/Workshop/textures/MetalBar_1001_Normal.png"),
            Rope = BuilderPaths.GetOrCreateTexturedMaterial("M_Rope",
                BuilderPaths.ImportedWorkshop + "/Workshop/Rope/Rope_Rope_2_BaseColor.png",
                Color.white, 0f, 0.2f, 3f,
                BuilderPaths.ImportedWorkshop + "/Workshop/Rope/Rope_Rope_2_Normal.png"),
            Ceiling = BuilderPaths.GetOrCreateTexturedMaterial("M_Ceiling",
                BuilderPaths.ImportedWorkshop + "/Workshop/textures/BigWoodPanel_1001_BaseColor.png",
                new Color(0.35f, 0.31f, 0.27f), 0f, 0.12f, 6f,
                BuilderPaths.ImportedWorkshop + "/Workshop/textures/BigWoodPanel_1001_Normal.png"),
            AssistantRobot = BuilderPaths.GetOrCreateTexturedMaterial("M_AssistantRobot",
                AssistantAssets.BaseColorPath, Color.white, 1f, 1f),
            AssistantRobotScreen = GetOrCreateAssistantScreenMaterial(),
            PlacementField = BuilderPaths.GetOrCreateMaterial("M_PlacementField",
                new Color(0.10f, 0.85f, 0.45f), 0.1f, 0.45f, new Color(0.15f, 1.3f, 0.55f)),
            LoadField = BuilderPaths.GetOrCreateMaterial("M_LoadField",
                new Color(0.95f, 0.68f, 0.10f), 0.1f, 0.4f, new Color(1.2f, 0.65f, 0.05f))
        };
        ConfigureAssistantRobotMaterial(materials.AssistantRobot);
        return materials;
    }

    private static Material GetOrCreateAssistantScreenMaterial()
    {
        var shader = Shader.Find(AssistantAssets.ScreenShaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
        var material = AssetDatabase.LoadAssetAtPath<Material>(AssistantAssets.ScreenMaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_AssistantRobot_Screen" };
            AssetDatabase.CreateAsset(material, AssistantAssets.ScreenMaterialPath);
        }
        else if (shader != null && material.shader != shader)
        {
            material.shader = shader;
        }

        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AssistantAssets.ScreenEmotionPath);
        if (atlas != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", atlas);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", atlas);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_ScreenState")) material.SetVector("_ScreenState", new Vector4(1f, 1f, 0f, 0f));

        // Нейтральное лицо (ячейка 0 атласа 4×4) — значение по умолчанию до срабатывания
        // NeuroScreenEmotion; совпадает с расчётом AtlasTransform.
        float scope = 0.25f * 0.99f / AssistantAssets.ScreenUVSpan;
        var center = AssistantAssets.ScreenUVCenter;
        var scale = new Vector2(scope, scope);
        var offset = new Vector2(0.5f * 0.25f - center.x * scope, 3.5f * 0.25f - center.y * scope);
        foreach (var property in new[] { "_BaseMap", "_MainTex" })
        {
            if (!material.HasProperty(property)) continue;
            material.SetTextureScale(property, scale);
            material.SetTextureOffset(property, offset);
        }
        if (material.HasProperty("_EyeLayout"))
        {
            var layout = new Vector4(0.3710f, 0.94f, 0.5016f, 0f);
            material.SetVector("_EyeLayout", layout);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ConfigureAssistantRobotMaterial(Material material)
    {
        if (material == null) return;
        var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(AssistantAssets.BaseColorPath);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(AssistantAssets.NormalPath);
        var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(AssistantAssets.EmissionPath);
        var metallicSmoothness = AssetDatabase.LoadAssetAtPath<Texture2D>(AssistantAssets.MetallicSmoothnessPath);

        // Синий оттенок поверх голубой текстуры стиля Aqua Laboratory из NeuroBots_1.
        var blueTint = new Color(0.55f, 0.72f, 1f, 1f);
        if (material.HasProperty("_BaseMap") && baseColor != null) material.SetTexture("_BaseMap", baseColor);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", blueTint);
        if (material.HasProperty("_Color")) material.SetColor("_Color", blueTint);

        if (material.HasProperty("_BumpMap") && normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
        }

        if (material.HasProperty("_MetallicGlossMap") && metallicSmoothness != null)
        {
            material.SetTexture("_MetallicGlossMap", metallicSmoothness);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_GlossMapScale", 1f);
            material.SetFloat("_WorkflowMode", 1f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (material.HasProperty("_EmissionMap") && emission != null)
        {
            material.SetTexture("_EmissionMap", emission);
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", new Color(0.22f, 0.5f, 1f, 1f));
            material.EnableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(material);
    }

    private static GameObject BuildAssistantPrefab()
    {
        var root = new GameObject("Assistant");
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;
        audio.spatialBlend = 0.35f;
        audio.volume = 1f;
        audio.dopplerLevel = 0f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = 2f;
        audio.maxDistance = 20f;

        float subtitleHeight = 2.2f;
        Animator animator = null;
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AssistantAssets.ModelPath);
        if (modelAsset != null)
        {
            var model = Object.Instantiate(modelAsset, root.transform);
            model.name = "SM_AssistantRobot";
            model.transform.localPosition = Vector3.zero;
            // Модель Neuro_Guide из NeuroBots_1 уже смотрит вперёд: экран (Monitor_low) и кнопка
            // смещены вдоль локальной +Z, поэтому поворот не требуется.
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            RemoveImportedLightsAndCameras(model);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);

            var bounds = GetImportedBounds(model);
            float scale = AssistantAssets.RobotHeight / Mathf.Max(0.01f, bounds.size.y);
            model.transform.localScale = Vector3.one * scale;

            bounds = GetImportedBounds(model);
            model.transform.localPosition += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            // Дорожки клипов Anim_*_1 начинаются с пути Rig_Neuro/... от корня FBX,
            // поэтому Animator должен стоять на корне модели (над Rig_Neuro).
            animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(AssistantAssets.ModelPath)
                .OfType<Avatar>().FirstOrDefault();
            if (avatar != null) animator.avatar = avatar;
            animator.runtimeAnimatorController = AssistantAssets.EnsureAssistantController();
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Телу робота — синий стиль Aqua Laboratory, экрану лица — атлас эмоций 4×4.
            Renderer screenRenderer = null;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name == AssistantAssets.ScreenRendererName ||
                    renderer.name.StartsWith("Monitor", StringComparison.OrdinalIgnoreCase))
                {
                    screenRenderer = renderer;
                    if (_materials.AssistantRobotScreen != null)
                        renderer.sharedMaterial = _materials.AssistantRobotScreen;
                    continue;
                }

                int count = Mathf.Max(1, renderer.sharedMaterials.Length);
                var materials = new Material[count];
                for (int i = 0; i < count; i++) materials[i] = _materials.AssistantRobot;
                renderer.sharedMaterials = materials;
            }

            if (screenRenderer == null)
            {
                Debug.LogError($"[WorkshopBuilder] У модели робота не найден экран {AssistantAssets.ScreenRendererName}");
            }
            else
            {
                // Эмоции экрана переключаются NeuroAnimationEmotion на состояниях Animator:
                // Neutral в idle, Happy/Yes на успех, Angry/No на ошибку, Thinking/Curious и т.д.
                var screen = model.AddComponent<NeuroScreenEmotion>();
                screen.Configure(screenRenderer, AssistantAssets.ScreenUVCenter, AssistantAssets.ScreenUVSpan);
                screen.SetEmotionImmediate(NeuroScreenEmotion.Emotion.Neutral);
            }

            subtitleHeight = AssistantAssets.RobotHeight + 0.25f;
        }
        else
        {
            Debug.LogError($"[WorkshopBuilder] Не найдена модель робота: {AssistantAssets.ModelPath}");
        }

        var canvas = BuilderPaths.CreateCanvas("Canvas_Subtitles", root.transform, new Vector2(2400f, 420f), 0.001f);
        canvas.transform.localPosition = new Vector3(0f, subtitleHeight, 0f);
        canvas.gameObject.AddComponent<Billboard>();

        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(2400f, 420f), Vector2.zero,
            new Color(0.02f, 0.04f, 0.07f, 0.88f));
        var subtitle = BuilderPaths.CreateText(canvas.transform, "Subtitle", "Помощник готов к работе.",
            Vector2.zero, new Vector2(2240f, 360f), 52f, new Color(0.92f, 0.96f, 1f),
            TextAlignmentOptions.Left);

        var controller = root.AddComponent<AssistantController>();
        controller.Configure(ProjectDataBuilder.LineLibrary, subtitle, audio, animator);

        return BuilderPaths.CreatePrefab(root, AssistantPrefabPath);
    }

    private static Dictionary<string, GameObject> BuildPartPrefabs()
    {
        var parts = new Dictionary<string, GameObject>();
        parts["item_lever_near"] = BuildLeverPrefab(ProjectDataBuilder.LeverNear, "item_lever_near", -0.18f);
        parts["item_lever_far"] = BuildLeverPrefab(ProjectDataBuilder.LeverFar, "item_lever_far", 0.18f);
        parts["item_gear_small_big"] = BuildGearPrefab(ProjectDataBuilder.GearSmallBig, "item_gear_small_big", true);
        parts["item_gear_big_small"] = BuildGearPrefab(ProjectDataBuilder.GearBigSmall, "item_gear_big_small", false);
        parts["item_pulley_2"] = BuildPulleyPrefab(ProjectDataBuilder.Pulley2, "item_pulley_2");
        return parts;
    }

    private static string PartPrefabName(string itemId) => itemId switch
    {
        "item_lever_near" => "SM_ItemLeverNear",
        "item_lever_far" => "SM_ItemLeverFar",
        "item_gear_small_big" => "SM_ItemGearSmallBig",
        "item_gear_big_small" => "SM_ItemGearBigSmall",
        "item_pulley_2" => "SM_ItemPulley2",
        "item_load" => "SM_ItemLoad",
        _ => "SM_" + itemId
    };

    private static GameObject BuildLeverPrefab(MechanismPart part, string itemId, float pivotX)
    {
        var root = CreatePartRoot(part, itemId, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.5f, 0.32f));
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);

        BuilderPaths.Cube("Beam", visual.transform, new Vector3(0f, 0.18f, 0f), new Vector3(1.3f, 0.09f, 0.16f),
            _materials.Metal);
        BuilderPaths.Cylinder("Grip", visual.transform, new Vector3(0.52f, 0.18f, 0f),
            new Vector3(0.1f, 0.3f, 0.1f), _materials.Danger, Quaternion.Euler(0f, 0f, 90f));
        BuilderPaths.Cube("Fulcrum", visual.transform, new Vector3(pivotX, -0.08f, 0f),
            new Vector3(0.16f, 0.42f, 0.24f), _materials.Dark);
        BuilderPaths.Cube("Counterweight", visual.transform, new Vector3(-0.5f, 0.02f, 0f),
            new Vector3(0.22f, 0.2f, 0.22f), _materials.Crate);
        BuilderPaths.Cylinder("PivotPin", visual.transform, new Vector3(pivotX, 0.16f, 0f),
            new Vector3(0.06f, 0.2f, 0.06f), _materials.Dark, Quaternion.Euler(0f, 0f, 90f));

        var leverAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.ImportedWorkshop + "/Lever/lever.fbx");
        if (leverAsset != null)
        {
            var mechanism = InstantiateImported(leverAsset, visual.transform, "LeverMechanism", 0.9f);
            ApplyMaterial(mechanism, _materials.Lever);
            CenterImported(mechanism, new Vector3(pivotX, 0.16f, 0.3f));
        }

        return BuilderPaths.CreatePrefab(root, BuilderPaths.Prefabs + "/Interactables/" + PartPrefabName(itemId) + ".prefab");
    }

    private static GameObject BuildGearPrefab(MechanismPart part, string itemId, bool smallDriver)
    {
        var root = CreatePartRoot(part, itemId, Vector3.zero, new Vector3(0.9f, 0.62f, 0.3f));
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * 0.75f;

        float driverRadius = smallDriver ? 0.25f : 0.38f;
        float drivenRadius = smallDriver ? 0.38f : 0.25f;
        var driver = BuildGear(visual.transform, "Driver", new Vector3(-0.22f, 0f, 0f), driverRadius,
            _materials.Gear, 1f, drivenRadius / driverRadius);
        var driven = BuildGear(visual.transform, "Driven", new Vector3(0.22f, 0f, 0f), drivenRadius,
            _materials.Gear, -1f, driverRadius / drivenRadius);

        var animator = visual.AddComponent<MechanismAnimator>();
        animator.Configure(new[] { driver, driven });

        BuilderPaths.Cylinder("AxleA", visual.transform, new Vector3(-0.22f, 0f, 0f), new Vector3(0.06f, 0.22f, 0.06f),
            _materials.Gear, Quaternion.Euler(90f, 0f, 0f));
        BuilderPaths.Cylinder("AxleB", visual.transform, new Vector3(0.22f, 0f, 0f), new Vector3(0.06f, 0.22f, 0.06f),
            _materials.Gear, Quaternion.Euler(90f, 0f, 0f));

        return BuilderPaths.CreatePrefab(root, BuilderPaths.Prefabs + "/Interactables/" + PartPrefabName(itemId) + ".prefab");
    }

    private static GearSpinner BuildGear(Transform parent, string name, Vector3 center, float radius,
        Material material, float direction, float speedScale)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        group.transform.localPosition = center;

        BuilderPaths.Cylinder(name + "_Disc", group.transform, Vector3.zero,
            new Vector3(radius * 2f, 0.14f, radius * 2f), material, Quaternion.Euler(90f, 0f, 0f));
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI * 2f / 10f;
            var position = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            BuilderPaths.Cube(name + "_Tooth" + i, group.transform, position,
                new Vector3(0.08f, 0.08f, 0.17f), material,
                Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
        }

        var spinner = group.AddComponent<GearSpinner>();
        spinner.Configure(Vector3.forward, direction, 0f, speedScale);
        return spinner;
    }

    private static GameObject BuildPulleyPrefab(MechanismPart part, string itemId)
    {
        var root = CreatePartRoot(part, itemId, new Vector3(0f, 0.02f, 0f), new Vector3(0.62f, 1.1f, 0.3f));
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);

        var wheel = new GameObject("WheelSpin");
        wheel.transform.SetParent(visual.transform, false);
        wheel.transform.localPosition = new Vector3(0f, 0.18f, 0f);

        BuilderPaths.Cylinder("Wheel", wheel.transform, Vector3.zero, new Vector3(0.26f, 0.16f, 0.26f),
            _materials.Metal, Quaternion.Euler(90f, 0f, 0f));
        BuilderPaths.Cylinder("WheelAxle", wheel.transform, Vector3.zero, new Vector3(0.06f, 0.24f, 0.06f),
            _materials.Metal, Quaternion.Euler(90f, 0f, 0f));

        var spinner = wheel.AddComponent<GearSpinner>();
        spinner.Configure(Vector3.forward, 1f, 0f, 1f);
        var animator = visual.AddComponent<MechanismAnimator>();
        animator.Configure(new[] { spinner });

        BuilderPaths.Cube("Bracket", visual.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.12f, 0.55f, 0.18f),
            _materials.Metal);
        BuilderPaths.Cube("TopBar", visual.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.55f, 0.08f, 0.18f),
            _materials.Metal);
        BuilderPaths.Cylinder("RopeL", visual.transform, new Vector3(-0.19f, -0.1f, 0f), new Vector3(0.025f, 0.35f, 0.025f),
            _materials.Rope);
        BuilderPaths.Cylinder("RopeR", visual.transform, new Vector3(0.19f, -0.1f, 0f), new Vector3(0.025f, 0.35f, 0.025f),
            _materials.Rope);
        BuilderPaths.Cube("Hook", visual.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.18f, 0.08f, 0.08f),
            _materials.Dark);

        return BuilderPaths.CreatePrefab(root, BuilderPaths.Prefabs + "/Interactables/" + PartPrefabName(itemId) + ".prefab");
    }

    private static GameObject CreatePartRoot(MechanismPart part, string itemId, Vector3 colliderCenter, Vector3 colliderSize)
    {
        var root = new GameObject(itemId);
        root.layer = _itemsLayer;

        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var collider = root.AddComponent<BoxCollider>();
        collider.center = colliderCenter;
        collider.size = colliderSize;

        var grab = root.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.throwOnDetach = false;
        grab.forceGravityOnDetach = false;

        var relay = root.AddComponent<InteractionRelay>();
        relay.Configure(itemId);

        var holder = root.AddComponent<PartHolder>();
        holder.Configure(part);

        root.AddComponent<ReturnToHome>();

        var highlight = root.AddComponent<HighlightTarget>();
        highlight.Configure("hl_" + itemId, _materials.Highlight);

        return root;
    }

    private static GameObject BuildLoadPrefab()
    {
        var root = new GameObject("item_load");
        root.layer = _itemsLayer;

        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var collider = root.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.9f, 0.9f, 0.9f);

        var grab = root.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.throwOnDetach = false;
        grab.forceGravityOnDetach = false;

        // Груз нельзя вытащить из его поля: цель захвата обрезается FieldClampGrabTransformer,
        // а после отпускания ReturnToHome плавно возвращает груз на место.
        grab.addDefaultGrabTransformers = false;
        var fieldClamp = root.AddComponent<FieldClampGrabTransformer>();
        fieldClamp.Configure(LoadFieldOffset, LoadFieldHalfExtents);
        grab.startingSingleGrabTransformers.Add(fieldClamp);

        var relay = root.AddComponent<InteractionRelay>();
        relay.Configure("item_load");

        root.AddComponent<ReturnToHome>();

        var highlight = root.AddComponent<HighlightTarget>();
        highlight.Configure("hl_item_load", _materials.Highlight);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        var crateAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.ImportedWorkshop + "/WoodBox/woodbox.fbx");
        if (crateAsset != null)
        {
            var crate = InstantiateImported(crateAsset, visual.transform, "WoodBox", 1.15f);
            ApplyMaterial(crate, _materials.WoodTexture);
            AlignImportedBottom(crate, -0.43f);
        }
        else
        {
            BuilderPaths.Cube("Crate", visual.transform, Vector3.zero, new Vector3(0.82f, 0.82f, 0.82f),
                _materials.Crate);
        }

        BuilderPaths.Cube("Label", visual.transform, new Vector3(0f, 0.05f, -0.5f),
            new Vector3(0.42f, 0.18f, 0.02f), _materials.Danger);
        BuilderPaths.Cube("HandleL", visual.transform, new Vector3(-0.5f, 0.22f, 0f),
            new Vector3(0.12f, 0.08f, 0.3f), _materials.Metal);
        BuilderPaths.Cube("HandleR", visual.transform, new Vector3(0.5f, 0.22f, 0f),
            new Vector3(0.12f, 0.08f, 0.3f), _materials.Metal);

        return BuilderPaths.CreatePrefab(root, BuilderPaths.Prefabs + "/Interactables/" + PartPrefabName("item_load") + ".prefab");
    }

    private static void BuildScenes(GameObject assistantPrefab, Dictionary<string, GameObject> partPrefabs,
        GameObject loadPrefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.32f, 0.37f, 0.44f);
        RenderSettings.ambientEquatorColor = new Color(0.23f, 0.25f, 0.30f);
        RenderSettings.ambientGroundColor = new Color(0.17f, 0.17f, 0.18f);
        RenderSettings.fog = false;

        var roomRoot = new GameObject("Workshop").transform;
        var lightingRoot = new GameObject("LevelLighting").transform;
        CreateRoom(roomRoot, lightingRoot);
        var station = CreateWorkbench(roomRoot);
        CreatePartSpawns(roomRoot, partPrefabs);
        CreateLoadStation(roomRoot, loadPrefab, out LoadMover loadMover);
        var assistant = CreateAssistant(assistantPrefab);
        CreateBackgroundMusic();

        var devices = new GameObject("Devices").transform;
        XrRigRefs rig = CreateXrRig(devices);
        BuildUiTemplatePrefabs();

        var systemsRoot = new GameObject("Systems");
        var stageManager = systemsRoot.AddComponent<StageManager>();
        var journal = systemsRoot.AddComponent<JournalService>();
        journal.ConfigureSeed(new[]
        {
            "Цель: поднять груз на платформу, подобрав механизм.",
            "Помните: выигрыш в силе увеличивает путь руки."
        });
        var stats = systemsRoot.AddComponent<AttemptStats>();
        var outcomes = systemsRoot.AddComponent<OutcomePlayer>();
        var lift = systemsRoot.AddComponent<LiftMechanic>();
        var questionRunner = systemsRoot.AddComponent<QuestionRunner>();
        var flow = systemsRoot.AddComponent<StageFlow>();
        var presenter = systemsRoot.AddComponent<ScenarioPresenter>();
        systemsRoot.AddComponent<ScenarioControls>().Configure(stageManager);

        var screensRoot = new GameObject("Screens").transform;
        ScreenRefs screenRefs = CreateScreens(screensRoot, outcomes, journal, stats);
        IntroVideoController introVideo = screenRefs.Video;
        if (introVideo != null) introVideo.gameObject.SetActive(false);
        MenuRefs menu = CreateStartMenu(screensRoot);

        var desktopPlayer = rig.Origin.AddComponent<DesktopPlayerController>();
        desktopPlayer.Configure(rig.Camera, rig.CharacterController);
        desktopPlayer.enabled = false;

        var desktopInteractor = rig.Origin.AddComponent<DesktopInteractor>();
        desktopInteractor.Configure(rig.Camera, rig.Manager);
        desktopInteractor.enabled = false;

        var gameMode = systemsRoot.AddComponent<GameModeController>();
        gameMode.Configure(stageManager, menu.Canvas, rig.Simulator,
            new[] { rig.LeftController, rig.RightController, rig.Locomotion }, rig.Modality,
            desktopPlayer, desktopInteractor, rig.UiInput, introVideo);
        UnityEventTools.AddPersistentListener(menu.VrButton.onClick, gameMode.SelectVr);
        UnityEventTools.AddPersistentListener(menu.DesktopButton.onClick, gameMode.SelectDesktop);

        var bindings = new List<StageManager.StageBinding>();
        foreach (var data in ProjectDataBuilder.Stages)
        {
            var binding = new StageManager.StageBinding
            {
                data = data,
                activeObjects = Array.Empty<GameObject>()
            };
            if (data != null && data.stageId == "S04")
            {
                UnityEventTools.AddStringPersistentListener(binding.onEnter, journal.AddNote,
                    "Вывод: положение опоры рычага влияет на требуемое усилие и путь руки.");
                UnityEventTools.AddStringPersistentListener(binding.onEnter, journal.AddNote,
                    "Вывод: соотношение размеров шестерён влияет на скорость и направление вращения.");
                UnityEventTools.AddStringPersistentListener(binding.onEnter, journal.AddNote,
                    "Вывод: схема блоков уменьшает требуемое усилие, увеличивая путь.");
            }
            bindings.Add(binding);
        }
        stageManager.Configure(assistant, bindings, false);
        outcomes.Configure(stageManager, assistant, journal, stats);
        lift.ConfigureContext(stageManager, outcomes);

        var setups = new[]
        {
            new LiftMechanic.StageSetup
            {
                stageId = "S02", task = ProjectDataBuilder.TaskLever, rules = ProjectDataBuilder.RulesS02
            },
            new LiftMechanic.StageSetup
            {
                stageId = "S03", task = ProjectDataBuilder.TaskGears, rules = ProjectDataBuilder.RulesS03
            },
            new LiftMechanic.StageSetup
            {
                stageId = "S05", task = ProjectDataBuilder.TaskMain, rules = ProjectDataBuilder.RulesLift
            },
            new LiftMechanic.StageSetup
            {
                stageId = "S06", task = ProjectDataBuilder.TaskTransfer, rules = ProjectDataBuilder.RulesS06
            }
        };
        lift.Configure(ProjectDataBuilder.RulesLift, ProjectDataBuilder.TaskMain, station.Sockets, "btn_test",
            screenRefs.Effort, screenRefs.Path, screenRefs.Speed, loadMover, setups);
        lift.SetActiveStages(new[] { "S02", "S03", "S05", "S06" });

        var placementHints = systemsRoot.AddComponent<PlacementFieldController>();
        placementHints.Configure(station.Sockets, rig.Camera);

        questionRunner.Configure(ProjectDataBuilder.Questions, screenRefs.Question,
            screenRefs.Question.GetComponent<ScreenPlacer>(), assistant, true);
        flow.Configure(stageManager, outcomes, questionRunner, screenRefs.Question, assistant);
        presenter.Configure(stageManager, screenRefs.StageLabel, screenRefs.Result, ProjectDataBuilder.Result);

        CreateEffects(screensRoot, outcomes);
        AddWorkshopColliders(roomRoot);
        MarkEnvironmentStatic();

        var scenePaths = new[]
        {
            BuilderPaths.Scenes + "/Main_Stage2.unity",
            BuilderPaths.Scenes + "/Main_Stage3.unity",
            BuilderPaths.Scenes + "/Main_Stage4.unity",
            BuilderPaths.Scenes + "/Main_Stage5.unity"
        };
        foreach (var path in scenePaths)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[WorkshopBuilder] Сцена сохранена: {path}");
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePaths[^1], true) };
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePaths[^1]);
    }

    private static void CreateRoom(Transform root, Transform lightingRoot)
    {
        var workshopAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.ImportedWorkshop + "/Workshop/workshop.fbx");
        if (workshopAsset == null)
        {
            Debug.LogError("[WorkshopBuilder] Не найдена модель мастерской workshop.fbx");
            return;
        }

        var environment = (GameObject)PrefabUtility.InstantiatePrefab(workshopAsset, root);
        environment.name = "WorkshopEnvironment";
        environment.transform.position = new Vector3(2.476f, -0.029f, 2.66f);
        environment.transform.rotation = Quaternion.identity;
        environment.transform.localScale = Vector3.one * 0.2f;

        RemoveImportedLightsAndCameras(environment);

        HideImported(environment,
            "Cube.112", "Cube.113", "Cube.114", "Cube.115", "Cube.116",
            "Cube.117", "Cube.118", "Cube.119", "Cube.120",
            "Wooden_box_01", "Wooden_box_01.001", "Wooden_box_01.002");

        var floor = CreateInvisibleCollider(root, "FloorCollision", new Vector3(0f, -0.05f, 0f),
            new Vector3(10.9f, 0.1f, 11.2f));
        floor.AddComponent<TeleportationArea>();
        CreateInvisibleCollider(root, "CeilingCollision", new Vector3(0f, 3.68f, 0f),
            new Vector3(10.9f, 0.1f, 11.2f));
        CreateInvisibleCollider(root, "Wall_Back_Collision", new Vector3(0f, 1.8f, 5.55f),
            new Vector3(11f, 3.8f, 0.2f));
        CreateInvisibleCollider(root, "Wall_Front_Collision", new Vector3(0f, 1.8f, -5.55f),
            new Vector3(11f, 3.8f, 0.2f));
        CreateInvisibleCollider(root, "Wall_Left_Collision", new Vector3(-5.45f, 1.8f, 0f),
            new Vector3(0.2f, 3.8f, 11.2f));
        CreateInvisibleCollider(root, "Wall_Right_Collision", new Vector3(5.45f, 1.8f, 0f),
            new Vector3(0.2f, 3.8f, 11.2f));

        BuilderPaths.Primitive(PrimitiveType.Cube, "Ceiling", root, new Vector3(0f, 3.57f, 0f),
            new Vector3(11.4f, 0.06f, 11.7f), _materials.Ceiling);

        var ropeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.ImportedWorkshop + "/Rope/source/Real Rope.fbx");
        if (ropeAsset != null)
        {
            var coil = InstantiateImported(ropeAsset, root, "RopeCoil", 0.12f);
            ApplyMaterial(coil, _materials.Rope);
            AlignImportedBottom(coil, 0f);
            coil.transform.position += new Vector3(0.35f, 0.99f, 3.92f);
        }

        CreateLamp(root, lightingRoot, new Vector3(-2.6f, 3.3f, 1.2f));
        CreateLamp(root, lightingRoot, new Vector3(2.6f, 3.3f, 1.2f));
        CreateLamp(root, lightingRoot, new Vector3(-2.6f, 3.3f, 3.4f));
        CreateLamp(root, lightingRoot, new Vector3(2.6f, 3.3f, 3.4f));

        var moon = new GameObject("Directional Light", typeof(Light));
        var light = moon.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.55f;
        light.color = new Color(1f, 0.97f, 0.92f);
        moon.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
        moon.transform.SetParent(lightingRoot, false);

        var volumeGo = new GameObject("Global Volume", typeof(Volume));
        volumeGo.transform.SetParent(lightingRoot, false);
        var volume = volumeGo.GetComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 0f;
        volume.weight = 1f;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GraphicsProjectSetup.PostProfilePath)
                               ?? AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
    }

    private static GameObject CreateInvisibleCollider(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var collider = go.AddComponent<BoxCollider>();
        collider.size = size;
        return go;
    }

    private static void CreateLamp(Transform parent, Transform lightingRoot, Vector3 position)
    {
        BuilderPaths.Cylinder("LampCord", parent, position + Vector3.up * 0.18f, new Vector3(0.02f, 0.18f, 0.02f),
            _materials.Dark);
        BuilderPaths.Cylinder("LampShade", parent, position, new Vector3(0.35f, 0.12f, 0.35f),
            _materials.Metal);
        BuilderPaths.Cylinder("LampBulb", parent, position + Vector3.down * 0.12f, new Vector3(0.14f, 0.08f, 0.14f),
            _materials.Accent);

        var lampGo = new GameObject("Point Light", typeof(Light));
        lampGo.transform.SetParent(lightingRoot, false);
        lampGo.transform.position = position + Vector3.down * 0.2f;
        var lamp = lampGo.GetComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 7f;
        lamp.intensity = 0.65f;
        lamp.color = new Color(1f, 0.82f, 0.62f);
    }

    private static int AddWorkshopColliders(Transform root)
    {
        int count = 0;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || !filter.gameObject.activeInHierarchy) continue;

            var renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null || !renderer.enabled) continue;

            // У деталей, слотов и верстака уже есть коллайдер выше по иерархии.
            if (filter.GetComponentInParent<Collider>() != null) continue;

            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            count++;
        }

        Debug.Log($"[WorkshopBuilder] Коллайдеров мастерской добавлено: {count}");
        return count;
    }

    private static void MarkEnvironmentStatic()
    {
        const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic |
                                        StaticEditorFlags.OccluderStatic |
                                        StaticEditorFlags.OccludeeStatic |
                                        StaticEditorFlags.ReflectionProbeStatic |
                                        StaticEditorFlags.ContributeGI;

        int count = 0;
        foreach (var mesh in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var go = mesh.gameObject;
            if (go.GetComponentInParent<Rigidbody>() != null) continue;
            if (go.GetComponentInParent<XRBaseInteractable>() != null) continue;
            if (go.GetComponentInParent<XRBaseInteractor>() != null) continue;
            if (go.GetComponentInParent<Light>() != null) continue;
            if (go.GetComponentInParent<Canvas>() != null) continue;
            if (IsUnder(go.transform, "Devices") || IsUnder(go.transform, "Assistant") ||
                IsUnder(go.transform, "Systems") || IsUnder(go.transform, "LevelLighting")) continue;

            GameObjectUtility.SetStaticEditorFlags(go, flags);
            count++;
        }

        Debug.Log($"[WorkshopBuilder] Статических объектов: {count}");
    }

    private static bool IsUnder(Transform transform, string rootName)
    {
        for (var current = transform; current != null; current = current.parent)
            if (current.name == rootName) return true;
        return false;
    }

    private sealed class StationRefs
    {
        public FilteredSocket[] Sockets;
    }

    private sealed class MenuRefs
    {
        public Canvas Canvas;
        public Button VrButton;
        public Button DesktopButton;
    }

    private sealed class XrRigRefs
    {
        public GameObject Origin;
        public Camera Camera;
        public CharacterController CharacterController;
        public XRInputModalityManager Modality;
        public GameObject LeftController;
        public GameObject RightController;
        public GameObject Locomotion;
        public GameObject Simulator;
        public XRInteractionManager Manager;
        public XRUIInputModule UiInput;
    }

    private static StationRefs CreateWorkbench(Transform root)
    {
        var bench = new GameObject("Workbench").transform;
        bench.SetParent(root, false);

        BuilderPaths.Primitive(PrimitiveType.Cube, "Workbench_Top", bench, new Vector3(-2.1f, 0.92f, 3.55f),
            new Vector3(5.2f, 0.12f, 1.1f), _materials.WoodTexture, keepCollider: true);
        BuilderPaths.Primitive(PrimitiveType.Cube, "Workbench_Back", bench, new Vector3(-2.1f, 1.55f, 4.08f),
            new Vector3(5.2f, 1.3f, 0.08f), _materials.WoodTexture, keepCollider: true);
        for (int i = -1; i <= 1; i += 2)
        {
            BuilderPaths.Primitive(PrimitiveType.Cube, "WorkbenchLegX" + i, bench,
                new Vector3(-2.1f + i * 2.45f, 0.45f, 3.55f), new Vector3(0.14f, 0.9f, 0.9f),
                _materials.Metal, keepCollider: true);
        }
        for (int i = 0; i < 3; i++)
            CreateDrawer(bench, i, -4.1f + i * 1.4f);

        var slots = new FilteredSocket[3];
        slots[0] = CreateSocket(bench, "socket_slot_1", 1, new Vector3(-3.6f, 0.99f, 3.7f), _materials.Slot1,
            new[] { "item_lever_near", "item_lever_far" }, "МЕСТО: РЫЧАГ");
        slots[1] = CreateSocket(bench, "socket_slot_2", 2, new Vector3(-2.2f, 0.99f, 3.7f), _materials.Slot2,
            new[] { "item_gear_small_big", "item_gear_big_small" }, "МЕСТО: ШЕСТЕРНИ");
        slots[2] = CreateSocket(bench, "socket_slot_3", 3, new Vector3(-0.8f, 0.99f, 3.7f), _materials.Slot3,
            new[] { "item_pulley_2" }, "МЕСТО: БЛОК");

        CreateTestButton(bench);

        BuilderPaths.Cube("Shelf_L", bench, new Vector3(-4.45f, 1.8f, 4.0f), new Vector3(0.5f, 0.08f, 0.7f),
            _materials.WoodTexture);
        BuilderPaths.Cube("Shelf_R", bench, new Vector3(0.25f, 1.8f, 4.0f), new Vector3(0.5f, 0.08f, 0.7f),
            _materials.WoodTexture);
        BuilderPaths.Cube("ToolBox", bench, new Vector3(-4.4f, 1.98f, 4.0f), new Vector3(0.45f, 0.3f, 0.5f),
            _materials.Danger);
        BuilderPaths.Cube("ToolBox2", bench, new Vector3(0.2f, 1.98f, 4.0f), new Vector3(0.45f, 0.3f, 0.5f),
            _materials.Metal);

        return new StationRefs { Sockets = slots };
    }

    private static void CreateDrawer(Transform bench, int index, float x)
    {
        var root = new GameObject("Drawer" + index);
        root.transform.SetParent(bench, false);
        root.transform.localPosition = new Vector3(x, 0.62f, 3.02f);

        var moving = new GameObject("Moving").transform;
        moving.SetParent(root.transform, false);

        var facade = BuilderPaths.Cube("Facade", moving, Vector3.zero,
            new Vector3(1.2f, 0.36f, 0.05f), _materials.Dark);
        facade.AddComponent<BoxCollider>();
        BuilderPaths.Cube("Handle", moving, new Vector3(0f, 0f, -0.06f),
            new Vector3(0.35f, 0.05f, 0.04f), _materials.Accent);

        BuilderPaths.Cube("Bottom", moving, new Vector3(0f, -0.15f, 0.32f),
            new Vector3(1.12f, 0.03f, 0.58f), _materials.WoodTexture);
        BuilderPaths.Cube("SideL", moving, new Vector3(-0.56f, 0f, 0.32f),
            new Vector3(0.03f, 0.32f, 0.58f), _materials.WoodTexture);
        BuilderPaths.Cube("SideR", moving, new Vector3(0.56f, 0f, 0.32f),
            new Vector3(0.03f, 0.32f, 0.58f), _materials.WoodTexture);
        BuilderPaths.Cube("Back", moving, new Vector3(0f, 0f, 0.62f),
            new Vector3(1.12f, 0.32f, 0.03f), _materials.WoodTexture);

        CreateDrawerContents(moving, index);

        var simple = root.AddComponent<XRSimpleInteractable>();
        simple.selectMode = InteractableSelectMode.Single;

        var drawer = root.AddComponent<SlidingDrawer>();
        drawer.Configure(moving, Vector3.zero, new Vector3(0f, 0f, -0.36f), index == 1);
    }

    private static void CreateDrawerContents(Transform moving, int index)
    {
        switch (index)
        {
            case 0:
                BuilderPaths.Cube("FastenerTray", moving, new Vector3(-0.30f, -0.07f, 0.27f),
                    new Vector3(0.36f, 0.12f, 0.28f), _materials.Crate);
                for (int i = 0; i < 4; i++)
                {
                    BuilderPaths.Cylinder("Bolt" + i, moving,
                        new Vector3(-0.38f + i * 0.075f, -0.01f, 0.24f),
                        new Vector3(0.045f, 0.07f, 0.045f), _materials.Metal);
                }
                BuilderPaths.Cube("WrenchHandle", moving, new Vector3(0.18f, -0.09f, 0.31f),
                    new Vector3(0.42f, 0.05f, 0.07f), _materials.Metal, Quaternion.Euler(0f, 18f, 0f));
                BuilderPaths.Cube("WrenchJaw", moving, new Vector3(0.39f, -0.09f, 0.37f),
                    new Vector3(0.10f, 0.05f, 0.14f), _materials.Metal, Quaternion.Euler(0f, 18f, 0f));
                break;

            case 1:
                BuilderPaths.Cube("ToolTray", moving, new Vector3(0f, -0.08f, 0.30f),
                    new Vector3(0.62f, 0.10f, 0.36f), _materials.Metal);
                BuilderPaths.Cylinder("ScrewdriverA", moving, new Vector3(-0.20f, -0.02f, 0.28f),
                    new Vector3(0.05f, 0.18f, 0.05f), _materials.Danger, Quaternion.Euler(90f, 0f, 0f));
                BuilderPaths.Cylinder("ScrewdriverB", moving, new Vector3(0.02f, -0.02f, 0.28f),
                    new Vector3(0.05f, 0.16f, 0.05f), _materials.Accent, Quaternion.Euler(90f, 0f, 0f));
                BuilderPaths.Cube("Chisel", moving, new Vector3(0.23f, -0.06f, 0.30f),
                    new Vector3(0.08f, 0.04f, 0.34f), _materials.WoodTexture, Quaternion.Euler(0f, 8f, 0f));
                break;

            default:
                CreateSpareGear(moving, new Vector3(0.20f, -0.02f, 0.31f), 0.15f, _materials.Gear);
                BuilderPaths.Cylinder("SpareBearing", moving, new Vector3(-0.28f, -0.05f, 0.28f),
                    new Vector3(0.16f, 0.06f, 0.16f), _materials.Metal, Quaternion.Euler(90f, 0f, 0f));
                BuilderPaths.Cube("Rag", moving, new Vector3(-0.30f, -0.10f, 0.47f),
                    new Vector3(0.26f, 0.04f, 0.18f), _materials.Danger);
                break;
        }
    }

    private static void CreateSpareGear(Transform parent, Vector3 center, float radius, Material material)
    {
        BuilderPaths.Cylinder("SpareGearDisc", parent, center,
            new Vector3(radius * 2f, 0.05f, radius * 2f), material, Quaternion.Euler(90f, 0f, 0f));
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 2f / 8f;
            var position = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            BuilderPaths.Cube("SpareGearTooth" + i, parent, position,
                new Vector3(0.06f, 0.06f, 0.1f), material, Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
        }
    }

    private static FilteredSocket CreateSocket(Transform parent, string socketId, int number, Vector3 position,
        Material color, string[] allowedIds, string hintLabel)
    {
        var root = new GameObject(socketId);
        root.layer = 0;
        root.transform.SetParent(parent, false);
        root.transform.position = position;

        var pad = BuilderPaths.Cylinder("Pad", root.transform, new Vector3(0f, 0.03f, 0f),
            new Vector3(0.28f, 0.03f, 0.28f), color);
        BuilderPaths.Cylinder("PadInner", root.transform, new Vector3(0f, 0.06f, 0f),
            new Vector3(0.19f, 0.03f, 0.19f), _materials.Dark);
        BuilderPaths.Cube("SlotFrame", root.transform, new Vector3(0f, 0.0f, 0.0f),
            new Vector3(0.62f, 0.06f, 0.62f), _materials.Dark);
        BuilderPaths.Cube("SlotPostL", root.transform, new Vector3(-0.31f, 0.3f, 0f),
            new Vector3(0.05f, 0.6f, 0.05f), _materials.Metal);
        BuilderPaths.Cube("SlotPostR", root.transform, new Vector3(0.31f, 0.3f, 0f),
            new Vector3(0.05f, 0.6f, 0.05f), _materials.Metal);

        var highlight = pad.AddComponent<HighlightTarget>();
        highlight.Configure("hl_" + socketId, _materials.Highlight);

        var attach = new GameObject("AttachPoint");
        attach.transform.SetParent(root.transform, false);
        attach.transform.localPosition = new Vector3(0f, 0.36f, 0f);

        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.3f, 0f);
        trigger.size = new Vector3(0.6f, 0.7f, 0.6f);

        var socket = root.AddComponent<FilteredSocket>();
        socket.attachTransform = attach.transform;
        socket.showInteractableHoverMeshes = false;
        socket.recycleDelayTime = 0.05f;
        socket.SetAllowedIds(allowedIds);

        var relay = root.AddComponent<SocketRelay>();
        relay.Configure(socketId);

        // Поле-окантовка «куда ставить»: появляется по удержанию Grip (G) для подходящего механизма.
        var placementField = CreatePlacementField(root.transform, hintLabel);
        socket.SetPlacementField(placementField);
        return socket;
    }

    private static GameObject CreatePlacementField(Transform parent, string labelText)
    {
        var field = new GameObject("PlacementField");
        field.transform.SetParent(parent, false);
        field.transform.localPosition = new Vector3(0f, 0.075f, 0f);

        const float half = 0.46f;
        const float thickness = 0.045f;
        const float barHeight = 0.03f;
        const float corner = 0.12f;
        var mat = _materials.PlacementField;
        BuilderPaths.Cube("FrameFront", field.transform, new Vector3(0f, 0f, -half),
            new Vector3(half * 2f + thickness, barHeight, thickness), mat);
        BuilderPaths.Cube("FrameBack", field.transform, new Vector3(0f, 0f, half),
            new Vector3(half * 2f + thickness, barHeight, thickness), mat);
        BuilderPaths.Cube("FrameLeft", field.transform, new Vector3(-half, 0f, 0f),
            new Vector3(thickness, barHeight, half * 2f + thickness), mat);
        BuilderPaths.Cube("FrameRight", field.transform, new Vector3(half, 0f, 0f),
            new Vector3(thickness, barHeight, half * 2f + thickness), mat);
        for (int ix = -1; ix <= 1; ix += 2)
        for (int iz = -1; iz <= 1; iz += 2)
            BuilderPaths.Cube($"Corner_{ix}_{iz}", field.transform, new Vector3(ix * half, 0.012f, iz * half),
                new Vector3(corner, barHeight * 1.5f, corner), mat);

        CreateFieldLabel(field.transform, "FieldLabel", labelText, new Vector3(0f, 0.86f, 0f),
            new Vector2(760f, 150f), 62f, new Color(0.55f, 1f, 0.75f));
        field.AddComponent<PlacementField>();
        field.SetActive(false);
        return field;
    }

    private static void CreateFieldLabel(Transform parent, string name, string text, Vector3 localPosition,
        Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.001f;
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        go.GetComponent<RectTransform>().sizeDelta = size;
        // Без GraphicRaycaster: подпись не перехватывает луч UI-взаимодействия.
        BuilderPaths.CreateText(go.transform, "Text", text, Vector2.zero, size, fontSize, color);
    }

    private static void CreateTestButton(Transform parent)
    {
        BuilderPaths.Cube("ButtonPedestal", parent, new Vector3(0.25f, 0.45f, 2.7f),
            new Vector3(0.35f, 0.9f, 0.35f), _materials.Metal);

        var root = new GameObject("btn_test");
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(0.25f, 0.96f, 2.7f);

        var baseGo = BuilderPaths.Cube("Base", root.transform, new Vector3(0f, 0.05f, 0f),
            new Vector3(0.48f, 0.12f, 0.48f), _materials.Dark);
        var baseHighlight = baseGo.AddComponent<HighlightTarget>();
        baseHighlight.Configure("hl_btn_test", _materials.Highlight);

        var cap = BuilderPaths.Cube("Cap", root.transform, new Vector3(0f, 0.16f, 0f),
            new Vector3(0.30f, 0.12f, 0.30f), _materials.Button);
        var capCollider = cap.AddComponent<BoxCollider>();
        capCollider.size = Vector3.one;

        var simple = cap.AddComponent<XRSimpleInteractable>();
        simple.selectMode = InteractableSelectMode.Single;

        var relay = cap.AddComponent<InteractionRelay>();
        relay.Configure("btn_test");

        var toggle = cap.AddComponent<ToggleInteractable>();
        toggle.Configure(cap.transform, Vector3.zero, new Vector3(-12f, 0f, 0f), false, false, 12f, false);

        var label = BuilderPaths.CreateCanvas("ButtonLabel", root.transform, new Vector2(800f, 220f), 0.001f);
        label.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        BuilderPaths.CreatePanel(label.transform, "Backdrop", new Vector2(800f, 220f), Vector2.zero,
            new Color(0.02f, 0.04f, 0.06f, 0.9f));
        BuilderPaths.CreateText(label.transform, "Text", "ИСПЫТАНИЕ", Vector2.zero, new Vector2(760f, 180f), 44f,
            Color.white);
    }

    private static void CreatePartSpawns(Transform root, Dictionary<string, GameObject> prefabs)
    {
        var group = new GameObject("Parts").transform;
        group.SetParent(root, false);

        Spawn("item_lever_near", new Vector3(-4.2f, 1.2f, 3.15f), 0.8f);
        Spawn("item_lever_far", new Vector3(-2.9f, 1.2f, 3.15f), 0.8f);
        Spawn("item_gear_small_big", new Vector3(-1.7f, 1.27f, 3.15f));
        Spawn("item_gear_big_small", new Vector3(-0.68f, 1.27f, 3.15f));
        Spawn("item_pulley_2", new Vector3(0.15f, 1.52f, 3.15f));

        void Spawn(string id, Vector3 position, float scale = 1f)
        {
            if (!prefabs.TryGetValue(id, out var prefab) || prefab == null)
            {
                Debug.LogError($"[WorkshopBuilder] Нет префаба детали '{id}'");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            instance.name = id;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * scale;
        }
    }

    private static void CreateLoadStation(Transform root, GameObject loadPrefab, out LoadMover loadMover)
    {
        var platform = new GameObject("LoadPlatform").transform;
        platform.SetParent(root, false);

        BuilderPaths.Primitive(PrimitiveType.Cube, "PlatformTop", platform, new Vector3(3.6f, 2.14f, 0.8f),
            new Vector3(1.5f, 0.12f, 1.5f), _materials.Metal, keepCollider: true);
        for (int i = -1; i <= 1; i += 2)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                BuilderPaths.Primitive(PrimitiveType.Cube, "PlatformLeg" + i + "_" + j, platform,
                    new Vector3(3.6f + i * 0.62f, 1.07f, 0.8f + j * 0.62f),
                    new Vector3(0.1f, 2.14f, 0.1f), _materials.Metal, keepCollider: true);
            }
        }
        BuilderPaths.Cube("PlatformStripe", platform, new Vector3(3.6f, 2.22f, 0.8f),
            new Vector3(1.3f, 0.04f, 0.22f), _materials.Accent);
        BuilderPaths.Cube("PlatformSign", platform, new Vector3(3.6f, 2.62f, 1.5f),
            new Vector3(1.1f, 0.3f, 0.06f), _materials.Dark);

        var platformPoint = new GameObject("PlatformPoint");
        platformPoint.transform.SetParent(platform, false);
        platformPoint.transform.position = new Vector3(3.6f, 2.65f, 0.8f);

        var craneAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
            BuilderPaths.ImportedWorkshop + "/Manipulator/manipulator.fbx");
        if (craneAsset != null)
        {
            var crane = InstantiateImported(craneAsset, platform, "LiftCrane", 1f);
            AlignImportedBottom(crane, 0f);
            crane.transform.position += new Vector3(3.4f, 0f, -3.5f);
            crane.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        }

        var load = (GameObject)PrefabUtility.InstantiatePrefab(loadPrefab, root);
        load.name = "item_load";
        load.transform.position = new Vector3(3.6f, 0.65f, 0.8f);

        var system = new GameObject("LoadMover");
        system.transform.SetParent(root, false);
        loadMover = system.AddComponent<LoadMover>();
        loadMover.Configure(load.transform, platformPoint.transform);

        CreateLoadFieldMarker(root, new Vector3(3.6f, 0f, 0.8f));
    }

    private static void CreateLoadFieldMarker(Transform root, Vector3 center)
    {
        var field = new GameObject("LoadField");
        field.transform.SetParent(root, false);
        field.transform.position = center;

        const float half = 0.78f;
        const float thickness = 0.06f;
        const float barHeight = 0.025f;
        var mat = _materials.LoadField;
        BuilderPaths.Cube("FrameFront", field.transform, new Vector3(0f, 0.03f, -half),
            new Vector3(half * 2f + thickness, barHeight, thickness), mat);
        BuilderPaths.Cube("FrameBack", field.transform, new Vector3(0f, 0.03f, half),
            new Vector3(half * 2f + thickness, barHeight, thickness), mat);
        BuilderPaths.Cube("FrameLeft", field.transform, new Vector3(-half, 0.03f, 0f),
            new Vector3(thickness, barHeight, half * 2f + thickness), mat);
        BuilderPaths.Cube("FrameRight", field.transform, new Vector3(half, 0.03f, 0f),
            new Vector3(thickness, barHeight, half * 2f + thickness), mat);
        const float corner = 0.18f;
        for (int ix = -1; ix <= 1; ix += 2)
        for (int iz = -1; iz <= 1; iz += 2)
            BuilderPaths.Cube($"Corner_{ix}_{iz}", field.transform, new Vector3(ix * half, 0.045f, iz * half),
                new Vector3(corner, 0.05f, corner), mat);

        CreateFieldLabel(field.transform, "LoadFieldLabel", "ПОЛЕ ГРУЗА", new Vector3(0f, 0.48f, -half - 0.02f),
            new Vector2(900f, 150f), 58f, new Color(1f, 0.78f, 0.3f));
    }

    private static AssistantController CreateAssistant(GameObject assistantPrefab)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(assistantPrefab);
        instance.transform.position = new Vector3(2.2f, 0f, 2.4f);
        instance.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -1.5f) - instance.transform.position);
        return instance.GetComponent<AssistantController>();
    }

    private static void CreateBackgroundMusic()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssistantAssets.MusicPath);
        if (clip == null)
        {
            Debug.LogError($"[WorkshopBuilder] Не найдена фоновая музыка: {AssistantAssets.MusicPath}");
            return;
        }

        var go = new GameObject("BackgroundMusic");
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.16f;
        source.priority = 64;
        source.dopplerLevel = 0f;
        source.reverbZoneMix = 0f;

        var lowPass = go.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 1000f;
        lowPass.lowpassResonanceQ = 1f;

        var music = go.AddComponent<BackgroundMusic>();
        music.Configure(source, 0.16f, 1.5f);
    }

    private static XrRigRefs CreateXrRig(Transform devices)
    {
        var refs = new XrRigRefs();

        var originPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
        if (originPrefab != null)
        {
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(originPrefab, devices);
            origin.name = "XR Origin";
            origin.transform.position = new Vector3(0f, 0f, -1.5f);
            origin.transform.rotation = Quaternion.identity;

            var xrOrigin = origin.GetComponent<XROrigin>();
            if (xrOrigin != null) xrOrigin.CameraYOffset = 1.65f;

            // Без активного XR-устройства XROrigin не применяет CameraYOffset,
            // поэтому сразу поднимаем Camera Offset на рост игрока.
            var cameraOffset = origin.transform.Find("Camera Offset");
            if (cameraOffset != null)
            {
                var offsetPosition = cameraOffset.localPosition;
                offsetPosition.y = 1.65f;
                cameraOffset.localPosition = offsetPosition;
            }

            // В Starter Assets у NearFarInteractor маска лучей по умолчанию = Default + UI,
            // поэтому детали и груз на слое Items были невидимы для контроллеров.
            // Включаем также слой Items для ближнего и дальнего захвата и для телепорта.
            int raycastMask = (1 << 0) | (1 << 5) | (1 << _itemsLayer);
            foreach (var caster in origin.GetComponentsInChildren<CurveInteractionCaster>(true))
            {
                caster.raycastMask = raycastMask;
                PrefabUtility.RecordPrefabInstancePropertyModifications(caster);
            }
            // Ближний захват (SphereInteractionCaster) в Starter Assets тоже ищет только Default —
            // включаем в его маску слой Items, иначе вблизи предметы не берутся.
            foreach (var nearCaster in origin.GetComponentsInChildren<SphereInteractionCaster>(true))
            {
                nearCaster.physicsLayerMask = raycastMask;
                PrefabUtility.RecordPrefabInstancePropertyModifications(nearCaster);
            }
            foreach (var nearFar in origin.GetComponentsInChildren<NearFarInteractor>(true))
            {
                nearFar.enableUIInteraction = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(nearFar);
            }
            foreach (var ray in origin.GetComponentsInChildren<XRRayInteractor>(true))
            {
                ray.enableUIInteraction = true;
                ray.raycastMask = raycastMask;
                PrefabUtility.RecordPrefabInstancePropertyModifications(ray);
            }

            refs.Origin = origin;
            refs.Camera = origin.GetComponentInChildren<Camera>(true);
            if (refs.Camera != null)
            {
                // Постобработка (ACES/Bloom/цветокоррекция) и SMAA на камере игрока.
                var cameraData = refs.Camera.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData == null) cameraData = refs.Camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = true;
                cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                cameraData.antialiasingQuality = AntialiasingQuality.High;
                cameraData.dithering = true;
                cameraData.stopNaN = true;
                cameraData.renderShadows = true;
                cameraData.volumeLayerMask = ~0;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cameraData);
            }
            refs.CharacterController = origin.GetComponent<CharacterController>();
            refs.Modality = origin.GetComponent<XRInputModalityManager>();
            if (cameraOffset != null)
            {
                refs.LeftController = cameraOffset.Find("Left Controller")?.gameObject;
                refs.RightController = cameraOffset.Find("Right Controller")?.gameObject;
            }
            refs.Locomotion = origin.transform.Find("Locomotion")?.gameObject;
        }
        else
        {
            Debug.LogError($"[WorkshopBuilder] Не найден префаб XR Origin: {XrOriginPrefabPath}");
        }

        var simulatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath);
        if (simulatorPrefab != null)
        {
            var simulator = (GameObject)PrefabUtility.InstantiatePrefab(simulatorPrefab, devices);
            simulator.name = "XR Device Simulator";
            simulator.transform.position = Vector3.zero;
            simulator.transform.rotation = Quaternion.identity;
            simulator.SetActive(false);
            refs.Simulator = simulator;
        }

        var manager = new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
        refs.Manager = manager.GetComponent<XRInteractionManager>();

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        var input = eventSystem.GetComponent<XRUIInputModule>();
        if (input != null)
        {
            input.enableXRInput = true;
            input.enableMouseInput = true;
            input.enableTouchInput = true;
            refs.UiInput = input;
        }

        return refs;
    }

    private static void BuildUiTemplatePrefabs()
    {
        var baseCanvas = BuilderPaths.CreateCanvas("Screen_Base", null, new Vector2(1000f, 600f), 0.001f);
        baseCanvas.gameObject.AddComponent<UIScreen>();
        BuilderPaths.CreatePanel(baseCanvas.transform, "Backdrop", new Vector2(1000f, 600f), Vector2.zero,
            new Color(0.015f, 0.035f, 0.055f, 0.97f));
        var baseRaycaster = baseCanvas.GetComponent<TrackedDeviceGraphicRaycaster>();
        if (baseRaycaster != null) baseRaycaster.blockingMask = ~0;
        BuilderPaths.CreatePrefab(baseCanvas.gameObject, BuilderPaths.UIPrefabs + "/Screen_Base.prefab");

        var option = BuilderPaths.CreateButton(null, "Button_Option", "Вариант", Vector2.zero,
            new Vector2(900f, 120f), new Color(0.12f, 0.16f, 0.22f), 38f);
        var colors = option.colors;
        colors.highlightedColor = new Color(1f, 0.86f, 0.55f);
        colors.pressedColor = new Color(0.8f, 0.65f, 0.35f);
        colors.selectedColor = new Color(1f, 0.86f, 0.55f);
        option.colors = colors;
        option.gameObject.AddComponent<UIButtonRelay>().Configure("ui_option");
        BuilderPaths.CreatePrefab(option.gameObject, BuilderPaths.UIPrefabs + "/Button_Option.prefab");

        var panel = new GameObject("Panel_Value", typeof(RectTransform), typeof(Image));
        var rect = panel.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(880f, 840f);
        var background = panel.GetComponent<Image>();
        background.color = new Color(0.04f, 0.07f, 0.10f, 0.95f);
        background.raycastTarget = false;
        BuilderPaths.CreateText(panel.transform, "Label", "ПОКАЗАТЕЛЬ", new Vector2(0f, 290f),
            new Vector2(820f, 90f), 42f, new Color(0.75f, 0.8f, 0.86f));
        var value = BuilderPaths.CreateText(panel.transform, "Value", "—", new Vector2(0f, 30f),
            new Vector2(820f, 220f), 88f, Color.white);
        var state = BuilderPaths.CreatePanel(panel.transform, "State", new Vector2(760f, 32f),
            new Vector2(0f, -250f), new Color(0.5f, 0.5f, 0.55f));
        panel.AddComponent<ValueDisplay>().Configure(value, state, null);
        BuilderPaths.CreatePrefab(panel, BuilderPaths.UIPrefabs + "/Panel_Value.prefab");
    }

    private static ScreenRefs CreateScreens(Transform root, OutcomePlayer outcomes, JournalService journal,
        AttemptStats stats)
    {
        var refs = new ScreenRefs();

        CreateStageHud(root, refs);
        CreateIndicator(root, outcomes, refs);
        CreateJournal(root, journal);
        CreateScheme(root);
        refs.Question = CreateQuestionScreen(root, outcomes);
        refs.Result = CreateResultScreen(root, stats);
        refs.Video = CreateVideoScreen(root);
        ConfigureScreenCanvases();
        return refs;
    }

    private static RenderTexture EnsureVideoRenderTexture()
    {
        string path = AssistantAssets.RenderTexturePath;
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        if (rt == null)
        {
            rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32)
            {
                name = "RT_VideoTutorial",
                useMipMap = false,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            AssetDatabase.CreateAsset(rt, path);
            return rt;
        }

        if (rt.width != 1280 || rt.height != 720)
        {
            rt.Release();
            rt.width = 1280;
            rt.height = 720;
            EditorUtility.SetDirty(rt);
        }
        return rt;
    }

    private static IntroVideoController CreateVideoScreen(Transform root)
    {
        const string prefabName = "Screen_Video";
        var canvas = BuilderPaths.CreateCanvas(prefabName, root, new Vector2(1280f, 920f), 0.001f);
        var go = canvas.gameObject;
        var placer = go.AddComponent<ScreenPlacer>();
        var videoController = go.AddComponent<IntroVideoController>();
        go.transform.position = new Vector3(0f, 1.55f, 0f);
        go.transform.rotation = Quaternion.identity;

        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(1280f, 920f), Vector2.zero,
            new Color(0.012f, 0.03f, 0.05f, 0.98f));
        BuilderPaths.CreatePanel(canvas.transform, "TopLine", new Vector2(1220f, 5f), new Vector2(0f, 452f),
            new Color(0.3f, 0.75f, 1f, 0.9f));
        BuilderPaths.CreatePanel(canvas.transform, "BottomLine", new Vector2(1220f, 5f), new Vector2(0f, -452f),
            new Color(0.3f, 0.75f, 1f, 0.9f));
        BuilderPaths.CreateText(canvas.transform, "Title", "Обучающий ролик", new Vector2(0f, 405f),
            new Vector2(1160f, 70f), 48f, new Color(0.5f, 0.88f, 1f));
        BuilderPaths.CreatePanel(canvas.transform, "VideoFrame", new Vector2(1140f, 650f), new Vector2(0f, 45f),
            new Color(0.02f, 0.03f, 0.04f, 1f));

        var videoGo = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
        videoGo.transform.SetParent(canvas.transform, false);
        var videoRect = videoGo.GetComponent<RectTransform>();
        videoRect.sizeDelta = new Vector2(1120f, 630f);
        videoRect.anchoredPosition = new Vector2(0f, 45f);
        var raw = videoGo.GetComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        var renderTexture = EnsureVideoRenderTexture();
        raw.texture = renderTexture;

        var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(AssistantAssets.VideoPath);
        if (clip == null)
            Debug.LogError($"[WorkshopBuilder] Не найден обучающий ролик: {AssistantAssets.VideoPath}");

        var player = go.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.waitForFirstFrame = true;
        player.isLooping = false;
        player.source = VideoSource.VideoClip;
        player.clip = clip;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = renderTexture;
        player.aspectRatio = VideoAspectRatio.NoScaling;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.skipOnDrop = true;

        BuilderPaths.CreateText(canvas.transform, "Hint",
            "Посмотрите ролик или нажмите «Пропустить», чтобы сразу начать работу.",
            new Vector2(0f, -300f), new Vector2(1160f, 40f), 28f, new Color(0.65f, 0.75f, 0.85f));

        var skip = BuilderPaths.CreateButton(canvas.transform, "ui_video_skip", "Пропустить",
            new Vector2(0f, -392f), new Vector2(420f, 96f), new Color(0.12f, 0.4f, 0.6f), 40f);

        videoController.Configure(player, raw, skip, placer);

        var instance = SaveScreenPrefab(go, prefabName);
        return instance.GetComponent<IntroVideoController>();
    }

    private static MenuRefs CreateStartMenu(Transform root)
    {
        var canvas = BuilderPaths.CreateCanvas("Menu_Main", root, new Vector2(1500f, 860f), 0.001f);
        canvas.transform.position = new Vector3(0f, 1.62f, 0.55f);
        canvas.transform.rotation = Quaternion.identity;
        canvas.worldCamera = Camera.main;

        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(1500f, 860f), Vector2.zero,
            new Color(0.012f, 0.03f, 0.05f, 0.98f));
        BuilderPaths.CreatePanel(canvas.transform, "TopLine", new Vector2(1440f, 5f), new Vector2(0f, 388f),
            new Color(0.3f, 0.75f, 1f, 0.9f));
        BuilderPaths.CreatePanel(canvas.transform, "BottomLine", new Vector2(1440f, 5f), new Vector2(0f, -388f),
            new Color(0.3f, 0.75f, 1f, 0.9f));

        BuilderPaths.CreateText(canvas.transform, "Title", "ИНЖЕНЕРНАЯ МАСТЕРСКАЯ",
            new Vector2(0f, 305f), new Vector2(1380f, 110f), 58f, new Color(0.5f, 0.88f, 1f));
        BuilderPaths.CreateText(canvas.transform, "Subtitle", "Группа 09 · этапы 2–5 · практикум",
            new Vector2(0f, 226f), new Vector2(1200f, 60f), 34f, new Color(0.7f, 0.78f, 0.86f));
        BuilderPaths.CreateText(canvas.transform, "Prompt", "Выберите способ управления",
            new Vector2(0f, 118f), new Vector2(1200f, 80f), 46f, Color.white);

        var vr = BuilderPaths.CreateButton(canvas.transform, "Button_VR", "3D с контроллерами",
            new Vector2(-355f, -30f), new Vector2(620f, 170f), new Color(0.08f, 0.31f, 0.52f), 42f);
        var desktop = BuilderPaths.CreateButton(canvas.transform, "Button_Desktop", "Обычное управление с ПК",
            new Vector2(355f, -30f), new Vector2(620f, 170f), new Color(0.10f, 0.36f, 0.22f), 42f);

        BuilderPaths.CreateText(canvas.transform, "VrHint", "VR · OpenXR · XR Interaction Toolkit",
            new Vector2(-355f, -150f), new Vector2(620f, 70f), 26f, new Color(0.62f, 0.72f, 0.8f));
        BuilderPaths.CreateText(canvas.transform, "DesktopHint", "WASD · обзор ПКМ · действие ЛКМ",
            new Vector2(355f, -150f), new Vector2(620f, 70f), 26f, new Color(0.62f, 0.72f, 0.8f));
        BuilderPaths.CreateText(canvas.transform, "Hint", "Меню можно нажать лучом контроллера или мышью",
            new Vector2(0f, -330f), new Vector2(1380f, 60f), 28f, new Color(0.5f, 0.6f, 0.68f));

        return new MenuRefs { Canvas = canvas, VrButton = vr, DesktopButton = desktop };
    }

    private static void ConfigureScreenCanvases()
    {
        var camera = Camera.main;
        if (camera == null) Debug.LogWarning("[WorkshopBuilder] Camera.main не найден: Event Camera у экранов не задана.");

        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (camera != null) canvas.worldCamera = camera;
            var raycaster = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (raycaster != null) raycaster.blockingMask = ~0;
        }
    }

    private static GameObject SaveScreenPrefab(GameObject screen, string fileName)
    {
        var canvas = screen.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.worldCamera = Camera.main;
            var raycaster = screen.GetComponent<TrackedDeviceGraphicRaycaster>();
            if (raycaster != null) raycaster.blockingMask = ~0;
        }

        var path = BuilderPaths.UIPrefabs + "/" + fileName + ".prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(screen, path, InteractionMode.AutomatedAction);
        // SaveAsPrefabAssetAndConnect returns the asset, but the scene object stays a
        // connected instance. References must point to that instance, otherwise the
        // runtime scripts would drive an off-scene prefab asset.
        return screen;
    }

    private static void CreateStageHud(Transform root, ScreenRefs refs)
    {
        var canvas = BuilderPaths.CreateCanvas("HUD_Stage", root, new Vector2(2400f, 260f), 0.001f);
        canvas.transform.position = new Vector3(0f, 3.32f, 5.12f);
        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(2400f, 260f), Vector2.zero,
            new Color(0.015f, 0.03f, 0.045f, 0.96f));
        BuilderPaths.CreateText(canvas.transform, "Title", "ИНЖЕНЕРНАЯ МАСТЕРСКАЯ · ГРУППА 09",
            new Vector2(0f, 68f), new Vector2(2260f, 80f), 44f, new Color(0.45f, 0.85f, 1f));
        refs.StageLabel = BuilderPaths.CreateText(canvas.transform, "Stage", "S01 · Знакомство с задачей",
            new Vector2(0f, -42f), new Vector2(2260f, 100f), 52f, Color.white);
    }

    private static void CreateIndicator(Transform root, OutcomePlayer outcomes, ScreenRefs refs)
    {
        var frame = BuilderPaths.Cube("Frame_screen_indicator", root, new Vector3(-2.6f, 2.35f, 5.12f),
            new Vector3(3.2f, 1.5f, 0.08f), _materials.Metal);
        var frameHighlight = frame.AddComponent<HighlightTarget>();
        frameHighlight.Configure("hl_indicator", _materials.Highlight);

        var canvas = BuilderPaths.CreateCanvas("screen_indicator", root, new Vector2(3200f, 1500f), 0.001f);
        canvas.transform.position = new Vector3(-2.6f, 2.35f, 5.06f);
        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(3200f, 1500f), Vector2.zero,
            new Color(0.015f, 0.035f, 0.05f, 0.97f));
        BuilderPaths.CreateText(canvas.transform, "Header", "ПОКАЗАТЕЛИ ИСПЫТАНИЯ", new Vector2(0f, 610f),
            new Vector2(3000f, 120f), 58f, new Color(0.45f, 0.85f, 1f));

        var columns = new[] { "УСИЛИЕ", "ПУТЬ РУКИ", "СКОРОСТЬ ГРУЗА" };
        var panelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BuilderPaths.UIPrefabs + "/Panel_Value.prefab");
        if (panelPrefab == null) Debug.LogError("[WorkshopBuilder] Не найден префаб Panel_Value");

        for (int i = 0; i < 3; i++)
        {
            if (panelPrefab == null) continue;
            float x = (i - 1) * 980f;
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, canvas.transform);
            panel.name = "ValuePanel" + i;
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(880f, 840f);
            rect.anchoredPosition = new Vector2(x, -30f);

            panel.transform.Find("Label").GetComponent<TMP_Text>().text = columns[i];
            var value = panel.transform.Find("Value").GetComponent<TMP_Text>();
            var marker = panel.transform.Find("State").GetComponent<Image>();
            var display = panel.GetComponent<ValueDisplay>();
            display.Configure(value, marker, outcomes);
        }

        var instance = SaveScreenPrefab(canvas.gameObject, "Screen_Indicator");
        refs.Effort = instance.transform.Find("ValuePanel0/Value").GetComponent<TMP_Text>();
        refs.Path = instance.transform.Find("ValuePanel1/Value").GetComponent<TMP_Text>();
        refs.Speed = instance.transform.Find("ValuePanel2/Value").GetComponent<TMP_Text>();
        refs.EffortState = instance.transform.Find("ValuePanel0").GetComponent<ValueDisplay>();
        refs.PathState = instance.transform.Find("ValuePanel1").GetComponent<ValueDisplay>();
        refs.SpeedState = instance.transform.Find("ValuePanel2").GetComponent<ValueDisplay>();
    }

    private static void CreateJournal(Transform root, JournalService journal)
    {
        var frame = BuilderPaths.Cube("Frame_screen_journal", root, new Vector3(-4.9f, 2.1f, 0.6f),
            new Vector3(0.08f, 1.7f, 2.7f), _materials.Metal);
        var frameHighlight = frame.AddComponent<HighlightTarget>();
        frameHighlight.Configure("hl_journal", _materials.Highlight);

        var canvas = BuilderPaths.CreateCanvas("screen_journal", root, new Vector2(2600f, 1600f), 0.001f);
        canvas.transform.SetPositionAndRotation(new Vector3(-4.84f, 2.1f, 0.6f), Quaternion.Euler(0f, -90f, 0f));
        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(2600f, 1600f), Vector2.zero,
            new Color(0.02f, 0.04f, 0.055f, 0.98f));
        BuilderPaths.CreateText(canvas.transform, "Title", "ЖУРНАЛ НАБЛЮДЕНИЙ", new Vector2(0f, 670f),
            new Vector2(2400f, 100f), 52f, new Color(0.45f, 0.85f, 1f));

        var rows = new TMP_Text[6];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = BuilderPaths.CreateText(canvas.transform, "Row" + i, string.Empty,
                new Vector2(0f, 430f - i * 190f), new Vector2(2280f, 170f), 36f,
                new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Left);
        }

        var page = BuilderPaths.CreateText(canvas.transform, "Page", "1 / 1", new Vector2(0f, -590f),
            new Vector2(500f, 80f), 36f, new Color(0.65f, 0.7f, 0.75f));
        var prev = BuilderPaths.CreateButton(canvas.transform, "ui_journal_prev", "◀", new Vector2(-760f, -665f),
            new Vector2(220f, 100f), new Color(0.12f, 0.2f, 0.28f), 42f);
        var next = BuilderPaths.CreateButton(canvas.transform, "ui_journal_next", "▶", new Vector2(760f, -665f),
            new Vector2(220f, 100f), new Color(0.12f, 0.2f, 0.28f), 42f);
        prev.gameObject.AddComponent<UIButtonRelay>().Configure("ui_journal_prev");
        next.gameObject.AddComponent<UIButtonRelay>().Configure("ui_journal_next");

        var screen = canvas.gameObject.AddComponent<JournalScreen>();
        screen.Configure(journal, rows, page, prev, next);
        SaveScreenPrefab(canvas.gameObject, "Screen_Journal");
    }

    private static void CreateScheme(Transform root)
    {
        var frame = BuilderPaths.Cube("Frame_screen_scheme", root, new Vector3(-4.9f, 2.1f, -2.65f),
            new Vector3(0.08f, 1.5f, 2.7f), _materials.Metal);
        var highlight = frame.AddComponent<HighlightTarget>();
        highlight.Configure("hl_scheme", _materials.Highlight);

        var canvas = BuilderPaths.CreateCanvas("screen_scheme", root, new Vector2(2600f, 1400f), 0.001f);
        canvas.transform.SetPositionAndRotation(new Vector3(-4.84f, 2.1f, -2.65f), Quaternion.Euler(0f, -90f, 0f));
        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(2600f, 1400f), Vector2.zero,
            new Color(0.025f, 0.045f, 0.06f, 0.98f));
        BuilderPaths.CreateText(canvas.transform, "Title", "СХЕМА ПРИНЦИПА", new Vector2(0f, 560f),
            new Vector2(2400f, 100f), 54f, new Color(0.45f, 0.85f, 1f));
        BuilderPaths.CreateText(canvas.transform, "Formula", "F₁ · s₁ = F₂ · s₂", new Vector2(0f, 330f),
            new Vector2(2400f, 140f), 72f, new Color(1f, 0.82f, 0.35f));
        BuilderPaths.CreateText(canvas.transform, "Body",
            "Выигрыш в силе увеличивает путь.\nВыигрыш в скорости увеличивает усилие.\nБезопасность важнее скорости.",
            new Vector2(0f, -80f), new Vector2(2200f, 520f), 42f, Color.white);
        BuilderPaths.CreateText(canvas.transform, "Foot", "Проверяйте все три показателя перед запуском.",
            new Vector2(0f, -610f), new Vector2(2400f, 90f), 32f, new Color(0.65f, 0.7f, 0.75f));
    }

    private static QuestionScreen CreateQuestionScreen(Transform root, OutcomePlayer outcomes)
    {
        var canvas = BuilderPaths.CreateCanvas("screen_question", root, new Vector2(1000f, 900f), 0.001f);
        var placer = canvas.gameObject.AddComponent<ScreenPlacer>();
        var screen = canvas.gameObject.AddComponent<QuestionScreen>();
        canvas.transform.position = new Vector3(0f, 1.55f, -1.1f);

        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(1000f, 900f), Vector2.zero,
            new Color(0.015f, 0.035f, 0.055f, 0.98f));
        BuilderPaths.CreateText(canvas.transform, "Title", "ГИПОТЕЗА", new Vector2(0f, 405f),
            new Vector2(900f, 60f), 48f, new Color(1f, 0.8f, 0.3f));
        var prompt = BuilderPaths.CreateText(canvas.transform, "Prompt", string.Empty, new Vector2(0f, 310f),
            new Vector2(920f, 120f), 36f, Color.white, TextAlignmentOptions.Top);

        var optionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BuilderPaths.UIPrefabs + "/Button_Option.prefab");
        if (optionPrefab == null) Debug.LogError("[WorkshopBuilder] Не найден префаб Button_Option");

        var buttons = new Button[4];
        var labels = new TMP_Text[4];
        var backgrounds = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            if (optionPrefab == null) continue;
            string id = "ui_option_" + (char)('a' + i);
            var option = (GameObject)PrefabUtility.InstantiatePrefab(optionPrefab, canvas.transform);
            option.name = id;
            var rect = option.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(900f, 100f);
            rect.anchoredPosition = new Vector2(0f, 194f - i * 116f);

            var button = option.GetComponent<Button>();
            buttons[i] = button;
            labels[i] = option.GetComponentInChildren<TMP_Text>();
            backgrounds[i] = option.GetComponent<Image>();
            var labelRect = labels[i].rectTransform;
            labelRect.sizeDelta = new Vector2(860f, 88f);
            labels[i].fontSize = 36f;
            var relay = option.GetComponent<UIButtonRelay>();
            if (relay == null) relay = option.AddComponent<UIButtonRelay>();
            relay.Configure(id);
        }

        var feedback = BuilderPaths.CreateText(canvas.transform, "Feedback", string.Empty, new Vector2(0f, -255f),
            new Vector2(920f, 80f), 36f, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Top);
        var continueButton = BuilderPaths.CreateButton(canvas.transform, "ui_continue", "Продолжить",
            new Vector2(0f, -370f), new Vector2(400f, 100f), new Color(0.10f, 0.5f, 0.3f), 40f);
        continueButton.gameObject.SetActive(false);
        continueButton.gameObject.AddComponent<UIButtonRelay>().Configure("ui_continue");

        screen.Configure(prompt, feedback, buttons, labels, backgrounds, continueButton, outcomes);
        return SaveScreenPrefab(canvas.gameObject, "Screen_Question").GetComponent<QuestionScreen>();
    }

    private static ResultScreen CreateResultScreen(Transform root, AttemptStats stats)
    {
        var canvas = BuilderPaths.CreateCanvas("screen_result", root, new Vector2(1000f, 700f), 0.001f);
        canvas.gameObject.AddComponent<ScreenPlacer>();
        var screen = canvas.gameObject.AddComponent<ResultScreen>();
        canvas.transform.position = new Vector3(0f, 1.55f, -1.1f);

        BuilderPaths.CreatePanel(canvas.transform, "Backdrop", new Vector2(1000f, 700f), Vector2.zero,
            new Color(0.015f, 0.05f, 0.035f, 0.98f));
        var title = BuilderPaths.CreateText(canvas.transform, "Title", "Задание выполнено", new Vector2(0f, 250f),
            new Vector2(900f, 90f), 52f, new Color(0.35f, 0.95f, 0.55f));
        var subtitle = BuilderPaths.CreateText(canvas.transform, "Subtitle", string.Empty, new Vector2(0f, 110f),
            new Vector2(900f, 120f), 36f, Color.white);
        var statsText = BuilderPaths.CreateText(canvas.transform, "Stats", string.Empty, new Vector2(0f, -40f),
            new Vector2(900f, 100f), 36f, new Color(0.8f, 0.85f, 0.9f));
        var restart = BuilderPaths.CreateButton(canvas.transform, "ui_restart", "Пройти заново",
            new Vector2(0f, -240f), new Vector2(400f, 100f), new Color(0.10f, 0.35f, 0.25f), 40f);

        screen.Configure(title, subtitle, statsText, stats, canvas.GetComponent<ScreenPlacer>(), restart);
        return SaveScreenPrefab(canvas.gameObject, "Screen_Result").GetComponent<ResultScreen>();
    }

    private static GameObject InstantiateImported(GameObject asset, Transform parent, string name,
        float scaleMultiplier)
    {
        if (asset == null) return null;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        instance.name = name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        var nativeScale = instance.transform.localScale;
        instance.transform.localScale = nativeScale * scaleMultiplier;

        RemoveImportedLightsAndCameras(instance);
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(collider);

        return instance;
    }

    private static void RemoveImportedLightsAndCameras(GameObject root)
    {
        foreach (var importedLight in root.GetComponentsInChildren<Light>(true))
        {
            var additionalData = importedLight.GetComponent<UniversalAdditionalLightData>();
            if (additionalData != null) Object.DestroyImmediate(additionalData);
            Object.DestroyImmediate(importedLight);
        }

        // В manipulator.fbx есть встроенная камера. Если её не удалить, она
        // рендерит сцену из крана и перекрывает вид игрока.
        foreach (var importedCamera in root.GetComponentsInChildren<Camera>(true))
        {
            var cameraData = importedCamera.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData != null) Object.DestroyImmediate(cameraData);
            Object.DestroyImmediate(importedCamera);
        }

        foreach (var importedListener in root.GetComponentsInChildren<AudioListener>(true))
            Object.DestroyImmediate(importedListener);
    }

    private static Bounds GetImportedBounds(GameObject instance)
    {
        var bounds = new Bounds(instance.transform.position, Vector3.zero);
        bool first = true;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (first)
            {
                bounds = renderer.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }
        return bounds;
    }

    private static void CenterImported(GameObject instance, Vector3 worldCenter)
    {
        var bounds = GetImportedBounds(instance);
        instance.transform.position += worldCenter - bounds.center;
    }

    private static void AlignImportedBottom(GameObject instance, float floorY)
    {
        var bounds = GetImportedBounds(instance);
        instance.transform.position += new Vector3(-bounds.center.x, floorY - bounds.min.y, -bounds.center.z);
    }

    private static void ApplyMaterial(GameObject instance, Material material)
    {
        if (instance == null || material == null) return;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            int count = Mathf.Max(1, renderer.sharedMaterials.Length);
            var materials = new Material[count];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
        }
    }

    private static void HideImported(GameObject root, params string[] names)
    {
        foreach (var name in names)
        {
            var child = root.transform.Find(name);
            if (child == null)
            {
                Debug.LogWarning($"[WorkshopBuilder] В импортированной модели нет объекта '{name}'");
                continue;
            }
            child.gameObject.SetActive(false);
        }
    }

    private static void CreateEffects(Transform root, OutcomePlayer outcomes)
    {
        CreateEffect(root, "effect_success", new Vector3(-3.6f, 1.75f, 3.35f), new Color(0.2f, 1f, 0.4f));
        CreateEffect(root, "effect_failure", new Vector3(-2.2f, 1.75f, 3.35f), new Color(1f, 0.25f, 0.15f));
        CreateEffect(root, "effect_danger", new Vector3(-0.8f, 1.75f, 3.35f), new Color(1f, 0.6f, 0.1f));
    }

    private static void CreateEffect(Transform root, string id, Vector3 position, Color color)
    {
        var go = BuilderPaths.Sphere("Effect_" + id, root, position, new Vector3(0.22f, 0.22f, 0.22f),
            color.g > 0.7f ? _materials.Success : _materials.Danger);
        var body = go.GetComponent<MeshRenderer>();
        if (body != null) body.enabled = false;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 5f;
        light.intensity = 0f;
        light.color = color;
        var flasher = go.AddComponent<LightFlasher>();
        flasher.Configure(color, 5f, 0.8f, body);
        var effect = go.AddComponent<EffectTarget>();
        effect.Configure(id);
        UnityEventTools.AddPersistentListener(effect.onPlay, flasher.Flash);
    }
}
