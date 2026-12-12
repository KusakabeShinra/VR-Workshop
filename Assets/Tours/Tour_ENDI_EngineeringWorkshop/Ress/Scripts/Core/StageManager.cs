using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class StageManager : MonoBehaviour
{
    [Serializable]
    public class StageBinding
    {
        public StageData data;
        [Tooltip("Объекты, которые активны только на этом этапе")]
        public GameObject[] activeObjects = new GameObject[0];
        public UnityEvent onEnter = new UnityEvent();
        public UnityEvent onExit = new UnityEvent();
    }

    [SerializeField] private AssistantController _assistant;
    [SerializeField] private List<StageBinding> _stages = new();
    [SerializeField] private bool _autoStart = true;

    private bool _busy;

    public int CurrentIndex { get; private set; } = -1;
    public int StageCount => _stages.Count;
    public bool IsRunning => CurrentIndex >= 0;
    public StageData Current => CurrentIndex >= 0 && CurrentIndex < _stages.Count ? _stages[CurrentIndex].data : null;
    public AssistantController Assistant => _assistant;

    public event Action<StageData> StageEntered;
    public event Action<StageData> StageExited;
    public event Action ScenarioCompleted;
    public event Action<InteractionEvent> InteractionReceived;
    public UnityEvent onCompleted = new();

    private void Awake()
    {
        foreach (var stage in _stages)
            SetActive(stage.activeObjects, false);
    }

    private void Start()
    {
        if (_autoStart) GoTo(0);
    }

    private void OnEnable() => InteractionBus.Raised += OnInteraction;
    private void OnDisable() => InteractionBus.Raised -= OnInteraction;

    public void Next()
    {
        if (CurrentIndex + 1 < _stages.Count) GoTo(CurrentIndex + 1);
        else Complete();
    }

    public void Previous()
    {
        if (CurrentIndex > 0) GoTo(CurrentIndex - 1);
    }

    public void Restart() => GoTo(0);

    public void GoToId(string stageId)
    {
        int index = _stages.FindIndex(s => s.data != null && s.data.stageId == stageId);
        if (index < 0) Debug.LogError($"[StageManager] Этап '{stageId}' не найден", this);
        else GoTo(index);
    }

    public void GoTo(int index)
    {
        if (_busy)
        {
            Debug.LogWarning("[StageManager] Переход уже идёт, вызов проигнорирован", this);
            return;
        }
        if (index < 0 || index >= _stages.Count)
        {
            Debug.LogError($"[StageManager] Нет этапа с индексом {index}", this);
            return;
        }

        _busy = true;
        try
        {
            if (CurrentIndex >= 0) ExitStage(_stages[CurrentIndex]);
            CurrentIndex = index;
            EnterStage(_stages[index]);
        }
        finally
        {
            _busy = false;
        }
    }

    public string GetLabel(int index)
    {
        if (index < 0 || index >= _stages.Count) return "(нет этапа)";
        var data = _stages[index].data;
        return data == null ? $"{index}: (пусто)" : $"{data.stageId}: {data.title}";
    }

    public void Configure(AssistantController assistant, IEnumerable<StageBinding> stages, bool autoStart)
    {
        _assistant = assistant;
        _stages = new List<StageBinding>(stages ?? Array.Empty<StageBinding>());
        _autoStart = autoStart;
    }

    private void EnterStage(StageBinding stage)
    {
        SetActive(stage.activeObjects, true);
        HighlightRegistry.ClearAll();

        if (stage.data != null)
        {
            foreach (var id in stage.data.highlightIds)
                HighlightRegistry.Set(id, true);

            if (_assistant != null)
            {
                _assistant.ClearQueue();
                foreach (var lineId in stage.data.entryLineIds)
                    _assistant.Say(lineId);
            }
        }
        else
        {
            Debug.LogError("[StageManager] В Stage Binding не назначен StageData", this);
        }

        Debug.Log($"[StageManager] → {GetLabel(CurrentIndex)}");
        stage.onEnter?.Invoke();
        StageEntered?.Invoke(stage.data);
    }

    private void ExitStage(StageBinding stage)
    {
        stage.onExit?.Invoke();
        StageExited?.Invoke(stage.data);
        HighlightRegistry.ClearAll();
        _assistant?.ClearQueue();
        SetActive(stage.activeObjects, false);
    }

    private void Complete()
    {
        if (CurrentIndex >= 0) ExitStage(_stages[CurrentIndex]);
        CurrentIndex = -1;
        ScenarioCompleted?.Invoke();
        onCompleted.Invoke();
        Debug.Log("[StageManager] Сценарий завершён");
    }

    private void OnInteraction(InteractionEvent e)
    {
        if (CurrentIndex < 0) return;
        Debug.Log($"[StageManager] {Current?.stageId}: {e}", this);
        InteractionReceived?.Invoke(e);
    }

    private static void SetActive(GameObject[] objects, bool value)
    {
        if (objects == null) return;
        foreach (var obj in objects)
            if (obj != null) obj.SetActive(value);
    }

    [ContextMenu("Проверить данные")]
    private void ValidateData()
    {
        int errors = 0;
        foreach (var stage in _stages)
        {
            if (stage.data == null)
            {
                Debug.LogError("Пустой StageData в списке этапов", this);
                errors++;
                continue;
            }
            foreach (var id in stage.data.entryLineIds)
            {
                if (_assistant == null)
                {
                    Debug.LogError("Не назначен AssistantController", this);
                    errors++;
                    break;
                }
                if (!_assistant.HasLine(id))
                {
                    Debug.LogError($"{stage.data.stageId}: нет реплики '{id}'", this);
                    errors++;
                }
            }
        }
        Debug.Log(errors == 0 ? "Данные в порядке" : $"Найдено ошибок: {errors}", this);
    }
}
