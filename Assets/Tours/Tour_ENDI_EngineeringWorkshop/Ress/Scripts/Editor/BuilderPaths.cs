using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

public static class BuilderPaths
{
    public const string Root = "Assets/Tours/Tour_ENDI_EngineeringWorkshop";
    public const string Ress = Root + "/Ress";
    public const string Scripts = Ress + "/Scripts";
    public const string Data = Ress + "/Data";
    public const string Prefabs = Ress + "/Prefabs";
    public const string UIPrefabs = Prefabs + "/UI";
    public const string Scenes = Ress + "/Scenes";
    public const string Art = Ress + "/Art";
    public const string Materials = Ress + "/Materials Library";
    public const string ExternalAssets = Ress + "/External Assets";
    public const string ImportedWorkshop = ExternalAssets + "/Workshop1";
    public const string Fonts = Art + "/Fonts";
    public const string Samples = "Assets/Samples/XR Interaction Toolkit/3.7.0";

    private static TMP_FontAsset _font;
    private static TMP_FontAsset _titleFont;

    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null)
            {
                _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "/FA_UI.asset");
                if (_font == null) _font = TMP_Settings.defaultFontAsset;
            }
            return _font;
        }
    }

    public static TMP_FontAsset TitleFont
    {
        get
        {
            if (_titleFont == null)
            {
                _titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "/FA_Title.asset");
                if (_titleFont == null) _titleFont = Font;
            }
            return _titleFont;
        }
    }

    public static void EnsureFonts()
    {
        GetOrCreateFontAsset(Fonts + "/F_UI.ttf", "FA_UI");
        GetOrCreateFontAsset(Fonts + "/F_Title.ttf", "FA_Title");
        _font = null;
        _titleFont = null;
    }

    public static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    public static void EnsureAllFolders()
    {
        EnsureFolder(Scripts);
        EnsureFolder(Data + "/Lines");
        EnsureFolder(Data + "/Stages");
        EnsureFolder(Data + "/Parts");
        EnsureFolder(Data + "/Tasks");
        EnsureFolder(Data + "/Rules");
        EnsureFolder(Data + "/Questions");
        EnsureFolder(Data + "/Results");
        EnsureFolder(Prefabs + "/Assistant");
        EnsureFolder(Prefabs + "/Interactables");
        EnsureFolder(UIPrefabs);
        EnsureFolder(Scenes);
        EnsureFolder(Art + "/Models");
        EnsureFolder(Art + "/Models/Assistant");
        EnsureFolder(Art + "/Models/Assistant/Animations");
        EnsureFolder(Art + "/Shaders");
        EnsureFolder(Art + "/Textures");
        EnsureFolder(Art + "/Textures/Assistant");
        EnsureFolder(Scripts + "/Audio");
        EnsureFolder(Materials);
        EnsureFolder(ExternalAssets);
        EnsureFolder(Fonts);
        EnsureFolder(Ress + "/Video");
        EnsureFolder(Ress + "/Audio/Music");
        EnsureFolder(Ress + "/Audio/SFX");
        EnsureFolder(Ress + "/Audio/Voices");
    }

    public static Material GetOrCreateMaterial(string fileName, Color color, float metallic = 0f,
        float smoothness = 0.35f, Color? emission = null)
    {
        string path = Materials + "/" + fileName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = fileName };
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);

        if (emission.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission.Value);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    public static Material GetOrCreateTexturedMaterial(string fileName, string texturePath, Color tint,
        float metallic = 0f, float smoothness = 0.35f, float tiling = 1f, string normalPath = null)
    {
        string path = Materials + "/" + fileName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = fileName };
            AssetDatabase.CreateAsset(material, path);
        }

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null)
            Debug.LogWarning($"[Builder] Не найдена текстура {texturePath} для материала {fileName}");

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);

        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseMap"))
                material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            if (material.HasProperty("_MainTex"))
                material.SetTextureScale("_MainTex", new Vector2(tiling, tiling));
        }

        if (!string.IsNullOrEmpty(normalPath))
        {
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
            else if (normal == null)
            {
                Debug.LogWarning($"[Builder] Не найдена normal-карта {normalPath} для материала {fileName}");
            }
        }
        else if (material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", null);
            material.DisableKeyword("_NORMALMAP");
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    public static TMP_FontAsset GetOrCreateFontAsset(string fontPath, string assetName)
    {
        string assetPath = Fonts + "/" + assetName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
        {
            Debug.LogWarning($"[Builder] Не найден шрифт {fontPath}");
            return TMP_Settings.defaultFontAsset;
        }

        var fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null)
        {
            Debug.LogError($"[Builder] Не удалось создать TMP Font Asset из {fontPath}");
            return TMP_Settings.defaultFontAsset;
        }

        fontAsset.name = assetName;
        AssetDatabase.CreateAsset(fontAsset, assetPath);

        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
    }

    public static GameObject CreateRoot(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
        Vector3 localScale, Material material, Quaternion? localRotation = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        if (localRotation.HasValue) go.transform.localRotation = localRotation.Value;

        var collider = go.GetComponent<Collider>();
        if (!keepCollider && collider != null) Object.DestroyImmediate(collider);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return go;
    }

    public static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        Quaternion? rotation = null) => Primitive(PrimitiveType.Cube, name, parent, position, scale, material, rotation);

    public static GameObject Cylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        Quaternion? rotation = null) => Primitive(PrimitiveType.Cylinder, name, parent, position, scale, material, rotation);

    public static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        => Primitive(PrimitiveType.Sphere, name, parent, position, scale, material);

    public static Canvas CreateCanvas(string name, Transform parent, Vector2 size, float scale = 0.001f,
        bool withGroup = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        if (withGroup) go.AddComponent<CanvasGroup>();
        go.AddComponent<TrackedDeviceGraphicRaycaster>();
        go.AddComponent<GraphicRaycaster>();
        go.transform.SetParent(parent, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * scale;

        return canvas;
    }

    public static Image CreatePanel(Transform parent, string name, Vector2 size, Vector2 position, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string name, string text, Vector2 position,
        Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = Font;
        label.fontSize = fontSize;
        label.color = color;
        label.text = text;
        label.alignment = alignment;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(Transform parent, string name, string text, Vector2 position, Vector2 size,
        Color color, float fontSize = 32f, Color? textColor = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        var image = go.GetComponent<Image>();
        image.color = color;

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;

        var label = CreateText(go.transform, "Label", text, Vector2.zero, size - new Vector2(20f, 10f),
            fontSize, textColor ?? Color.white);
        label.raycastTarget = false;

        return button;
    }

    public static HighlightTarget AddHighlight(GameObject root, string id, Material outlineMaterial,
        GameObject outlineObject = null)
    {
        var highlight = root.AddComponent<HighlightTarget>();
        highlight.Configure(id, outlineMaterial, outlineObject);
        return highlight;
    }

    public static void SetLayerRecursively(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    public static GameObject CreatePrefab(GameObject root, string path, bool connect = false)
    {
        EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
        if (connect)
            return PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.AutomatedAction);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
