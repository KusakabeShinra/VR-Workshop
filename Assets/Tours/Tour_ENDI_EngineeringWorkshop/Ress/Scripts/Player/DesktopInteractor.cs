using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Клики мышью по объектам мастерской в режиме ПК.
/// Деталь отправляется в подходящий слот, кнопка нажимается, ящик открывается.
/// </summary>
[DefaultExecutionOrder(100)]
public class DesktopInteractor : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private XRInteractionManager _manager;
    [SerializeField] private float _distance = 6f;

    private FilteredSocket[] _sockets = new FilteredSocket[0];

    public void Configure(Camera camera, XRInteractionManager manager)
    {
        _camera = camera;
        _manager = manager;
    }

    private void Awake()
    {
        if (_camera == null) _camera = GetComponentInChildren<Camera>(true);
        if (_manager == null) _manager = FindFirstObjectByType<XRInteractionManager>();
    }

    private void OnEnable() => RefreshSockets();

    private void RefreshSockets()
    {
        _sockets = FindObjectsByType<FilteredSocket>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (_camera == null) return;
        if (!LeftMousePressed()) return;

        Vector2 mousePosition = MousePosition();
        if (TryClickUI(mousePosition)) return;

        Ray ray = _camera.ScreenPointToRay(mousePosition);
        if (!Physics.Raycast(ray, out var hit, _distance, ~0, QueryTriggerInteraction.Collide))
            return;

        if (hit.collider.GetComponentInParent<CharacterController>() != null) return;

        // Триггер гнезда перехватывает луч раньше детали — клик по гнезду вынимает деталь.
        var socket = hit.collider.GetComponentInParent<FilteredSocket>();
        if (socket != null)
        {
            EjectSocket(socket);
            return;
        }

        var drawer = hit.collider.GetComponentInParent<SlidingDrawer>();
        if (drawer != null)
        {
            drawer.Toggle();
            return;
        }

        var grab = hit.collider.GetComponentInParent<XRGrabInteractable>();
        if (grab != null)
        {
            HandleGrab(grab);
            return;
        }

        var simple = hit.collider.GetComponentInParent<XRSimpleInteractable>();
        if (simple != null) HandleButton(simple);
    }

    private void HandleButton(XRSimpleInteractable simple)
    {
        // Внешнее состояние кнопки (нажата на время испытания) меняет LiftMechanic,
        // поэтому здесь только отправляем событие нажатия.
        var relay = simple.GetComponent<InteractionRelay>();
        relay?.RaiseDesktop(InteractionKind.Pressed);
    }

    private static bool TryClickUI(Vector2 screenPosition)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        var pointer = new PointerEventData(eventSystem)
        {
            position = screenPosition,
            button = PointerEventData.InputButton.Left
        };
        var results = new List<RaycastResult>();
        eventSystem.RaycastAll(pointer, results);
        foreach (var result in results)
        {
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(result.gameObject);
            if (handler == null) continue;

            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerClickHandler);
            return true;
        }
        return false;
    }

    private static void EjectSocket(FilteredSocket socket)
    {
        if (socket == null) return;
        var selected = socket.firstInteractableSelected as Component;
        var home = selected != null ? selected.GetComponentInParent<ReturnToHome>() : null;
        socket.Eject();
        if (home != null) home.Return();
    }

    private void HandleGrab(XRGrabInteractable grab)
    {
        foreach (var interactor in grab.interactorsSelecting)
        {
            if (interactor is not FilteredSocket socket) continue;
            EjectSocket(socket);
            return;
        }

        var relay = grab.GetComponent<InteractionRelay>();
        relay?.RaiseDesktop(InteractionKind.Grabbed);

        FilteredSocket target = FindSocket(grab);
        if (target != null && _manager != null)
        {
            _manager.SelectEnter((IXRSelectInteractor)target, (IXRSelectInteractable)grab);
            return;
        }

        StartCoroutine(Nudge(grab.transform));
    }

    private FilteredSocket FindSocket(XRGrabInteractable grab)
    {
        if (_sockets == null || _sockets.Length == 0) RefreshSockets();

        FilteredSocket best = null;
        float bestDistance = float.MaxValue;
        foreach (var socket in _sockets)
        {
            if (socket == null || !socket.isActiveAndEnabled || socket.hasSelection) continue;
            if (!socket.IsItemAllowed(grab)) continue;

            float distance = (socket.transform.position - grab.transform.position).sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = socket;
        }
        return best;
    }

    private static IEnumerator Nudge(Transform target)
    {
        if (target == null) yield break;

        Vector3 start = target.position;
        Vector3 raised = start + Vector3.up * 0.12f;
        for (float t = 0f; t < 0.16f; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.position = Vector3.Lerp(start, raised, t / 0.16f);
            yield return null;
        }
        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.position = Vector3.Lerp(raised, start, t / 0.22f);
            yield return null;
        }
        if (target != null) target.position = start;
    }

#if ENABLE_INPUT_SYSTEM
    private static bool LeftMousePressed()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    private static Vector2 MousePosition()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
    }
#else
    private static bool LeftMousePressed() => Input.GetMouseButtonDown(0);
    private static Vector2 MousePosition() => Input.mousePosition;
#endif
}
