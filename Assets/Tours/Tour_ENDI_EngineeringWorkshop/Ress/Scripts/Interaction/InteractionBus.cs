using System;
using UnityEngine;

public static class InteractionBus
{
    public static event Action<InteractionEvent> Raised;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Raised = null;

    public static void Raise(InteractionEvent e) => Raised?.Invoke(e);
}
