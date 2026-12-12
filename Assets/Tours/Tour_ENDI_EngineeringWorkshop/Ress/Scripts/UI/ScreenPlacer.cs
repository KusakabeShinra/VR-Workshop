using UnityEngine;

public class ScreenPlacer : MonoBehaviour
{
    [SerializeField] private float _distance = 1.5f;
    [SerializeField] private float _heightOffset = -0.1f;
    [SerializeField] private float _wallMargin = 0.3f;
    [SerializeField] private LayerMask _obstacles = 1;

    public void PlaceInFrontOfPlayer()
    {
        var camera = Camera.main;
        if (camera == null) return;

        Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f) return;
        forward.Normalize();

        float distance = _distance;
        if (Physics.Raycast(camera.transform.position, forward, out var hit,
                _distance + _wallMargin, _obstacles, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0.6f, hit.distance - _wallMargin);

        Vector3 position = camera.transform.position + forward * distance + Vector3.up * _heightOffset;
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
    }
}
