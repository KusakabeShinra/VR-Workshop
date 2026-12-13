using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ImportedPreview
{
    private const string ModelPath =
        "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1/Workshop/workshop.fbx";

    private const string OutputFolder = "C:/Users/kusakabe/AppData/Local/Temp/opencode";

    [MenuItem("Tools/VR Workshop/Preview Imported Workshop")]
    public static void Capture()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.19f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError("[ImportedPreview] model not found");
            return;
        }

        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.name = "WorkshopEnvironment";
        model.transform.position = new Vector3(2.476f, 0.03f, 2.66f);
        model.transform.rotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * 0.2f;
        foreach (var importedLight in model.GetComponentsInChildren<Light>(true))
            importedLight.enabled = false;

        var volumeGo = new GameObject("Global Volume", typeof(Volume));
        var volume = volumeGo.GetComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 0f;
        volume.weight = 1f;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");

        var lightGo = new GameObject("Directional Light", typeof(Light));
        var light = lightGo.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.55f;
        light.color = new Color(1f, 0.97f, 0.92f);
        lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);

        var cameraGo = new GameObject("Preview Camera", typeof(Camera));
        var camera = cameraGo.GetComponent<Camera>();
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.03f, 0.035f, 0.045f);

        Debug.Log($"[ImportedPreview] ambient={RenderSettings.ambientLight} skybox={RenderSettings.skybox} " +
                  $"lights={Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} " +
                  $"lightData={(camera.TryGetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(out var data) ? data.renderPostProcessing.ToString() : "none")}");

        CaptureView(camera, new Vector3(0f, 1.65f, -2.6f), new Vector3(0f, 1.35f, 3f),
            Path.Combine(OutputFolder, "imported_view_back.png"));
        CaptureView(camera, new Vector3(0f, 1.65f, -2.6f), new Vector3(0f, 1.35f, -5f),
            Path.Combine(OutputFolder, "imported_view_front.png"));
        CaptureView(camera, new Vector3(0f, 1.65f, -2.6f), new Vector3(5f, 1.35f, 0f),
            Path.Combine(OutputFolder, "imported_view_right.png"));
        CaptureView(camera, new Vector3(0f, 1.65f, -2.6f), new Vector3(-5f, 1.35f, 0f),
            Path.Combine(OutputFolder, "imported_view_left.png"));
        CaptureView(camera, new Vector3(0f, 12f, 0f), new Vector3(0f, 0f, 0f),
            Path.Combine(OutputFolder, "imported_view_top.png"), Quaternion.Euler(90f, 0f, 0f));

        Object.DestroyImmediate(cameraGo);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("[ImportedPreview] captured");
    }

    [MenuItem("Tools/VR Workshop/Preview Imported Props")]
    public static void CaptureProps()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.23f, 0.26f);
        RenderSettings.skybox = null;

        var models = new (string Name, string Path)[]
        {
            ("lever", "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1/Lever/lever.fbx"),
            ("woodbox", "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1/WoodBox/woodbox.fbx"),
            ("manipulator", "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1/Manipulator/manipulator.fbx"),
            ("rope", "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1/Rope/source/Real Rope.fbx")
        };

        foreach (var modelInfo in models)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelInfo.Path);
            if (asset == null)
            {
                Debug.LogError("[ImportedPreview] missing " + modelInfo.Path);
                continue;
            }

            var instance = (GameObject)Object.Instantiate(asset);
            instance.transform.position = Vector3.zero;
            foreach (var importedLight in instance.GetComponentsInChildren<Light>(true))
                Object.DestroyImmediate(importedLight);

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in renderers)
            {
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, bounds.min.y - 0.01f, 0f);
            ground.transform.localScale = new Vector3(10f, 0.02f, 10f);
            var groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(0.12f, 0.13f, 0.15f)
            };
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            var lightGo = new GameObject("Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.7f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

            var cameraGo = new GameObject("Camera", typeof(Camera));
            var camera = cameraGo.GetComponent<Camera>();
            camera.fieldOfView = 45f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.055f, 0.07f);
            float radius = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            float distance = Mathf.Max(1.2f, radius * 1.8f);
            var direction = new Vector3(0.9f, 0.55f, -1f).normalized;
            camera.transform.position = bounds.center + direction * distance;
            camera.transform.LookAt(bounds.center);

            var rt = new RenderTexture(800, 800, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            camera.targetTexture = rt;
            camera.Render();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(800, 800, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 800, 800), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(OutputFolder, "imported_prop_" + modelInfo.Name + ".png"),
                texture.EncodeToPNG());
            camera.targetTexture = null;

            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(ground);
            Object.DestroyImmediate(instance);
            Debug.Log($"[ImportedPreview] prop saved {modelInfo.Name} size={bounds.size}");
        }
    }

    [MenuItem("Tools/VR Workshop/Preview Scale Diagnostics")]
    public static void CaptureScaleDiagnostics()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.21f, 0.23f);
        RenderSettings.skybox = null;

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.transform.position = new Vector3(2.476f, 0.031f, 2.66f);
        model.transform.localScale = Vector3.one * 0.2f;
        foreach (var importedLight in model.GetComponentsInChildren<Light>(true))
            importedLight.enabled = false;

        foreach (var name in new[] { "Plane", "Plane.012", "Plane.013", "Plane.014", "Cube.008", "Cube.041", "Cube.112" })
        {
            var child = model.transform.Find(name);
            if (child == null) { Debug.Log($"[ScaleDiag] missing {name}"); continue; }
            var renderer = child.GetComponentInChildren<Renderer>();
            Debug.Log($"[ScaleDiag] {name} localPos={child.localPosition} worldPos={child.position} " +
                      $"bounds={(renderer != null ? renderer.bounds.min + " .. " + renderer.bounds.max : "none")}");
        }

        var human = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        human.name = "Human180";
        human.transform.position = new Vector3(-1.2f, 0.9f, -2.6f);
        human.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "GroundMinus01";
        ground.transform.position = new Vector3(0f, -0.05f, 0f);
        ground.transform.localScale = new Vector3(30f, 0.1f, 30f);
        ground.GetComponent<Renderer>().sharedMaterial =
            new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.18f, 0.19f, 0.2f) };

        var lightGo = new GameObject("Light", typeof(Light));
        var light = lightGo.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.65f;
        lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        var cameraGo = new GameObject("Camera", typeof(Camera));
        var camera = cameraGo.GetComponent<Camera>();
        camera.fieldOfView = 55f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.05f, 0.055f, 0.07f);

        CaptureView(camera, new Vector3(13f, 5f, -13f), new Vector3(0f, 1.5f, 0f),
            Path.Combine(OutputFolder, "imported_scale_outside.png"));
        CaptureView(camera, new Vector3(0f, 1.65f, -5.2f), new Vector3(0f, 1.2f, 6f),
            Path.Combine(OutputFolder, "imported_scale_eye.png"));
        CaptureView(camera, new Vector3(0f, 8f, -0.1f), new Vector3(0f, 0f, 0f),
            Path.Combine(OutputFolder, "imported_scale_top.png"), Quaternion.Euler(90f, 0f, 0f));

        Object.DestroyImmediate(cameraGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(ground);
        Object.DestroyImmediate(human);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("[ScaleDiag] captured");
    }

    private static void CaptureView(Camera camera, Vector3 position, Vector3 target, string path,
        Quaternion? rotation = null)
    {
        camera.transform.position = position;
        camera.transform.rotation = rotation ?? Quaternion.LookRotation(target - position, Vector3.up);

        const int width = 1600;
        const int height = 900;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        camera.targetTexture = rt;
        camera.Render();
        camera.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        var bytes = texture.EncodeToPNG();
        File.WriteAllBytes(path, bytes);

        camera.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(texture);
        Debug.Log("[ImportedPreview] saved " + path);
    }
}
