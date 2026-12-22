using System.Collections.Generic;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

/// <summary>
/// Настройка XR Plug-in Management и OpenXR для VR-режима:
/// OpenXR loader для Standalone и профили контроллеров (Oculus/Meta, Valve Index, HTC Vive,
/// HP Reverb, WMR, KHR Simple, hand tracking). Вызывается из WorkshopBuilder.BuildAll;
/// повторный вызов идемпотентен.
/// </summary>
public static class XrProjectSetup
{
    public const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";
    private const string GeneralSettingsAssetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

    // Профили взаимодействия OpenXR, которые включаются в сборке.
    public static readonly string[] ControllerProfileIds =
    {
        "com.unity.openxr.feature.input.oculustouch",
        "com.unity.openxr.feature.input.metaquestplus",
        "com.unity.openxr.feature.input.metaquestpro",
        "com.unity.openxr.feature.input.valveindex",
        "com.unity.openxr.feature.input.htcvive",
        "com.unity.openxr.feature.input.hpreverb",
        "com.unity.openxr.feature.input.microsoftmotioncontroller",
        "com.unity.openxr.feature.input.khrsimpleprofile",
        "com.unity.openxr.feature.input.dpadinteraction",
        "com.unity.openxr.feature.input.handinteraction",
        "com.unity.openxr.feature.input.handinteractionposes",
        "com.unity.openxr.feature.input.palmpose"
    };

    [MenuItem("Tools/VR Workshop/Setup XR (OpenXR)")]
    public static void Apply()
    {
        var group = BuildTargetGroup.Standalone;
        var perTarget = FindOrCreateGeneralSettings();
        if (perTarget == null)
        {
            Debug.LogError("[XrProjectSetup] Не удалось создать XRGeneralSettingsPerBuildTarget");
            return;
        }

        // Без записи в EditorBuildSettings XRGeneralSettings.Instance не найдёт настройки в Play Mode.
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);

        if (!perTarget.HasSettingsForBuildTarget(group))
            perTarget.CreateDefaultSettingsForBuildTarget(group);
        if (!perTarget.HasManagerSettingsForBuildTarget(group))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

        var general = perTarget.SettingsForBuildTarget(group);
        if (general != null)
        {
            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
        }

        var manager = perTarget.ManagerSettingsForBuildTarget(group);
        if (manager != null)
        {
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            if (!XRPackageMetadataStore.IsLoaderAssigned(OpenXRLoaderType, group))
            {
                if (!XRPackageMetadataStore.AssignLoader(manager, OpenXRLoaderType, group))
                    Debug.LogError("[XrProjectSetup] Не удалось назначить OpenXR loader для Standalone");
            }
            EditorUtility.SetDirty(manager);
        }

        SetupOpenXrFeatures(group);

        EditorUtility.SetDirty(perTarget);
        AssetDatabase.SaveAssets();
        Debug.Log("[XrProjectSetup] XR Plug-in Management и OpenXR настроены: OpenXR loader + профили контроллеров.");
    }

    private static void SetupOpenXrFeatures(BuildTargetGroup group)
    {
        FeatureHelpers.RefreshFeatures(group);
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (settings == null)
        {
            Debug.LogError("[XrProjectSetup] Не найдены настройки OpenXR для Standalone");
            return;
        }

        foreach (var id in ControllerProfileIds)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
            if (feature == null)
            {
                Debug.LogWarning($"[XrProjectSetup] Профиль OpenXR не найден: {id}");
                continue;
            }
            if (!feature.enabled) feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        EditorUtility.SetDirty(settings);
    }

    private static XRGeneralSettingsPerBuildTarget FindOrCreateGeneralSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (asset != null) return asset;
        }

        BuilderPaths.EnsureFolder("Assets/XR");
        var created = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
        AssetDatabase.CreateAsset(created, GeneralSettingsAssetPath);
        AssetDatabase.SaveAssets();
        return created;
    }

    /// <summary>Проверка настроек XR для валидатора проекта.</summary>
    public static List<string> GetProblems()
    {
        var problems = new List<string>();
        var group = BuildTargetGroup.Standalone;

        var perTarget = null as XRGeneralSettingsPerBuildTarget;
        foreach (var guid in AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget"))
        {
            perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid));
            if (perTarget != null) break;
        }
        if (perTarget == null)
        {
            problems.Add("XR: не найден XRGeneralSettingsPerBuildTarget.asset");
            return problems;
        }

        var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(group);
        if (general == null)
        {
            problems.Add("XR: XR Plug-in Management не настроен для Standalone");
            return problems;
        }
        if (!general.InitManagerOnStart)
            problems.Add("XR: Initialize XR on Startup выключен");

        var manager = general.Manager;
        if (manager == null)
        {
            problems.Add("XR: нет XRManagerSettings для Standalone");
        }
        else
        {
            if (!manager.automaticLoading) problems.Add("XR: automaticLoading выключен");
            if (!manager.automaticRunning) problems.Add("XR: automaticRunning выключен");
            if (!XRPackageMetadataStore.IsLoaderAssigned(OpenXRLoaderType, group))
                problems.Add("XR: OpenXR loader не назначен для Standalone");
        }

        foreach (var id in ControllerProfileIds)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
            if (feature == null)
                problems.Add($"OpenXR: не найден профиль взаимодействия '{id}'");
            else if (!feature.enabled)
                problems.Add($"OpenXR: профиль взаимодействия '{id}' выключен");
        }
        return problems;
    }
}
