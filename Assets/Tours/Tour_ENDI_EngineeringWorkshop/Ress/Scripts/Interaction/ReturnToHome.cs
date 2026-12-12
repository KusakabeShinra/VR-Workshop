using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRBaseInteractable), typeof(Rigidbody))]
public class ReturnToHome : MonoBehaviour
{
    [SerializeField] private float _dropDepth = 0.5f;
    [SerializeField] private float _maxDistance = 8f;
    [SerializeField] private float _delay = 2f;

    private XRBaseInteractable _interactable;
    private Rigidbody _rigidbody;
    private Vector3 _homePosition;
    private Quaternion _homeRotation;
    private float _timer;

    private void Awake()
    {
        _interactable = GetComponent<XRBaseInteractable>();
        _rigidbody = GetComponent<Rigidbody>();
        _homePosition = transform.position;
        _homeRotation = transform.rotation;
    }

    private void Update()
    {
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

    public void Respawn()
    {
        _timer = 0f;
        if (_rigidbody != null)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }
        transform.SetPositionAndRotation(_homePosition, _homeRotation);
    }
}
