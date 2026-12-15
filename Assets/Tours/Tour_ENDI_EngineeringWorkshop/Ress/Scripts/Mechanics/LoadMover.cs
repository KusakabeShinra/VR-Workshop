using System.Collections;
using UnityEngine;

public class LoadMover : MonoBehaviour
{
    [SerializeField] private Transform _load;
    [SerializeField] private Transform _platformPoint;

    private Vector3 _start;

    public void Configure(Transform load, Transform platformPoint)
    {
        _load = load;
        _platformPoint = platformPoint;
        if (_load != null) _start = _load.position;
    }

    private void Awake()
    {
        if (_load != null) _start = _load.position;
    }

    public void ResetPosition()
    {
        StopAllCoroutines();
        if (_load != null) _load.position = _start;
    }

    public void Run(float fraction, float seconds)
    {
        if (_load == null || _platformPoint == null) return;
        StopAllCoroutines();
        StartCoroutine(Move(fraction, seconds));
    }

    private IEnumerator Move(float fraction, float seconds)
    {
        Vector3 from = _load.position;
        Vector3 to = Vector3.Lerp(_start, _platformPoint.position, Mathf.Clamp01(fraction));
        if (seconds <= 0f)
        {
            _load.position = to;
            yield break;
        }

        // Плавный разгон и торможение плюс небольшая дуга, чтобы подъём читался как работа крана.
        float duration = Mathf.Max(0.01f, seconds);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / duration);
            k = k * k * (3f - 2f * k);
            Vector3 position = Vector3.LerpUnclamped(from, to, k);
            position.y += Mathf.Sin(k * Mathf.PI) * 0.22f;
            _load.position = position;
            yield return null;
        }
        _load.position = to;
    }
}
