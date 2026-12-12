using UnityEngine;
using UnityEngine.Events;

public class EffectTarget : MonoBehaviour
{
    [SerializeField] private string _id;
    public UnityEvent onPlay = new();

    public string Id => _id;
    public void Configure(string id) => _id = id;

    private void OnEnable() => EffectRegistry.Register(this);
    private void OnDisable() => EffectRegistry.Unregister(this);
    public void Play() => onPlay.Invoke();
}
