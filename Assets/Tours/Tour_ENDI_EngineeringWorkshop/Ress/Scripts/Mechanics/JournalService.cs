using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct JournalEntry
{
    public readonly string stageId;
    public readonly string text;
    public readonly float time;

    public JournalEntry(string stageId, string text)
    {
        this.stageId = stageId;
        this.text = text;
        time = Time.time;
    }
}

public class JournalService : MonoBehaviour
{
    [SerializeField] private string[] _seedNotes = System.Array.Empty<string>();
    private readonly List<JournalEntry> _entries = new();

    public IReadOnlyList<JournalEntry> Entries => _entries;
    public event Action<JournalEntry> Added;

    public void ConfigureSeed(string[] notes) => _seedNotes = notes ?? System.Array.Empty<string>();

    private void Start()
    {
        foreach (var note in _seedNotes)
            AddNote(note);
    }

    public void Add(string stageId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var entry = new JournalEntry(stageId, text);
        _entries.Add(entry);
        Debug.Log($"[Journal] {stageId}: {text}", this);
        Added?.Invoke(entry);
    }

    public void AddNote(string text) => Add("-", text);

    public void Clear() => _entries.Clear();
}
