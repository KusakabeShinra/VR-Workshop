using UnityEngine.UI;
using UnityEngine;

[RequireComponent(typeof(Button))]
public class UIButtonRelay : MonoBehaviour
{
    [SerializeField] private string _objectId;
    [SerializeField] private bool _onlyOnce;

    private Button _button;
    private bool _raised;

    public void Configure(string objectId, bool onlyOnce = false)
    {
        _objectId = objectId;
        _onlyOnce = onlyOnce;
    }

    private void Awake() => _button = GetComponent<Button>();

    private void OnEnable()
    {
        if (_button == null) _button = GetComponent<Button>();
        if (_button != null) _button.onClick.AddListener(OnClicked);
    }

    private void OnDisable()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClicked);
    }

    private void OnClicked()
    {
        if (_onlyOnce && _raised) return;
        _raised = true;
        InteractionBus.Raise(new InteractionEvent(InteractionKind.Pressed, _objectId));
    }
}
