using System.Collections;
using UnityEngine;

/// <summary>
/// Раскручивает шестерни и вал лебёдки на время испытания.
/// Интенсивность зависит от исхода: перегруз едва двигает механизм,
/// слишком быстрый подъём раскручивает его сильнее.
/// </summary>
public class MechanismAnimator : MonoBehaviour
{
    [SerializeField] private GearSpinner[] _spinners = new GearSpinner[0];
    [SerializeField] private float _maxDegreesPerSecond = 260f;
    [SerializeField] private float _coastSeconds = 0.45f;

    private Coroutine _worker;

    public int SpinnerCount => _spinners != null ? _spinners.Length : 0;

    public void Configure(GearSpinner[] spinners)
    {
        _spinners = spinners ?? new GearSpinner[0];
    }

    public void Play(float seconds, float intensity = 1f)
    {
        StopAllCoroutines();
        _worker = StartCoroutine(Spin(seconds, Mathf.Max(0.05f, intensity)));
    }

    public void Stop()
    {
        StopAllCoroutines();
        _worker = null;
        SetSpeed(0f);
    }

    private IEnumerator Spin(float seconds, float intensity)
    {
        SetSpeed(_maxDegreesPerSecond * intensity);
        yield return new WaitForSeconds(Mathf.Max(0.1f, seconds));

        float from = _maxDegreesPerSecond * intensity;
        for (float t = 0f; t < _coastSeconds; t += Time.deltaTime)
        {
            SetSpeed(Mathf.Lerp(from, 0f, t / _coastSeconds));
            yield return null;
        }

        SetSpeed(0f);
        _worker = null;
    }

    private void SetSpeed(float speed)
    {
        if (_spinners == null) return;
        foreach (var spinner in _spinners)
            if (spinner != null) spinner.SetSpeed(speed);
    }

    private void OnDisable() => SetSpeed(0f);
}
