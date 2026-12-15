using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

public class LiftMechanic : MechanicBase
{
    [Serializable]
    public class StageSetup
    {
        public string stageId;
        public LiftTask task;
        public RuleTable rules;
    }

    [SerializeField] private RuleTable _rules;
    [SerializeField] private LiftTask _task;
    [SerializeField] private StageSetup[] _stageSetups = Array.Empty<StageSetup>();
    [SerializeField] private FilteredSocket[] _slots = new FilteredSocket[0];
    [SerializeField] private string _testButtonId = "btn_test";
    [SerializeField] private TMP_Text _effortText;
    [SerializeField] private TMP_Text _pathText;
    [SerializeField] private TMP_Text _speedText;
    [SerializeField] private LoadMover _load;
    [SerializeField] private float _resistanceInterval = 0.15f;

    private HapticImpulsePlayer[] _players = new HapticImpulsePlayer[0];
    private LiftTask _activeTask;
    private RuleTable _activeRules;
    private ToggleInteractable _testToggle;
    private bool _running;

    public LiftTask Task => ActiveTask;
    public LiftEvaluation LastEvaluation { get; private set; }

    private LiftTask ActiveTask => _activeTask != null ? _activeTask : _task;
    private RuleTable ActiveRules => _activeRules != null ? _activeRules : _rules;

    public void Configure(RuleTable rules, LiftTask task, FilteredSocket[] slots, string testButtonId,
        TMP_Text effortText, TMP_Text pathText, TMP_Text speedText, LoadMover load,
        StageSetup[] stageSetups = null)
    {
        _rules = rules;
        _task = task;
        _stageSetups = stageSetups ?? Array.Empty<StageSetup>();
        _slots = slots ?? new FilteredSocket[0];
        _testButtonId = testButtonId;
        _effortText = effortText;
        _pathText = pathText;
        _speedText = speedText;
        _load = load;
    }

    public void SetTask(LiftTask value)
    {
        _task = value;
        _activeTask = value;
        Refresh();
    }

    protected override void OnStageStarted(StageData data)
    {
        _players = FindObjectsByType<HapticImpulsePlayer>(FindObjectsSortMode.None);
        _testToggle = FindTestToggle();
        _activeTask = null;
        _activeRules = null;

        if (_stageSetups != null && data != null)
        {
            foreach (var setup in _stageSetups)
            {
                if (setup == null || setup.stageId != data.stageId) continue;
                _activeTask = setup.task;
                _activeRules = setup.rules;
                break;
            }
        }

        Refresh();
    }

    protected override void OnStageFinished(StageData data)
    {
        _activeTask = null;
        _activeRules = null;
    }

    protected override void ResetMechanic()
    {
        StopAllCoroutines();
        StopMechanisms();
        _running = false;
        ResetTestButton();
        if (_slots != null)
        {
            foreach (var slot in _slots)
            {
                if (slot == null) continue;
                var selected = slot.firstInteractableSelected as Component;
                var home = selected != null ? selected.GetComponentInParent<ReturnToHome>() : null;
                slot.Eject();
                home?.Respawn();
            }
        }
        // При переходе между этапами груз плавно возвращается на место,
        // а не телепортируется, чтобы успешный подъём не обрывался рывком.
        if (_load != null) _load.ReturnHome(1f);
        Refresh();
    }

    protected override void Handle(InteractionEvent e)
    {
        switch (e.kind)
        {
            case InteractionKind.SocketPlaced:
            case InteractionKind.SocketRemoved:
                StartCoroutine(RefreshNextFrame());
                break;
            case InteractionKind.Pressed when e.objectId == _testButtonId:
                StartTest();
                break;
        }
    }

    public void Refresh()
    {
        if (ActiveTask == null)
        {
            if (_effortText != null) _effortText.text = "— Н";
            if (_pathText != null) _pathText.text = "— м";
            if (_speedText != null) _speedText.text = "— м/с";
            return;
        }

        var evaluation = Evaluate(out _);
        LastEvaluation = evaluation;
        if (_effortText != null) _effortText.text = $"{evaluation.effort:0} Н";
        if (_pathText != null) _pathText.text = $"{evaluation.handPath:0.0} м";
        if (_speedText != null) _speedText.text = $"{evaluation.loadSpeed:0.00} м/с";
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null;
        Refresh();
    }

    private LiftEvaluation Evaluate(out string setup)
    {
        float multiplier = 1f;
        var names = new StringBuilder();
        var task = ActiveTask;
        if (task == null) throw new InvalidOperationException("LiftMechanic: не назначен LiftTask");

        if (_slots != null)
        {
            foreach (var slot in _slots)
            {
                if (slot == null || !slot.hasSelection) continue;
                var holder = (slot.firstInteractableSelected as Component)?.GetComponentInParent<PartHolder>();
                if (holder == null || holder.Part == null) continue;
                multiplier *= holder.Part.effortMultiplier;
                if (names.Length > 0) names.Append(", ");
                names.Append(holder.Part.displayName);
            }
        }

        setup = names.Length > 0 ? names.ToString() : "без механизма";
        return MechanismModel.Evaluate(multiplier, task);
    }

    private List<MechanismAnimator> CollectMechanisms()
    {
        var result = new List<MechanismAnimator>();
        if (_slots == null) return result;

        foreach (var slot in _slots)
        {
            if (slot == null || !slot.hasSelection) continue;
            var selected = slot.firstInteractableSelected as Component;
            if (selected == null) continue;
            foreach (var mechanism in selected.GetComponentsInChildren<MechanismAnimator>(true))
                if (mechanism != null && !result.Contains(mechanism)) result.Add(mechanism);
        }
        return result;
    }

    private void StopMechanisms()
    {
        foreach (var mechanism in CollectMechanisms())
            mechanism.Stop();
    }

    private void StartTest()
    {
        if (_running || ActiveTask == null || ActiveRules == null || _load == null)
        {
            if (ActiveTask == null) Debug.LogWarning("[Lift] Не назначена задача", this);
            return;
        }

        var evaluation = Evaluate(out string setup);
        string key = evaluation.result switch
        {
            LiftResult.Ok => "ok",
            LiftResult.TooHeavy => "too_heavy",
            LiftResult.TooFast => "too_fast",
            _ => "too_far"
        };

        ActiveRules.TryGet("lift", key, out var rule);
        SetTestButton(true);
        StartCoroutine(Run(evaluation, rule, setup));
    }

    private ToggleInteractable FindTestToggle()
    {
        foreach (var toggle in FindObjectsByType<ToggleInteractable>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (toggle == null) continue;
            var relay = toggle.GetComponent<InteractionRelay>();
            if (relay != null && relay.ObjectId == _testButtonId) return toggle;
        }
        return null;
    }

    private void SetTestButton(bool on)
    {
        if (_testToggle == null) _testToggle = FindTestToggle();
        if (_testToggle != null) _testToggle.Set(on);
    }

    private void ResetTestButton() => SetTestButton(false);

    private IEnumerator WaitForLoad()
    {
        while (_load != null && _load.IsMoving) yield return null;
    }

    private static IEnumerator WaitForAssistant(float maxSeconds)
    {
        var assistant = FindFirstObjectByType<AssistantController>();
        float deadline = Time.time + Mathf.Max(1f, maxSeconds);

        // Реплика ставится в очередь в том же кадре, что и исход.
        yield return null;
        while (assistant != null && assistant.IsBusy && Time.time < deadline)
            yield return null;

        yield return new WaitForSeconds(0.3f);
    }

    private IEnumerator Run(LiftEvaluation evaluation, Outcome rule, string setup)
    {
        _running = true;

        float seconds = evaluation.result == LiftResult.TooFast ? 1f : 4f;
        float fraction = evaluation.result switch
        {
            LiftResult.TooHeavy => 0.05f,
            LiftResult.TooFar => 0.7f,
            _ => 1f
        };
        float intensity = evaluation.result switch
        {
            LiftResult.TooHeavy => 0.15f,
            LiftResult.TooFast => 1.6f,
            LiftResult.TooFar => 0.7f,
            _ => 1f
        };

        _load.Run(fraction, seconds);
        var mechanisms = CollectMechanisms();
        foreach (var mechanism in mechanisms)
            if (mechanism != null) mechanism.Play(seconds, intensity);

        var task = ActiveTask;
        float amplitude = task != null ? Mathf.Clamp01(evaluation.effort / Mathf.Max(1f, task.maxEffort)) * 0.8f : 0f;
        float step = Mathf.Max(0.02f, _resistanceInterval);
        for (float t = 0f; t < seconds; t += step)
        {
            foreach (var player in _players)
                if (player != null) player.SendHapticImpulse(amplitude, step);
            yield return new WaitForSeconds(step);
        }

        if (rule != null)
        {
            outcomes.Play(new Outcome
            {
                kind = rule.kind,
                lineId = rule.lineId,
                effectId = rule.effectId,
                journalText = $"{setup}: усилие {evaluation.effort:0} Н, путь руки {evaluation.handPath:0.0} м. {rule.journalText}"
            });
        }

        yield return WaitForLoad();

        // Успешный подъём задерживается наверху, пока робот озвучивает итог.
        if (evaluation.result == LiftResult.Ok)
            yield return WaitForAssistant(15f);
        else
            yield return new WaitForSeconds(0.8f);

        _load.ReturnHome(evaluation.result == LiftResult.Ok ? 1.4f : 0.9f);
        SetTestButton(false);
        yield return WaitForLoad();

        _running = false;
    }
}
