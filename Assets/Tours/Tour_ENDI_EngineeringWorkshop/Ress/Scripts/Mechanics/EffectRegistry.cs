using System.Collections.Generic;
using UnityEngine;

public static class EffectRegistry
{
    private static readonly Dictionary<string, List<EffectTarget>> Map = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Map.Clear();

    public static void Register(EffectTarget target)
    {
        if (target == null || string.IsNullOrEmpty(target.Id)) return;
        if (!Map.TryGetValue(target.Id, out var list))
            Map[target.Id] = list = new List<EffectTarget>();
        if (!list.Contains(target)) list.Add(target);
    }

    public static void Unregister(EffectTarget target)
    {
        if (target != null && !string.IsNullOrEmpty(target.Id) && Map.TryGetValue(target.Id, out var list))
            list.Remove(target);
    }

    public static void Play(string id)
    {
        if (Map.TryGetValue(id, out var list) && list.Count > 0)
        {
            foreach (var target in list.ToArray())
                if (target != null) target.Play();
        }
        else
        {
            Debug.LogWarning($"[Effect] Нет активного эффекта '{id}'");
        }
    }
}
