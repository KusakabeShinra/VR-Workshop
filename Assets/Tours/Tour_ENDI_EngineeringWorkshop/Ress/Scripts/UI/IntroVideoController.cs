using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Обучающий видеоролик, который показывается после выбора режима (VR или ПК)
/// перед стартом этапа S01. Ролик можно пропустить кнопкой; по окончании
/// сценарий запускается автоматически.
/// </summary>
public class IntroVideoController : MonoBehaviour
{
    [SerializeField] private VideoPlayer _videoPlayer;
    [SerializeField] private RawImage _videoImage;
    [SerializeField] private Button _skipButton;
    [SerializeField] private ScreenPlacer _placer;

    private Action _onFinished;
    private bool _playing;
    private float _startedAt;

    public bool IsPlaying => _playing;
    public VideoPlayer Player => _videoPlayer;

    public void Configure(VideoPlayer videoPlayer, RawImage videoImage, Button skipButton, ScreenPlacer placer)
    {
        _videoPlayer = videoPlayer;
        _videoImage = videoImage;
        _skipButton = skipButton;
        _placer = placer;
    }

    private void Awake()
    {
        if (_placer == null) _placer = GetComponent<ScreenPlacer>();
        if (_skipButton != null) _skipButton.onClick.AddListener(Skip);
        if (_videoPlayer != null)
        {
            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = false;
            _videoPlayer.loopPointReached += OnLoopPointReached;
        }
    }

    private void OnDestroy()
    {
        if (_videoPlayer != null) _videoPlayer.loopPointReached -= OnLoopPointReached;
    }

    /// <summary>Показывает экран с роликом перед игроком и запускает воспроизведение.</summary>
    public void Play(Action onFinished)
    {
        _onFinished = onFinished;
        _playing = true;
        _startedAt = Time.unscaledTime;
        gameObject.SetActive(true);
        if (_placer != null) _placer.PlaceInFrontOfPlayer();

        if (_videoPlayer == null || _videoPlayer.clip == null)
        {
            Finish();
            return;
        }

        if (_videoImage != null && _videoPlayer.targetTexture != null)
            _videoImage.texture = _videoPlayer.targetTexture;

        _videoPlayer.Stop();
        _videoPlayer.frame = 0;
        _videoPlayer.Play();
    }

    /// <summary>Кнопка «Пропустить».</summary>
    public void Skip()
    {
        if (!_playing) return;
        Finish();
    }

    private void OnLoopPointReached(VideoPlayer source) => Finish();

    private void Update()
    {
        if (!_playing || _videoPlayer == null) return;
        if (_videoPlayer.isPlaying) return;
        // Страховка, если событие окончания не пришло (например, нет видеовыхода):
        // после пары секунд без воспроизведения не держим игрока на пустом экране.
        if (_videoPlayer.time > 0.05 || Time.unscaledTime - _startedAt > 3f) Finish();
    }

    private void Finish()
    {
        if (!_playing) return;
        _playing = false;
        if (_videoPlayer != null) _videoPlayer.Stop();
        gameObject.SetActive(false);

        var callback = _onFinished;
        _onFinished = null;
        callback?.Invoke();
    }
}
