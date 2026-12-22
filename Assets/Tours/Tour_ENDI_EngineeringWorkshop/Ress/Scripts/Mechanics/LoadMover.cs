using System.Collections;
using UnityEngine;

public class LoadMover : MonoBehaviour
{
    [SerializeField] private Transform _load;
    [SerializeField] private Transform _platformPoint;

    private Vector3 _start;
    private Coroutine _worker;

    public bool IsMoving { get; private set; }

    public void Configure(Transform load, Transform platformPoint)
    {
        _load = load;
        _platformPoint = platformPoint;
        if (_load != null)
        {
            _start = _load.position;
            var body = _load.GetComponent<Rigidbody>();
            if (body != null) body.interpolation = RigidbodyInterpolation.None;
        }
    }

    private void Awake()
    {
        if (_load != null)
        {
            _start = _load.position;
            var body = _load.GetComponent<Rigidbody>();
            if (body != null) body.interpolation = RigidbodyInterpolation.None;
        }
    }

    public void ResetPosition()
    {
        StopWorker();
        IsMoving = false;
        if (_load != null)
        {
            _load.position = _start;
            var body = _load.GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }

    public void Run(float fraction, float seconds)
    {
        if (_load == null || _platformPoint == null) return;
        StopWorker();
        _worker = StartCoroutine(Move(fraction, seconds));
    }

    /// <summary>Плавно возвращает груз в исходное положение.</summary>
    public void ReturnHome(float seconds = 1f)
    {
        if (_load == null) return;
        StopWorker();
        if (seconds <= 0f || (_load.position - _start).sqrMagnitude < 0.0004f)
        {
            ReturnInstantly();
            return;
        }
        _worker = StartCoroutine(ReturnRoutine(Mathf.Max(0.01f, seconds)));
    }

    private IEnumerator Move(float fraction, float seconds)
    {
        IsMoving = true;
        Vector3 from = _load.position;
        Vector3 to = Vector3.Lerp(_start, _platformPoint.position, Mathf.Clamp01(fraction));
        if (seconds <= 0f)
        {
            _load.position = to;
            IsMoving = false;
            _worker = null;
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
        IsMoving = false;
        _worker = null;
    }

    private IEnumerator ReturnRoutine(float seconds)
    {
        IsMoving = true;
        Vector3 from = _load.position;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            k = k * k * (3f - 2f * k);
            Vector3 position = Vector3.LerpUnclamped(from, _start, k);
            position.y += Mathf.Sin(k * Mathf.PI) * 0.12f;
            _load.position = position;
            yield return null;
        }

        ReturnInstantly();
    }

    private void ReturnInstantly()
    {
        if (_load != null)
        {
            _load.position = _start;
            var body = _load.GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
        IsMoving = false;
        _worker = null;
    }

    private void StopWorker()
    {
        if (_worker != null) StopCoroutine(_worker);
        _worker = null;
        IsMoving = false;
    }
}
