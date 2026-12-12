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
    private const string UiOutput = @"C:\Users\kusakabe\AppData\Local\Temp\opencode\workshop_ui_preview.png";

    public static void Capture()
    {
        EditorSceneManager.OpenScene(BuilderPaths.Scenes + "/Main_Stage5.unity", OpenSceneMode.Single);

        var root = new GameObject("PreviewCamera");
        var camera = root.AddComponent<Camera>();
        var data = root.AddComponent<UniversalAdditionalCameraData>();
        data.renderShadows = true;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 70f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 100f;
        root.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, 1.1f), Quaternion.Euler(0f, 0f, 0f));

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.35f);

        var asset = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = asset;

        Debug.Log($"[Preview] pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name}, " +
                  $"lightCount={Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}");
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light != null && light.type == LightType.Directional)
                Debug.Log($"[Preview] directional '{light.name}' intensity={light.intensity} dir={light.transform.forward}");

        // Первый кадр в batchmode может быть с неинициализированной ambient-пробой.
        camera.Render();
        camera.Render();

        RenderTexture.active = asset;
        var texture = new Texture2D(asset.width, asset.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, asset.width, asset.height), 0, 0);
        texture.Apply();
        File.WriteAllBytes(Output, texture.EncodeToPNG());

        RenderTexture.active = null;
        camera.targetTexture = null;
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(asset);
        Object.DestroyImmediate(texture);
        Debug.Log($"[Preview] Сохранён {Output}");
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
        data.renderShadows = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 100f;
        root.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 1f), Quaternion.identity);

        var asset = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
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
