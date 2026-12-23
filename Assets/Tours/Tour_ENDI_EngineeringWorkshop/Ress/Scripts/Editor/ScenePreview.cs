using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ScenePreview
{
    private const string Output = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview.png";
    private const string BenchOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview_bench.png";
    private const string LeftOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview_left.png";
    private const string LeverOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview_lever.png";
    private const string RightOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview_right.png";
    private const string CraneOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_preview_crane.png";
    private const string UiOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_ui_preview.png";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(BuilderPaths.Scenes + "/Main_Stage5.unity", OpenSceneMode.Single);

        var root = new GameObject("PreviewCamera");
        var camera = root.AddComponent<Camera>();
        var data = root.AddComponent<UniversalAdditionalCameraData>();
        ConfigureCameraData(data);
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 70f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 100f;

        Debug.Log($"[Preview] pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name}, " +
                  $"lightCount={Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}");
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light != null && light.type == LightType.Directional)
                Debug.Log($"[Preview] directional '{light.name}' intensity={light.intensity} dir={light.transform.forward}");

        foreach (var question in Object.FindObjectsByType<QuestionScreen>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
            if (question.TryGetComponent<Canvas>(out var canvas)) canvas.enabled = false;
        foreach (var result in Object.FindObjectsByType<ResultScreen>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
            if (result.TryGetComponent<Canvas>(out var canvas)) canvas.enabled = false;

        RenderTo(camera, new Vector3(0f, 1.65f, -1.5f), Quaternion.Euler(0f, 0f, 0f), Output);
        RenderTo(camera, new Vector3(-2.1f, 1.62f, 0.7f), Quaternion.Euler(-4f, 0f, 0f), BenchOutput);
        RenderTo(camera, new Vector3(-3.5f, 1.55f, 1.95f),
            Quaternion.LookRotation(new Vector3(-3.5f, 1.25f, 3.3f) - new Vector3(-3.5f, 1.55f, 1.95f)), LeverOutput);
        RenderTo(camera, new Vector3(0f, 1.65f, -1.0f), Quaternion.Euler(0f, -90f, 0f), LeftOutput);
        RenderTo(camera, new Vector3(0f, 1.65f, -1.0f), Quaternion.Euler(0f, 90f, 0f), RightOutput);
        RenderTo(camera, new Vector3(0f, 1.65f, -1.0f), Quaternion.Euler(0f, 48f, 0f), CraneOutput);

        Object.DestroyImmediate(root);
        Debug.Log($"[Preview] Сохранён {Output}");
        Debug.Log($"[Preview] Сохранён {BenchOutput}");
        Debug.Log($"[Preview] Сохранён {LeverOutput}");
        Debug.Log($"[Preview] Сохранён {LeftOutput}");
        Debug.Log($"[Preview] Сохранён {RightOutput}");
        Debug.Log($"[Preview] Сохранён {CraneOutput}");
    }

    /// <summary>
    /// Контрольные кадры рендерятся с теми же настройками, что и камера игрока:
    /// HDR-постобработка (ACES/Bloom/цветокоррекция), SMAA High и MSAA 4x.
    /// </summary>
    private static void ConfigureCameraData(UniversalAdditionalCameraData data)
    {
        data.renderShadows = true;
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.dithering = true;
        data.stopNaN = true;
        data.volumeLayerMask = ~0;
    }

    private static RenderTexture CreateTarget()
    {
        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        target.Create();
        return target;
    }

    private static void RenderTo(Camera camera, Vector3 position, Quaternion rotation, string path)
    {
        camera.transform.SetPositionAndRotation(position, rotation);
        var asset = CreateTarget();
        camera.targetTexture = asset;

        // Первый кадр в batchmode может быть с неинициализированной ambient-пробой.
        camera.Render();
        camera.Render();

        RenderTexture.active = asset;
        var texture = new Texture2D(asset.width, asset.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, asset.width, asset.height), 0, 0);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());

        RenderTexture.active = null;
        camera.targetTexture = null;
        asset.Release();
        Object.DestroyImmediate(asset);
        Object.DestroyImmediate(texture);
    }

    public static void CaptureUi()
    {
        EditorSceneManager.OpenScene(BuilderPaths.Scenes + "/Main_Stage5.unity", OpenSceneMode.Single);

        var question = Object.FindFirstObjectByType<QuestionScreen>(FindObjectsInactive.Include);
        if (question == null)
        {
            Debug.LogError("[Preview] Не найден QuestionScreen");
            return;
        }

        var group = question.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        question.transform.SetPositionAndRotation(new Vector3(0f, 1.55f, 2.5f), Quaternion.identity);
        SetText(question.transform, "Prompt",
            "Какое сочетание механизмов позволит поднять тяжёлый груз с приемлемым усилием, " +
            "не создавая опасного ускорения?");
        SetText(question.transform, "Feedback",
            "Верно. Усилие уменьшается, а путь остаётся в допустимых пределах.");

        string[] ids = { "ui_option_a", "ui_option_b", "ui_option_c", "ui_option_d" };
        string[] letters = { "А", "Б", "В", "Г" };
        string[] options =
        {
            "Рычаг с опорой ближе к грузу и блок с двумя несущими участками",
            "Только рычаг с опорой дальше от груза",
            "Только пара шестерён с большой ведущей шестернёй",
            ""
        };
        for (int i = 0; i < ids.Length; i++)
        {
            var option = question.transform.Find(ids[i]);
            if (option == null) continue;
            bool used = i < 3;
            option.gameObject.SetActive(used);
            if (used) SetText(option, "Label", $"{letters[i]}) {options[i]}");
        }

        var continueButton = question.transform.Find("ui_continue");
        if (continueButton != null) continueButton.gameObject.SetActive(true);

        var questionCanvas = question.GetComponent<Canvas>();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            canvas.enabled = canvas == questionCanvas;

        var root = new GameObject("PreviewUiCamera");
        var camera = root.AddComponent<Camera>();
        var data = root.AddComponent<UniversalAdditionalCameraData>();
        ConfigureCameraData(data);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 100f;
        root.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 1f), Quaternion.identity);

        var asset = CreateTarget();
        camera.targetTexture = asset;
        // Первый кадр после открытия сцены в batchmode может прийти с неинициализированной
        // ambient-пробой и красным оттенком. Второй кадр стабилен.
        camera.Render();
        camera.Render();

        RenderTexture.active = asset;
        var texture = new Texture2D(asset.width, asset.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, asset.width, asset.height), 0, 0);
        texture.Apply();
        File.WriteAllBytes(UiOutput, texture.EncodeToPNG());

        RenderTexture.active = null;
        camera.targetTexture = null;
        Object.DestroyImmediate(root);
        asset.Release();
        Object.DestroyImmediate(asset);
        Object.DestroyImmediate(texture);
        Debug.Log($"[Preview] Сохранён {UiOutput}");
    }

    private static void SetText(Transform root, string childName, string text)
    {
        var child = root.Find(childName);
        if (child == null) return;
        var label = child.GetComponent<TMP_Text>();
        if (label != null) label.text = text;
    }
}
