using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIScreen : MonoBehaviour
{
    [SerializeField] private float _fadeSeconds = 0.25f;
    [SerializeField] private bool _hiddenAtStart = true;

    private CanvasGroup _group;
    private Coroutine _fade;

    public bool IsVisible { get; private set; }

    private CanvasGroup Group
    {
        get
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            return _group;
        }
    }

    protected virtual void Awake()
    {
        if (_hiddenAtStart) SetState(false, 0f);
    }

    public void Show() => SetState(true, _fadeSeconds);
    public void Hide() => SetState(false, _fadeSeconds);
    public void ShowInstant() => SetState(true, 0f);
    public void HideInstant() => SetState(false, 0f);

    private void SetState(bool visible, float seconds)
    {
        IsVisible = visible;
        if (_fade != null) StopCoroutine(_fade);

        Group.interactable = visible;
        Group.blocksRaycasts = visible;

        if (seconds <= 0f || !gameObject.activeInHierarchy)
        {
            Group.alpha = visible ? 1f : 0f;
            return;
        }
        _fade = StartCoroutine(Fade(visible ? 1f : 0f, seconds));
    }

    private IEnumerator Fade(float to, float seconds)
    {
        float from = Group.alpha;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Group.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        Group.alpha = to;
        _fade = null;
    }
}
