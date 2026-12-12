using UnityEngine;

public class HighlightTarget : MonoBehaviour
{
    [SerializeField] private string _id;
    [SerializeField] private Material _outlineMaterial;
    [SerializeField] private Renderer[] _renderers;
    [SerializeField] private GameObject _outlineObject;

    private Material[][] _original;

    public string Id => _id;
    public bool IsOn { get; private set; }

    private void Awake()
    {
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>();
        _original = new Material[_renderers.Length][];
        for (int i = 0; i < _renderers.Length; i++)
            _original[i] = _renderers[i].sharedMaterials;
    }

    private void OnEnable() => HighlightRegistry.Register(this);

    private void OnDisable()
    {
        SetHighlight(false);
        HighlightRegistry.Unregister(this);
    }

    public void Configure(string id, Material outlineMaterial, GameObject outlineObject = null)
    {
        _id = id;
        _outlineMaterial = outlineMaterial;
        _outlineObject = outlineObject;
    }

    public void SetHighlight(bool on)
    {
        if (on == IsOn) return;

        if (_outlineObject != null)
        {
            _outlineObject.SetActive(on);
            IsOn = on;
            return;
        }

        if (_outlineMaterial == null || _renderers == null) return;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null) continue;
            if (on)
            {
                var source = _original[i];
                var highlight = new Material[source.Length];
                for (int j = 0; j < highlight.Length; j++)
                    highlight[j] = _outlineMaterial;
                _renderers[i].sharedMaterials = highlight;
            }
            else
            {
                _renderers[i].sharedMaterials = _original[i];
            }
        }
        IsOn = on;
    }
}
