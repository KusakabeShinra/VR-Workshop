using UnityEngine;

/// <summary>Лёгкая пульсация поля-окантовки гнезда, пока подсказка показана.</summary>
public class PlacementField : MonoBehaviour
{
    [SerializeField] private float _pulseSpeed = 5f;
    [SerializeField] private float _pulseAmount = 0.04f;

    private Vector3 _baseScale = Vector3.one;

    private void Awake() => _baseScale = transform.localScale;

    private void OnEnable() => transform.localScale = _baseScale;

    private void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * _pulseSpeed);
        transform.localScale = _baseScale * (1f + _pulseAmount * wave);
    }
}
