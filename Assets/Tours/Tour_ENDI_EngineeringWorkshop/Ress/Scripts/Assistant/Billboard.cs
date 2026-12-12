using UnityEngine;

public class Billboard : MonoBehaviour
{
    [SerializeField] private bool _faceAwayFromCamera;
    private Transform _cameraTransform;

    private void LateUpdate()
    {
        if (_cameraTransform == null && Camera.main != null)
            _cameraTransform = Camera.main.transform;
        if (_cameraTransform == null) return;

        Vector3 direction = transform.position - _cameraTransform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f) return;

        if (_faceAwayFromCamera) direction = -direction;
        transform.rotation = Quaternion.LookRotation(direction);
    }
}
