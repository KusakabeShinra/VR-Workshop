using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Выдвижной ящик верстака. Открывается нажатием в VR или кликом в режиме ПК.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class SlidingDrawer : MonoBehaviour
{
    [SerializeField] private Transform _moving;
    [SerializeField] private Vector3 _closedLocal;
    [SerializeField] private Vector3 _openLocal = new(0f, 0f, -0.32f);
    [SerializeField] private bool _startOpen;
    [SerializeField] private float _speed = 7f;

    private XRSimpleInteractable _interactable;

    public bool IsOpen { get; private set; }

    public void Configure(Transform moving, Vector3 closedLocal, Vector3 openLocal, bool startOpen,
        float speed = 7f)
    {
        _moving = moving;
        _closedLocal = closedLocal;
        _openLocal = openLocal;
        _startOpen = startOpen;
        _speed = speed;
    }

    private void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        IsOpen = _startOpen;
        if (_moving != null) _moving.localPosition = IsOpen ? _openLocal : _closedLocal;
    }

    private void OnEnable()
    {
        if (_interactable == null) _interactable = GetComponent<XRSimpleInteractable>();
        if (_interactable != null) _interactable.selectEntered.AddListener(OnSelected);
    }

    private void OnDisable()
    {
        if (_interactable != null) _interactable.selectEntered.RemoveListener(OnSelected);
    }

    private void OnSelected(SelectEnterEventArgs _) => Toggle();

    public void Toggle() => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        IsOpen = open;
    }

    private void Update()
    {
        if (_moving == null) return;
        Vector3 target = IsOpen ? _openLocal : _closedLocal;
        _moving.localPosition = Vector3.Lerp(_moving.localPosition, target,
            1f - Mathf.Exp(-_speed * Time.deltaTime));
    }
}
