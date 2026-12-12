using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightFlasher : MonoBehaviour
{
    [SerializeField] private Color _color = new(0.3f, 0.9f, 0.4f);
    [SerializeField] private float _intensity = 6f;
    [SerializeField] private float _seconds = 0.6f;
    [SerializeField] private Renderer _body;

    private Light _light;
    private Coroutine _routine;

    private void Awake()
    {
        _light = GetComponent<Light>();
        _light.enabled = false;
        if (_body != null) _body.enabled = false;
    }

    public void Configure(Color color, float intensity, float seconds, Renderer body = null)
    {
        _color = color;
        _intensity = intensity;
        _seconds = seconds;
        _body = body;
    }

    public void Flash()
    {
        if (_light == null) _light = GetComponent<Light>();
        if (_routine != null) StopCoroutine(_routine);
        if (_body != null) _body.enabled = true;
        _routine = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        _light.color = _color;
        _light.enabled = true;
        float start = _intensity;
        for (float t = 0f; t < _seconds; t += Time.deltaTime)
        {
            _light.intensity = Mathf.Lerp(start, 0f, t / _seconds);
            yield return null;
        }
        _light.intensity = 0f;
        _light.enabled = false;
        if (_body != null) _body.enabled = false;
        _routine = null;
    }
}
