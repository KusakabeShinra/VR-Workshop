using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AssistantController : MonoBehaviour
{
    [SerializeField] private LineLibrary _library;
    [SerializeField] private TMP_Text _subtitleText;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _charsPerSecond = 16f;
    [SerializeField] private float _minLineDuration = 1.5f;

    private readonly Queue<string> _queue = new();
    private Coroutine _worker;

    public bool IsSpeaking { get; private set; }
    public bool IsBusy => IsSpeaking || _worker != null;
    public LineLibrary Library => _library;

    public event Action<string> LineStarted;
    public event Action<string> LineFinished;
    public event Action QueueEmpty;

    public bool HasLine(string id) => _library != null && _library.Contains(id);

    public void Configure(LineLibrary library, TMP_Text subtitleText, AudioSource audioSource,
        Animator animator = null)
    {
        _library = library;
        _subtitleText = subtitleText;
        _audioSource = audioSource;
        _animator = animator;
    }

    /// <summary>Триггер анимации-реакции для реплики (или null, если реплика идёт под idle).</summary>
    public static string ReactionForLine(string lineId)
    {
        if (string.IsNullOrEmpty(lineId)) return null;
        if (lineId.EndsWith("_OK", StringComparison.Ordinal)) return "Yes";
        if (lineId.EndsWith("_FAIL", StringComparison.Ordinal)) return "No";
        return lineId switch
        {
            "S01_L01" => "Curious",
            "S04_L02" => "Thinking",
            "S06_END" => "Delight",
            _ => null
        };
    }

    private void PlayReaction(string lineId)
    {
        string trigger = ReactionForLine(lineId);
        if (trigger == null || _animator == null || !_animator.isActiveAndEnabled) return;
        foreach (var parameter in _animator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Trigger || parameter.name != trigger) continue;
            _animator.SetTrigger(trigger);
            return;
        }
    }

    private void ResetReactions()
    {
        if (_animator == null || !_animator.isActiveAndEnabled) return;
        foreach (var parameter in _animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                _animator.ResetTrigger(parameter.name);
        int idleHash = Animator.StringToHash("Idle");
        if (_animator.HasState(0, idleHash)) _animator.Play(idleHash, 0, 0f);
    }

    public void Say(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            Debug.LogError("[Assistant] Пустой ID реплики", this);
            return;
        }
        _queue.Enqueue(lineId);
        if (_worker == null) _worker = StartCoroutine(Run());
    }

    public void SayNow(string lineId)
    {
        ClearQueue();
        Say(lineId);
    }

    public void SayAll(IEnumerable<string> lineIds)
    {
        if (lineIds == null) return;
        foreach (var id in lineIds) Say(id);
    }

    public void ClearQueue()
    {
        _queue.Clear();
        if (_worker != null) StopCoroutine(_worker);
        _worker = null;
        if (_audioSource != null) _audioSource.Stop();
        if (_subtitleText != null) _subtitleText.text = string.Empty;
        ResetReactions();
        IsSpeaking = false;
    }

    private IEnumerator Run()
    {
        while (_queue.Count > 0)
        {
            string id = _queue.Dequeue();
            if (_library == null || !_library.TryGet(id, out LineEntry line))
            {
                Debug.LogError($"[Assistant] Реплика '{id}' не найдена", this);
                continue;
            }

            IsSpeaking = true;
            if (_subtitleText != null) _subtitleText.text = line.text;
            PlayReaction(id);
            LineStarted?.Invoke(id);

            float duration;
            bool hasVoice = line.audio != null && _audioSource != null;
            if (hasVoice)
            {
                _audioSource.loop = false;
                _audioSource.clip = line.audio;
                _audioSource.Play();
                duration = line.audio.length;
            }
            else
            {
                duration = Mathf.Max(_minLineDuration, line.text.Length / Mathf.Max(1f, _charsPerSecond));
            }

            // Текст и озвучка идут одновременно; следующая реплика не появится,
            // пока не закончится записанный голос.
            yield return new WaitForSeconds(duration);
            if (hasVoice)
            {
                float guard = 0f;
                while (_audioSource.isPlaying && guard < 0.5f)
                {
                    guard += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            IsSpeaking = false;
            LineFinished?.Invoke(id);

            if (line.pauseAfter > 0f)
                yield return new WaitForSeconds(line.pauseAfter);
        }

        if (_subtitleText != null) _subtitleText.text = string.Empty;
        _worker = null;
        QueueEmpty?.Invoke();
    }
}
