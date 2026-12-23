using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Подсказка места установки механизма: пока игрок удерживает Grip (G; в XR Device Simulator
/// и на ПК — клавиша G), вокруг подходящего свободного гнезда для взятого в руку или
/// наведённого лучом механизма появляется поле-окантовка с подписью.
/// Взаимодействия (взять/нажать) выполняются курком — Trigger (в симуляторе это ЛКМ).
/// </summary>
public class PlacementFieldController : MonoBehaviour
{
    [SerializeField] private FilteredSocket[] _sockets = Array.Empty<FilteredSocket>();
    [SerializeField] private float _desktopRayDistance = 6f;
    [SerializeField] private Camera _camera;

    private InputAction _gripAction;
    private XRBaseInteractor[] _interactors = Array.Empty<XRBaseInteractor>();
    private bool _hintsVisible;
    private bool _gripHeld;

    public bool HintsVisible => _hintsVisible;

    public void Configure(FilteredSocket[] sockets, Camera camera = null)
    {
        _sockets = sockets ?? Array.Empty<FilteredSocket>();
        _camera = camera;
    }

    private void Awake()
    {
        if (_camera == null) _camera = Camera.main;

        // Grip больше не участвует во взаимодействии: это отдельная кнопка-подсказка.
        _gripAction = new InputAction("PlacementFieldGrip", InputActionType.Button);
        _gripAction.AddBinding("<XRController>{LeftHand}/{GripButton}");
        _gripAction.AddBinding("<XRController>{RightHand}/{GripButton}");
        _gripAction.AddBinding("<Keyboard>/g");
    }

    private void OnEnable()
    {
        _gripAction?.Enable();
        RefreshInteractors();
    }

    private void OnDisable()
    {
        _gripAction?.Disable();
        _gripHeld = false;
        ShowFor(null, false);
    }

    private void OnDestroy()
    {
        _gripAction?.Disable();
        _gripAction?.Dispose();
        _gripAction = null;
    }

    private void RefreshInteractors()
    {
        _interactors = FindObjectsByType<XRBaseInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (_gripAction == null) return;

        if (!_gripAction.IsPressed())
        {
            _gripHeld = false;
            if (_hintsVisible) ShowFor(null, false);
            return;
        }

        // Список активных интеракторов обновляем один раз на нажатие Grip, а не каждый кадр.
        if (!_gripHeld)
        {
            _gripHeld = true;
            RefreshInteractors();
        }

        var candidate = FindCandidate();
        ShowFor(candidate, candidate != null);
    }

    private IXRInteractable FindCandidate()
    {
        // VR: что игрок держит или на что наводит луч контроллера.
        IXRInteractable hovered = null;
        for (int i = 0; i < _interactors.Length; i++)
        {
            var interactor = _interactors[i];
            if (interactor == null || !interactor.isActiveAndEnabled || interactor is XRSocketInteractor) continue;

            if (interactor.hasSelection)
            {
                var selected = interactor.firstInteractableSelected;
                if (IsMechanism(selected)) return selected;
            }

            if (hovered == null && interactor.hasHover)
            {
                var list = interactor.interactablesHovered;
                for (int j = 0; j < list.Count; j++)
                {
                    if (!IsMechanism(list[j])) continue;
                    hovered = list[j];
                    break;
                }
            }
        }
        if (hovered != null) return hovered;

        // ПК/симулятор без выбранного предмета: механизм под курсором мыши.
        var mouse = Mouse.current;
        if (mouse == null) return null;
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return null;

        var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out var hit, _desktopRayDistance, ~0, QueryTriggerInteraction.Collide))
            return null;
        if (hit.collider.GetComponentInParent<XRSocketInteractor>() != null) return null;

        var grab = hit.collider.GetComponentInParent<XRGrabInteractable>();
        return grab != null && IsMechanism(grab) ? grab : null;
    }

    private static bool IsMechanism(IXRInteractable interactable)
    {
        var component = interactable as Component;
        var relay = component != null ? component.GetComponentInParent<InteractionRelay>() : null;
        return relay != null && relay.ObjectId.StartsWith("item_", StringComparison.Ordinal)
               && relay.ObjectId != "item_load";
    }

    private void ShowFor(IXRInteractable candidate, bool visible)
    {
        bool any = false;
        for (int i = 0; i < _sockets.Length; i++)
        {
            var socket = _sockets[i];
            if (socket == null) continue;
            bool show = visible && candidate != null && !socket.hasSelection && socket.IsItemAllowed(candidate);
            socket.SetPlacementHint(show);
            any |= show;
        }
        _hintsVisible = any;
    }
}
