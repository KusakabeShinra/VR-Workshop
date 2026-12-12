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

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            _load.position = Vector3.Lerp(from, to, t / seconds);
            yield return null;
        }
        _load.position = to;
    }
}
