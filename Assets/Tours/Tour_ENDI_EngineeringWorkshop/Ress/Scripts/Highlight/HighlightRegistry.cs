using System.Collections.Generic;
using UnityEngine;

public static class HighlightRegistry
{
    private static readonly Dictionary<string, List<HighlightTarget>> Map = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Map.Clear();

    public static void Register(HighlightTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.Id)) return;
        if (!Map.TryGetValue(target.Id, out var list))
            Map[target.Id] = list = new List<HighlightTarget>();
        if (!list.Contains(target)) list.Add(target);
    }

    public static void Unregister(HighlightTarget target)
    {
        if (target != null && !string.IsNullOrEmpty(target.Id) && Map.TryGetValue(target.Id, out var list))
            list.Remove(target);
    }

    public static void Set(string id, bool on)
    {
        if (Map.TryGetValue(id, out var list))
        {
            foreach (var target in list)
                if (target != null) target.SetHighlight(on);
        }
        else if (on)
        {
            Debug.LogWarning($"[Highlight] Нет активного объекта с ID '{id}'");
        }
    }

    public static void ClearAll()
    {
        foreach (var list in Map.Values)
            foreach (var target in list)
                if (target != null) target.SetHighlight(false);
    }
}
