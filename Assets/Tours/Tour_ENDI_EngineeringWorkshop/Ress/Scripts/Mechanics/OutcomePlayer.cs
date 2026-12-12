using System;
using UnityEngine;

public class OutcomePlayer : MonoBehaviour
{
    [SerializeField] private StageManager _stages;
    [SerializeField] private AssistantController _assistant;
    [SerializeField] private JournalService _journal;
    [SerializeField] private AttemptStats _stats;

    public event Action<Outcome> Played;

    public void Configure(StageManager stages, AssistantController assistant, JournalService journal, AttemptStats stats)
    {
        _stages = stages;
        _assistant = assistant;
        _journal = journal;
        _stats = stats;
    }

    public void Play(Outcome outcome)
    {
        if (outcome == null || outcome.IsEmpty) return;

        string stageId = _stages != null && _stages.Current != null ? _stages.Current.stageId : "-";
        _stats?.Record(stageId, outcome.kind);

        if (!string.IsNullOrEmpty(outcome.lineId) && _assistant != null)
            _assistant.SayNow(outcome.lineId);

        if (!string.IsNullOrEmpty(outcome.effectId))
            EffectRegistry.Play(outcome.effectId);

        if (!string.IsNullOrEmpty(outcome.journalText) && _journal != null)
            _journal.Add(stageId, outcome.journalText);

        Played?.Invoke(outcome);
    }
}
