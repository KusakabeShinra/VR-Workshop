using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ImportedAssetInspector
{
    private const string Base = "Assets/Tours/Tour_ENDI_EngineeringWorkshop/Ress/External Assets/Workshop1";

    [MenuItem("Tools/VR Workshop/Inspect Imported Assets")]
    public static void Dump()
    {
        DumpScene(Base + "/OriginalSampleScene.unity");
        DumpModel(Base + "/Workshop/workshop.fbx");
        DumpModel(Base + "/Workshop/source/workplace1.0.fbx");
        DumpModel(Base + "/Workshop/source/Mech10_4.fbx");
        DumpModel(Base + "/Lever/lever.fbx");
        DumpModel(Base + "/WoodBox/woodbox.fbx");
        DumpModel(Base + "/Manipulator/manipulator.fbx");
        DumpModel(Base + "/Rope/source/Real Rope.fbx");
        DumpTextures();
    }

    private static void DumpScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        Debug.Log($"[Inspect] SCENE {path}: roots={roots.Length}");
        foreach (var root in roots)
        {
            var rs = root.GetComponentsInChildren<Renderer>(true);
            var rb = new Bounds();
            bool rf = true;
            foreach (var r in rs) { if (rf) { rb = r.bounds; rf = false; } else rb.Encapsulate(r.bounds); }
            Debug.Log($"[Inspect] root '{root.name}' active={root.activeSelf} children={root.transform.childCount} " +
                      $"pos={root.transform.position} scale={root.transform.localScale} " +
                      $"bounds={(rf ? Vector3.zero : rb.center + "/" + rb.size)} renderers={(rf ? 0 : rs.Length)}");
        }

        var renderers = roots.SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).ToArray();
        Debug.Log($"[Inspect] renderers={renderers.Length}");
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in renderers)
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!first) Debug.Log($"[Inspect] scene bounds center={bounds.center} size={bounds.size}");

        var mats = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
        Debug.Log($"[Inspect] unique materials={mats.Length}");
        foreach (var m in mats.Take(80))
            Debug.Log($"[Inspect] mat '{m.name}' shader='{(m.shader != null ? m.shader.name : "null")}' " +
                      $"mainTex='{(m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name : "-")}' " +
                      $"baseMap='{(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-")}'");
    }

    private static void DumpModel(string path)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null) { Debug.LogError($"[Inspect] model not found {path}"); return; }

        var instance = (GameObject)Object.Instantiate(model);
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in renderers)
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        Debug.Log($"[Inspect] MODEL {path}: renderers={renderers.Length} boundsCenter={(first ? Vector3.zero : bounds.center)} " +
                  $"size={(first ? Vector3.zero : bounds.size)} rootPos={instance.transform.position} rootScale={instance.transform.localScale}");
        foreach (var l in instance.GetComponentsInChildren<Light>(true))
            Debug.Log($"[Inspect]   light '{l.name}' type={l.type} intensity={l.intensity} range={l.range} color={l.color} " +
                      $"shadows={l.shadows} enabled={l.enabled}");
        foreach (Transform child in instance.transform)
            Debug.Log($"[Inspect]   child '{child.name}' pos={child.localPosition} scale={child.localScale} " +
                      $"children={child.childCount}");
        foreach (var r in renderers.Take(40))
            Debug.Log($"[Inspect]   mesh '{r.name}' mats={string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null"))}");
        Object.DestroyImmediate(instance);

        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var materials = assets.OfType<Material>().ToArray();
        Debug.Log($"[Inspect]   embedded materials={materials.Length}");
        foreach (var m in materials)
            Debug.Log($"[Inspect]   mat '{m.name}' shader='{(m.shader != null ? m.shader.name : "null")}' " +
                      $"mainTex='{(m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name : "-")}' " +
                      $"baseMap='{(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-")}' " +
                      $"baseColor='{(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")}' " +
                      $"emission='{(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "-")}' " +
                      $"emissive='{(m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null ? m.GetTexture("_EmissionMap").name : "-")}' " +
                      $"metallic={(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1f):F2} " +
                      $"smooth={(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1f):F2}");
    }

    [MenuItem("Tools/VR Workshop/Inspect Workshop In Play Area")]
    public static void DumpWorkshopPlayArea()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Workshop/workshop.fbx");
        if (model == null) { Debug.LogError("[Inspect] workshop model missing"); return; }

        var instance = (GameObject)Object.Instantiate(model);
        instance.transform.position = new Vector3(2.476f, 1.221f, 2.66f);
        instance.transform.localScale = Vector3.one * 0.2f;

        foreach (Transform child in instance.transform)
        {
            var renderers = child.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in renderers)
            {
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }
            Debug.Log($"[Inspect] TOP '{child.name}' center={bounds.center} size={bounds.size} " +
                      $"minY={bounds.min.y:F2} maxY={bounds.max.y:F2} renderers={renderers.Length}");
        }

        Object.DestroyImmediate(instance);
    }

    private static string GetPath(Transform t, Transform root)
    {
        var parts = new List<string>();
        for (var current = t; current != null && current != root; current = current.parent)
            parts.Insert(0, current.name);
        return string.Join("/", parts);
    }

    private static void DumpTextures()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Base });
        Debug.Log($"[Inspect] textures={guids.Length}");
        foreach (var guid in guids.Take(40))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
                Debug.Log($"[Inspect]   tex '{texture.name}' {texture.width}x{texture.height} {path}");
        }
    }
}
