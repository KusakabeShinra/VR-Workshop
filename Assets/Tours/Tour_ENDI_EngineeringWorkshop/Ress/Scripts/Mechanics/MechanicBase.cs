using System;
using UnityEngine;

public abstract class MechanicBase : MonoBehaviour
{
    [SerializeField] protected StageManager stages;
    [SerializeField] protected OutcomePlayer outcomes;
    [SerializeField] private string[] _activeStageIds = Array.Empty<string>();

    protected bool IsActive { get; private set; }

    protected virtual void OnEnable()
    {
        if (stages == null)
        {
            if (Application.isPlaying)
                Debug.LogError($"[Mechanic] {name}: не назначен StageManager", this);
            return;
        }
        stages.StageEntered += HandleStageEntered;
        stages.StageExited += HandleStageExited;
        stages.InteractionReceived += HandleInteraction;
    }

    public void ConfigureContext(StageManager manager, OutcomePlayer player)
    {
        stages = manager;
        outcomes = player;
    }

    protected virtual void OnDisable()
    {
        if (stages == null) return;
        stages.StageEntered -= HandleStageEntered;
        stages.StageExited -= HandleStageExited;
        stages.InteractionReceived -= HandleInteraction;
    }

    public void SetActiveStages(string[] stageIds) => _activeStageIds = stageIds ?? Array.Empty<string>();

    private void HandleStageEntered(StageData data)
    {
        IsActive = data != null && Array.IndexOf(_activeStageIds, data.stageId) >= 0;
        if (!IsActive) return;
        ResetMechanic();
        OnStageStarted(data);
    }

    private void HandleStageExited(StageData data)
    {
        if (!IsActive) return;
        IsActive = false;
        OnStageFinished(data);
    }

    private void HandleInteraction(InteractionEvent e)
    {
        if (IsActive) Handle(e);
    }

    protected abstract void Handle(InteractionEvent e);
    protected virtual void ResetMechanic() { }
    protected virtual void OnStageStarted(StageData data) { }
    protected virtual void OnStageFinished(StageData data) { }
}
