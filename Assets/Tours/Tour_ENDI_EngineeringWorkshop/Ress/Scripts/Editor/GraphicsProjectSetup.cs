using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Качество графики проекта: URP (MSAA 4x, SMAA High, тени, HDR-постобработка),
/// пост-профиль VP_WorkshopPost (ACES + Bloom + цветокоррекция), QualitySettings
/// и анизотропная фильтрация/нормал-карты текстур. Вызывается из WorkshopBuilder.BuildAll;
/// повторный вызов идемпотентен.
/// </summary>
public static class GraphicsProjectSetup
{
    public const string RpAssetPath = "Assets/Settings/PC_RPAsset.asset";
    public const string RendererPath = "Assets/Settings/PC_Renderer.asset";
    public const string PostProfilePath = BuilderPaths.Data + "/Visual/VP_WorkshopPost.asset";
    private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";

    private const int TextureAnisoLevel = 8;

    [MenuItem("Tools/VR Workshop/Apply Graphics Quality")]
    public static void Apply()
    {
        ConfigureRenderPipelineAsset();
        ConfigureRenderer();
        EnsurePostProfile();
        ConfigureQualitySettings();
        ConfigureTextureImporters();
        AssetDatabase.SaveAssets();
        Debug.Log("[GraphicsProjectSetup] Графика настроена: MSAA 4x + SMAA, ACES/Bloom, тени 4096/30 м, анизотропия 8x.");
    }

    private static void ConfigureRenderPipelineAsset()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RpAssetPath);
        if (rp == null)
        {
            Debug.LogError($"[GraphicsProjectSetup] Не найден URP Asset: {RpAssetPath}");
            return;
        }

        var so = new SerializedObject(rp);
        SetInt(so, "m_MSAA", 4);
        SetFloat(so, "m_RenderScale", 1f);
        SetBool(so, "m_RequireDepthTexture", true);
        SetBool(so, "m_RequireOpaqueTexture", false);
        SetBool(so, "m_SupportsHDR", true);
        SetInt(so, "m_MainLightShadowmapResolution", 4096);
        SetFloat(so, "m_ShadowDistance", 30f);
        SetInt(so, "m_ShadowCascadeCount", 4);
        SetBool(so, "m_SoftShadowsSupported", true);
        SetInt(so, "m_SoftShadowQuality", 3);
        SetInt(so, "m_ColorGradingMode", 1);
        SetInt(so, "m_ColorGradingLutSize", 32);
        SetBool(so, "m_UseSRPBatcher", true);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
    }

    private static void ConfigureRenderer()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(RendererPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError($"[GraphicsProjectSetup] Не найден URP Renderer: {RendererPath}");
            return;
        }

        foreach (var asset in assets)
        {
            if (asset == null || asset.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
            var so = new SerializedObject(asset);
            SetFloat(so, "m_Settings.Intensity", 0.55f);
            SetFloat(so, "m_Settings.Radius", 0.45f);
            SetFloat(so, "m_Settings.DirectLightingStrength", 0.3f);
            SetInt(so, "m_Settings.BlurQuality", 0); // High (bilateral)
            SetBool(so, "m_Active", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }

    public static VolumeProfile EnsurePostProfile()
    {
        BuilderPaths.EnsureFolder(BuilderPaths.Data + "/Visual");
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "VP_WorkshopPost";
            AssetDatabase.CreateAsset(profile, PostProfilePath);
        }

        var tonemap = EnsureComponent<Tonemapping>(profile);
        tonemap.active = true;
        tonemap.mode.Override(TonemappingMode.ACES);

        var bloom = EnsureComponent<Bloom>(profile);
        bloom.active = true;
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(Color.white);
        bloom.highQualityFiltering.Override(true);
        bloom.dirtIntensity.Override(0f);

        var color = EnsureComponent<ColorAdjustments>(profile);
        color.active = true;
        color.postExposure.Override(0.4f);
        color.contrast.Override(5f);
        color.saturation.Override(8f);
        color.hueShift.Override(0f);
        color.colorFilter.Override(Color.white);

        var whiteBalance = EnsureComponent<WhiteBalance>(profile);
        whiteBalance.active = true;
        whiteBalance.temperature.Override(4f);
        whiteBalance.tint.Override(0f);

        var vignette = EnsureComponent<Vignette>(profile);
        vignette.active = true;
        vignette.intensity.Override(0.12f);
        vignette.smoothness.Override(0.35f);
        vignette.color.Override(Color.black);

        EditorUtility.SetDirty(profile);
        return profile;
    }

    private static T EnsureComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T existing) && existing != null) return existing;
        var component = profile.Add<T>(true);
        component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    private static void ConfigureQualitySettings()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[GraphicsProjectSetup] Не удалось открыть QualitySettings.asset");
            return;
        }

        var so = new SerializedObject(assets[0]);
        var levels = so.FindProperty("m_QualitySettings");
        if (levels == null || !levels.isArray) return;
        for (int i = 0; i < levels.arraySize; i++)
        {
            var item = levels.GetArrayElementAtIndex(i);
            var nameProp = item.FindPropertyRelative("name");
            if (nameProp == null || nameProp.stringValue != "PC") continue;

            var aa = item.FindPropertyRelative("antiAliasing");
            if (aa != null) aa.intValue = 4;
            var vsync = item.FindPropertyRelative("vSyncCount");
            if (vsync != null) vsync.intValue = 1;
            var aniso = item.FindPropertyRelative("anisotropicTextures");
            if (aniso != null) aniso.intValue = 2; // Force Enable
            var lod = item.FindPropertyRelative("lodBias");
            if (lod != null) lod.floatValue = 2f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConfigureTextureImporters()
    {
        foreach (var root in new[] { BuilderPaths.ImportedWorkshop, BuilderPaths.Art + "/Textures/Assistant" })
        {
            if (!AssetDatabase.IsValidFolder(root)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
                ConfigureTexture(AssetDatabase.GUIDToAssetPath(guid));
        }
    }

    private static void ConfigureTexture(string path)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;

        string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        bool isNormal = file.Contains("normal");
        bool changed = false;

        if (importer.anisoLevel != TextureAnisoLevel)
        {
            importer.anisoLevel = TextureAnisoLevel;
            changed = true;
        }
        if (importer.filterMode != FilterMode.Trilinear)
        {
            importer.filterMode = FilterMode.Trilinear;
            changed = true;
        }
        if (isNormal && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            changed = true;
        }

        if (changed) importer.SaveAndReimport();
    }

    public static List<string> GetProblems()
    {
        var problems = new List<string>();

        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RpAssetPath);
        if (rp == null)
        {
            problems.Add($"Графика: не найден URP Asset {RpAssetPath}");
        }
        else
        {
            var so = new SerializedObject(rp);
            if (GetInt(so, "m_MSAA") != 4)
                problems.Add("Графика: у URP Asset выключен MSAA 4x");
            if (Mathf.Abs(GetFloat(so, "m_RenderScale") - 1f) > 0.001f)
                problems.Add($"Графика: Render Scale {GetFloat(so, "m_RenderScale"):0.00}, ожидался 1");
            if (GetBool(so, "m_RequireOpaqueTexture"))
                problems.Add("Графика: включена лишняя Opaque Texture (лишний проход)");
            if (GetInt(so, "m_MainLightShadowmapResolution") < 4096)
                problems.Add("Графика: разрешение основной карты теней меньше 4096");
            if (GetInt(so, "m_ColorGradingMode") != 1)
                problems.Add("Графика: цветокоррекция не в HDR-режиме");
        }

        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
        if (profile == null)
        {
            problems.Add($"Графика: не найден пост-профиль {PostProfilePath}");
        }
        else
        {
            if (!profile.TryGet(out Tonemapping tonemapping) || !tonemapping.active ||
                tonemapping.mode.value != TonemappingMode.ACES)
                problems.Add("Графика: в пост-профиле не включён Tonemapping ACES");
            if (!profile.TryGet(out Bloom bloom) || !bloom.active || bloom.intensity.value < 0.1f)
                problems.Add("Графика: в пост-профиле не включён Bloom");
            if (!profile.TryGet(out ColorAdjustments color) || !color.active)
                problems.Add("Графика: в пост-профиле не включены Color Adjustments");
        }

        bool ssaoOk = false;
        var rendererAssets = AssetDatabase.LoadAllAssetsAtPath(RendererPath);
        if (rendererAssets != null)
        {
            foreach (var asset in rendererAssets)
            {
                if (asset == null || asset.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(asset);
                if (GetBool(so, "m_Active") && GetFloat(so, "m_Settings.Intensity") >= 0.5f) ssaoOk = true;
            }
        }
        if (!ssaoOk) problems.Add("Графика: SSAO выключен или слишком слабый");

        bool pcQualityOk = false;
        var qualityAssets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
        if (qualityAssets != null && qualityAssets.Length > 0)
        {
            var so = new SerializedObject(qualityAssets[0]);
            var levels = so.FindProperty("m_QualitySettings");
            if (levels != null)
            {
                for (int i = 0; i < levels.arraySize; i++)
                {
                    var item = levels.GetArrayElementAtIndex(i);
                    var nameProp = item.FindPropertyRelative("name");
                    if (nameProp == null || nameProp.stringValue != "PC") continue;
                    var aa = item.FindPropertyRelative("antiAliasing");
                    var vsync = item.FindPropertyRelative("vSyncCount");
                    var aniso = item.FindPropertyRelative("anisotropicTextures");
                    if (aa != null && aa.intValue == 4 && vsync != null && vsync.intValue == 1 &&
                        aniso != null && aniso.intValue == 2)
                        pcQualityOk = true;
                }
            }
        }
        if (!pcQualityOk)
            problems.Add("Графика: в качестве PC должны быть Anti Aliasing 4x, VSync и анизотропия Force Enable");

        // Проверка импортеров ключевых текстур.
        var wood = AssetImporter.GetAtPath(BuilderPaths.ImportedWorkshop + "/Workshop/textures/BigWoodPanel_1001_BaseColor.png") as TextureImporter;
        if (wood != null && (wood.anisoLevel < TextureAnisoLevel || wood.filterMode != FilterMode.Trilinear))
            problems.Add("Графика: у текстур не включена анизотропия 8x / Trilinear");
        var normal = AssetImporter.GetAtPath(BuilderPaths.ImportedWorkshop + "/WoodBox/texures/Material.001_normal.png") as TextureImporter;
        if (normal != null && normal.textureType != TextureImporterType.NormalMap)
            problems.Add("Графика: normal-карта WoodBox не импортирована как Normal Map");

        return problems;
    }

    private static void SetInt(SerializedObject so, string property, int value)
    {
        var p = so.FindProperty(property);
        if (p != null) p.intValue = value;
    }

    private static void SetFloat(SerializedObject so, string property, float value)
    {
        var p = so.FindProperty(property);
        if (p != null) p.floatValue = value;
    }

    private static void SetBool(SerializedObject so, string property, bool value)
    {
        var p = so.FindProperty(property);
        if (p != null) p.boolValue = value;
    }

    private static int GetInt(SerializedObject so, string property)
    {
        var p = so.FindProperty(property);
        return p != null ? p.intValue : 0;
    }

    private static float GetFloat(SerializedObject so, string property)
    {
        var p = so.FindProperty(property);
        return p != null ? p.floatValue : 0f;
    }

    private static bool GetBool(SerializedObject so, string property)
    {
        var p = so.FindProperty(property);
        return p != null && p.boolValue;
    }
}
