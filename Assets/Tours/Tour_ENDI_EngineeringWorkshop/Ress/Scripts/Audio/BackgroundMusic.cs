using System.Collections;
using UnityEngine;

/// <summary>
/// Тихий зацикленный фон. Громкость и «приглушённость» (Low Pass) задаются в сцене.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{
    [SerializeField] private AudioSource _source;
    [SerializeField, Range(0f, 0.35f)] private float _targetVolume = 0.16f;
    [SerializeField, Min(0f)] private float _fadeInSeconds = 1.5f;

    public AudioSource Source => _source;
    public float TargetVolume => _targetVolume;

    public void Configure(AudioSource source, float targetVolume, float fadeInSeconds)
    {
        _source = source;
        _targetVolume = targetVolume;
        _fadeInSeconds = fadeInSeconds;
    }

    private void Awake()
    {
        if (_source == null) _source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (_source == null) _source = GetComponent<AudioSource>();
        if (_source == null || _source.clip == null) return;

        _source.loop = true;
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.volume = _fadeInSeconds > 0f ? 0f : _targetVolume;
        if (!_source.isPlaying) _source.Play();
        if (_fadeInSeconds > 0f) StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        float time = 0f;
        while (time < _fadeInSeconds && _source != null)
        {
            time += Time.unscaledDeltaTime;
            _source.volume = Mathf.Lerp(0f, _targetVolume, Mathf.Clamp01(time / _fadeInSeconds));
            yield return null;
        }
        if (_source != null) _source.volume = _targetVolume;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }
}
