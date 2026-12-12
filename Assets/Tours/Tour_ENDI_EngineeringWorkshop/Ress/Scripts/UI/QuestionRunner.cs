using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class ScoreEvent : UnityEvent<int, int> { }

public class QuestionRunner : MonoBehaviour
{
    [SerializeField] private QuestionSet _set;
    [SerializeField] private QuestionScreen _screen;
    [SerializeField] private ScreenPlacer _placer;
    [SerializeField] private AssistantController _assistant;
    [SerializeField] private bool _allowRetry = true;
    [SerializeField] private ScoreEvent _onCompleted = new();

    private readonly List<string> _queue = new();
    private int _next;
    private int _firstTry;

    public int FirstTryCorrect => _firstTry;
    public int Total { get; private set; }
    public event Action<int, int> Completed;

    public void Configure(QuestionSet set, QuestionScreen screen, ScreenPlacer placer,
        AssistantController assistant, bool allowRetry)
    {
        _set = set;
        _screen = screen;
        _placer = placer;
        _assistant = assistant;
        _allowRetry = allowRetry;
    }

    private void OnEnable()
    {
        if (_screen != null) _screen.Finished += OnFinished;
    }

    private void OnDisable()
    {
        if (_screen != null) _screen.Finished -= OnFinished;
    }

    public void StartRun(string csv)
    {
        StopAllCoroutines();
        StartCoroutine(WaitAndStart(csv));
    }

    public void ShowPrompt(string id)
    {
        if (_set == null || _screen == null) return;
        var question = _set.Get(id);
        if (question == null)
        {
            Debug.LogError($"[QuestionRunner] Нет вопроса '{id}'", this);
            return;
        }
        if (_placer != null) _placer.PlaceInFrontOfPlayer();
        _screen.Show(question, true);
    }

    private IEnumerator WaitAndStart(string csv)
    {
        while (_assistant != null && _assistant.IsBusy) yield return null;

        _queue.Clear();
        foreach (var raw in (csv ?? string.Empty).Split(','))
        {
            var id = raw.Trim();
            if (id.Length > 0) _queue.Add(id);
        }

        _next = 0;
        _firstTry = 0;
        Total = _queue.Count;
        if (_placer != null) _placer.PlaceInFrontOfPlayer();
        ShowNext();
    }

    private void ShowNext()
    {
        if (_set == null || _screen == null) return;
        while (_next < _queue.Count)
        {
            string id = _queue[_next++];
            var question = _set.Get(id);
            if (question == null)
            {
                Debug.LogError($"[QuestionRunner] Нет вопроса '{id}'", this);
                continue;
            }
            _screen.Show(question, _allowRetry);
            return;
        }

        _screen.Hide();
        Completed?.Invoke(_firstTry, Total);
        _onCompleted.Invoke(_firstTry, Total);
    }

    private void OnFinished(QuestionData question, bool firstTry)
    {
        if (firstTry) _firstTry++;
        ShowNext();
    }

    [ContextMenu("Проверить реплики вопросов")]
    private void ValidateLines()
    {
        if (_set == null || _assistant == null) return;
        int errors = 0;
        foreach (var question in _set.All)
        {
            if (!_assistant.HasLine(question.correctLineId))
            {
                Debug.LogError($"{question.id}: нет реплики '{question.correctLineId}'", this);
                errors++;
            }
            if (!_assistant.HasLine(question.wrongLineId))
            {
                Debug.LogError($"{question.id}: нет реплики '{question.wrongLineId}'", this);
                errors++;
            }
            foreach (var option in question.options)
            {
                if (!string.IsNullOrEmpty(option.lineId) && !_assistant.HasLine(option.lineId))
                {
                    Debug.LogError($"{question.id}: нет реплики '{option.lineId}'", this);
                    errors++;
                }
            }
        }
        Debug.Log(errors == 0 ? "Реплики вопросов в порядке" : $"Найдено ошибок: {errors}", this);
    }
}
