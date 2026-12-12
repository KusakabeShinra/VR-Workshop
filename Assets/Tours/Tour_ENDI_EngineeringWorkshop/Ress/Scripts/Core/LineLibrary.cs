using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LineEntry
{
    public string id;
    [TextArea(2, 6)] public string text;
    public AudioClip audio;
    [Min(0f)] public float pauseAfter = 0.5f;
}

[CreateAssetMenu(menuName = "VR Scenario/Line Library", fileName = "Lines_")]
public class LineLibrary : ScriptableObject
{
    [SerializeField] private List<LineEntry> _lines = new();
    private Dictionary<string, LineEntry> _map;

    public IReadOnlyList<LineEntry> All => _lines;

    public bool Contains(string id) => TryGet(id, out _);

    public bool TryGet(string id, out LineEntry entry)
    {
        if (_map == null) Rebuild();
        return _map.TryGetValue(id ?? string.Empty, out entry);
    }

    public void SetLines(IEnumerable<LineEntry> lines)
    {
        _lines = new List<LineEntry>(lines ?? Array.Empty<LineEntry>());
        _map = null;
    }

    private void Rebuild()
    {
        _map = new Dictionary<string, LineEntry>();
        foreach (var line in _lines)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.id)) continue;
            if (!_map.TryAdd(line.id, line))
                Debug.LogError($"[Lines] Повторяющийся ID реплики '{line.id}' в {name}", this);
        }
    }

    private void OnEnable() => _map = null;
    private void OnValidate() => _map = null;
}
