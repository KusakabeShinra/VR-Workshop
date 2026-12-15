using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class FilteredSocket : XRSocketInteractor
{
    [SerializeField] private string[] _allowedObjectIds = Array.Empty<string>();

    private float _pickupBlockedUntil;

    public bool IsItemAllowed(IXRInteractable interactable)
    {
        var relay = (interactable as Component)?.GetComponentInParent<InteractionRelay>();
        if (relay == null) return false;
        return _allowedObjectIds.Length == 0 || Array.IndexOf(_allowedObjectIds, relay.ObjectId) >= 0;
    }

    public override bool CanHover(IXRHoverInteractable interactable)
        => Time.time >= _pickupBlockedUntil
           && base.CanHover(interactable)
           && IsItemAllowed(interactable);

    public override bool CanSelect(IXRSelectInteractable interactable)
        => Time.time >= _pickupBlockedUntil
           && base.CanSelect(interactable)
           && IsItemAllowed(interactable);

    public void SetAllowedIds(string[] ids)
        => _allowedObjectIds = ids ?? Array.Empty<string>();

    public void Eject()
    {
        if (!hasSelection) return;

        // После извлечения деталь летит домой. На эти кадры гнездо не должно
        // снова захватить её, иначе предмет дёргается на месте.
        _pickupBlockedUntil = Time.time + 0.3f;
        if (interactionManager != null)
            interactionManager.CancelInteractorSelection((IXRSelectInteractor)this);
    }
}
