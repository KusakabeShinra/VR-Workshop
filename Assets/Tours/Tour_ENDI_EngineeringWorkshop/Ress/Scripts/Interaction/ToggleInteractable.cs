using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class ToggleInteractable : MonoBehaviour
{
    [SerializeField] private Transform _visual;
    [SerializeField] private Vector3 _offEuler;
    [SerializeField] private Vector3 _onEuler = new(-60f, 0f, 0f);
    [SerializeField] private float _speed = 8f;
    [SerializeField] private bool _startOn;
    [SerializeField] private bool _oneWay;
    [Tooltip("Если выключено, кнопкой управляет внешний скрипт, а нажатие только подсвечивает её.")]
    [SerializeField] private bool _selfToggle = true;

    public UnityEvent<bool> onChanged = new();
    public bool IsOn { get; private set; }

    private XRSimpleInteractable _interactable;

    public void Configure(Transform visual, Vector3 offEuler, Vector3 onEuler, bool startOn, bool oneWay,
        float speed = 8f, bool selfToggle = true)
    {
        _visual = visual;
        _offEuler = offEuler;
        _onEuler = onEuler;
        _startOn = startOn;
        _oneWay = oneWay;
        _speed = speed;
        _selfToggle = selfToggle;
    }

    private void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        IsOn = _startOn;
        if (_visual != null) _visual.localRotation = Quaternion.Euler(IsOn ? _onEuler : _offEuler);
    }

    private void OnEnable() => _interactable.selectEntered.AddListener(OnSelect);
    private void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelect);

    private void OnSelect(SelectEnterEventArgs _)
    {
        if (!_selfToggle) return;
        if (_oneWay && IsOn) return;
        Set(!IsOn);
    }

    public void Set(bool on)
    {
        if (on == IsOn) return;
        IsOn = on;
        onChanged?.Invoke(IsOn);
    }

    private void Update()
    {
        if (_visual == null) return;
        var target = Quaternion.Euler(IsOn ? _onEuler : _offEuler);
        _visual.localRotation = Quaternion.Slerp(_visual.localRotation, target, 1f - Mathf.Exp(-_speed * Time.deltaTime));
    }
}
