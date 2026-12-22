using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRBaseInteractable), typeof(Rigidbody))]
public class ReturnToHome : MonoBehaviour
{
    [SerializeField] private float _dropDepth = 0.5f;
    [SerializeField] private float _maxDistance = 8f;
    [SerializeField] private float _delay = 2f;
    [Tooltip("Плавно возвращать предмет на место после отпускания, если он не попал в гнездо.")]
    [SerializeField] private bool _returnOnRelease = true;
    [SerializeField] private float _returnOnReleaseSeconds = 0.5f;

    private XRBaseInteractable _interactable;
    private Rigidbody _rigidbody;
    private Collider[] _colliders = new Collider[0];
    private Vector3 _homePosition;
    private Quaternion _homeRotation;
    private Coroutine _returnRoutine;
    private Coroutine _pendingReturn;
    private bool _returning;
    private float _timer;

    public bool IsReturning => _returning;
    public bool ReturnOnRelease => _returnOnRelease;

    private void Awake()
    {
        _interactable = GetComponent<XRBaseInteractable>();
        _rigidbody = GetComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>(true);
        _homePosition = transform.position;
        _homeRotation = transform.rotation;

        // Детали двигаются кинематически через Transform. Интерполяция в этом
        // случае даёт визуальное отставание и дёрганье при возврате.
        if (_rigidbody != null) _rigidbody.interpolation = RigidbodyInterpolation.None;
    }

    private void OnEnable()
    {
        if (_interactable == null) _interactable = GetComponent<XRBaseInteractable>();
        if (_interactable == null) return;
        _interactable.selectEntered.AddListener(OnSelectEntered);
        _interactable.selectExited.AddListener(OnSelectExited);
    }

    private void OnDisable()
    {
        if (_interactable != null)
        {
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.selectExited.RemoveListener(OnSelectExited);
        }
        if (_pendingReturn != null) StopCoroutine(_pendingReturn);
        _pendingReturn = null;
        if (_returnRoutine != null) StopCoroutine(_returnRoutine);
        _returnRoutine = null;
        _returning = false;
        SetCollidersEnabled(true);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        // Если предмет снова взяли во время возврата — отдаём управление захвату.
        if (_pendingReturn != null)
        {
            StopCoroutine(_pendingReturn);
            _pendingReturn = null;
        }
        if (_returning && _returnRoutine != null)
        {
            StopCoroutine(_returnRoutine);
            _returnRoutine = null;
            _returning = false;
            SetCollidersEnabled(true);
        }
        _timer = 0f;
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (!_returnOnRelease || _interactable == null) return;
        // Снятие из гнезда (Eject) — не бросок: возвратом управляют механика и DesktopInteractor.
        if (args.interactorObject is XRSocketInteractor) return;
        if (!isActiveAndEnabled) return;

        if (_pendingReturn != null) StopCoroutine(_pendingReturn);
        _pendingReturn = StartCoroutine(ReturnIfNotPlaced());
    }

    private IEnumerator ReturnIfNotPlaced()
    {
        // Даём XRInteractionManager шанс передать предмет гнезду: после отпускания
        // подходящее гнездо выбирает предмет само (на следующих кадрах).
        yield return null;
        yield return null;
        _pendingReturn = null;

        if (_interactable == null || _interactable.isSelected) yield break;
        if (!isActiveAndEnabled) yield break;
        Return(_returnOnReleaseSeconds);
    }

    private void Update()
    {
        if (_returning) return;
        if (_interactable == null || _rigidbody == null) return;
        if (_interactable.isSelected)
        {
            _timer = 0f;
            return;
        }

        bool lost = transform.position.y < _homePosition.y - _dropDepth
                    || (transform.position - _homePosition).sqrMagnitude > _maxDistance * _maxDistance;
        if (!lost)
        {
            _timer = 0f;
            return;
        }

        _timer += Time.deltaTime;
        if (_timer >= _delay) Respawn();
    }

    /// <summary>Плавно убирает деталь обратно на исходное место.</summary>
    public void Return(float seconds = 0.5f)
    {
        if (!isActiveAndEnabled)
        {
            Respawn();
            return;
        }

        if (_returnRoutine != null) StopCoroutine(_returnRoutine);
        _returnRoutine = StartCoroutine(ReturnRoutine(Mathf.Max(0.01f, seconds)));
    }

    public void Respawn()
    {
        if (_pendingReturn != null) StopCoroutine(_pendingReturn);
        _pendingReturn = null;
        if (_returnRoutine != null) StopCoroutine(_returnRoutine);
        _returnRoutine = null;
        _returning = false;
        SetCollidersEnabled(true);
        TeleportHome();
    }

    private IEnumerator ReturnRoutine(float seconds)
    {
        _returning = true;
        SetCollidersEnabled(false);

        Vector3 from = transform.position;
        Quaternion fromRotation = transform.rotation;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            k = k * k * (3f - 2f * k);
            Vector3 position = Vector3.LerpUnclamped(from, _homePosition, k);
            position.y += Mathf.Sin(k * Mathf.PI) * 0.08f;
            transform.SetPositionAndRotation(position,
                Quaternion.SlerpUnclamped(fromRotation, _homeRotation, k));
            yield return null;
        }

        TeleportHome();
        SetCollidersEnabled(true);
        _returning = false;
        _returnRoutine = null;
    }

    private void TeleportHome()
    {
        _timer = 0f;
        // У деталей и груза Rigidbody кинематическое: задавать скорость кинематическому телу нельзя.
        if (_rigidbody != null && !_rigidbody.isKinematic)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }
        transform.SetPositionAndRotation(_homePosition, _homeRotation);
    }

    private void SetCollidersEnabled(bool value)
    {
        foreach (var collider in _colliders)
            if (collider != null) collider.enabled = value;
    }
}
