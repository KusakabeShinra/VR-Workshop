using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRBaseInteractable))]
public class InteractionRelay : MonoBehaviour
{
    [SerializeField] private string _objectId;
    private XRBaseInteractable _interactable;
    private bool _isGrab;

    public string ObjectId => _objectId;
    public Component LastHolder { get; private set; }

    private void Awake()
    {
        _interactable = GetComponent<XRBaseInteractable>();
        _isGrab = _interactable is XRGrabInteractable;
    }

    private void OnEnable()
    {
        if (_interactable == null) _interactable = GetComponent<XRBaseInteractable>();
        if (_interactable == null) return;
        _interactable.selectEntered.AddListener(OnSelectEntered);
        _interactable.selectExited.AddListener(OnSelectExited);
        _interactable.activated.AddListener(OnActivated);
    }

    private void OnDisable()
    {
        if (_interactable == null) return;
        _interactable.selectEntered.RemoveListener(OnSelectEntered);
        _interactable.selectExited.RemoveListener(OnSelectExited);
        _interactable.activated.RemoveListener(OnActivated);
    }

    public void Configure(string objectId) => _objectId = objectId;

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        LastHolder = args.interactorObject as Component;
        Haptics.Select(LastHolder);
        Raise(_isGrab ? InteractionKind.Grabbed : InteractionKind.Pressed);
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        if (_isGrab) Raise(InteractionKind.Released);
    }

    private void OnActivated(ActivateEventArgs args)
    {
        LastHolder = args.interactorObject as Component;
        Raise(InteractionKind.Activated);
    }

    private void Raise(InteractionKind kind)
        => InteractionBus.Raise(new InteractionEvent(kind, _objectId));

    /// <summary>Событие от клика мышью в режиме ПК, когда XR-интерактор не участвует.</summary>
    public void RaiseDesktop(InteractionKind kind)
    {
        LastHolder = null;
        Raise(kind);
    }
}
