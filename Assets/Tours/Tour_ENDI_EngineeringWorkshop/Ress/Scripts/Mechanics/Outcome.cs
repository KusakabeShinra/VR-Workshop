using System;
using UnityEngine;

public enum OutcomeKind
{
    Correct,
    Almost,
    Wrong
}

[Serializable]
public class Outcome
{
    public OutcomeKind kind;
    [Tooltip("ID реплики помощника из LineLibrary")]
    public string lineId;
    [Tooltip("ID визуального эффекта, пусто = без эффекта")]
    public string effectId;
    [TextArea(1, 3)] public string journalText;

    public bool IsEmpty =>
        string.IsNullOrEmpty(lineId) && string.IsNullOrEmpty(effectId) && string.IsNullOrEmpty(journalText);
}
