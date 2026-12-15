using UnityEngine;

/// <summary>
/// Непрерывно вращает визуальную часть шестерни вокруг выбранной локальной оси.
/// Скорость задаёт <see cref="MechanismAnimator"/> во время испытания.
/// </summary>
[DisallowMultipleComponent]
public class GearSpinner : MonoBehaviour
{
    [SerializeField] private Vector3 _axis = Vector3.forward;
    [SerializeField] private float _direction = 1f;
    [SerializeField] private float _idleDegreesPerSecond;
    [SerializeField] private float _maxIdleDegreesPerSecond = 12f;
    [SerializeField] private float _speedScale = 1f;

    private float _drivenDegreesPerSecond;

    public float CurrentSpeed =>
        _drivenDegreesPerSecond * _speedScale * _direction + _idleDegreesPerSecond;

    public void Configure(Vector3 axis, float direction, float idleDegreesPerSecond = 0f,
        float speedScale = 1f)
    {
        _axis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.forward;
        _direction = direction >= 0f ? 1f : -1f;
        _idleDegreesPerSecond = Mathf.Clamp(idleDegreesPerSecond, -_maxIdleDegreesPerSecond,
            _maxIdleDegreesPerSecond);
        _speedScale = Mathf.Max(0.01f, speedScale);
    }

    /// <summary>Подбирает ось по самой тонкой стороне меша — подходит для импортированных моделей.</summary>
    public void ConfigureAutoAxis(float direction, float idleDegreesPerSecond = 0f,
        float speedScale = 1f)
    {
        var filter = GetComponent<MeshFilter>();
        Vector3 axis = Vector3.forward;
        if (filter != null && filter.sharedMesh != null)
        {
            Vector3 size = filter.sharedMesh.bounds.size;
            if (size.x <= size.y && size.x <= size.z) axis = Vector3.right;
            else if (size.y <= size.x && size.y <= size.z) axis = Vector3.up;
        }

        Configure(axis, direction, idleDegreesPerSecond, speedScale);
    }

    public void SetSpeed(float degreesPerSecond) => _drivenDegreesPerSecond = degreesPerSecond;

    private void Update()
    {
        float speed = CurrentSpeed;
        if (Mathf.Abs(speed) > 0.01f)
            transform.Rotate(_axis, speed * Time.deltaTime, Space.Self);
    }
}
