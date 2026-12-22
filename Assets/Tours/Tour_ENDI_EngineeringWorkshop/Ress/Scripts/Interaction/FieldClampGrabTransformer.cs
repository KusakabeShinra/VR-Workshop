using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

/// <summary>
/// Поле груза: при захвате цель движения обрезается прямоугольной областью вокруг
/// исходного места. Груз можно слегка сдвинуть/приподнять, но нельзя вытащить из его
/// поля, унести или выкинуть; при отпускании ReturnToHome плавно возвращает его на место.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(XRGrabInteractable))]
public class FieldClampGrabTransformer : XRGeneralGrabTransformer
{
    [SerializeField] private Vector3 _fieldCenterOffset = new(0f, 0.10f, 0f);
    [SerializeField] private Vector3 _fieldHalfExtents = new(0.12f, 0.12f, 0.12f);

    private Vector3 _homePosition;
    private Quaternion _homeRotation = Quaternion.identity;

    public Vector3 HomePosition => _homePosition;
    public Vector3 FieldCenter => _homePosition + _homeRotation * _fieldCenterOffset;
    public Vector3 FieldHalfExtents => _fieldHalfExtents;
    public Vector3 FieldCenterOffset => _fieldCenterOffset;

    public Bounds WorldFieldBounds => new(FieldCenter, _fieldHalfExtents * 2f);

    public bool Contains(Vector3 worldPosition) => WorldFieldBounds.Contains(worldPosition);

    public void Configure(Vector3 centerOffset, Vector3 halfExtents)
    {
        _fieldCenterOffset = centerOffset;
        _fieldHalfExtents = new Vector3(
            Mathf.Abs(halfExtents.x), Mathf.Abs(halfExtents.y), Mathf.Abs(halfExtents.z));
    }

    private void Awake()
    {
        _homePosition = transform.position;
        _homeRotation = transform.rotation;
    }

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase,
        ref Pose targetPose, ref Vector3 localScale)
    {
        base.Process(grabInteractable, updatePhase, ref targetPose, ref localScale);
        if (grabInteractable == null) return;

        Vector3 local = Quaternion.Inverse(_homeRotation) * (targetPose.position - _homePosition);
        Vector3 relative = local - _fieldCenterOffset;
        relative.x = Mathf.Clamp(relative.x, -_fieldHalfExtents.x, _fieldHalfExtents.x);
        relative.y = Mathf.Clamp(relative.y, -_fieldHalfExtents.y, _fieldHalfExtents.y);
        relative.z = Mathf.Clamp(relative.z, -_fieldHalfExtents.z, _fieldHalfExtents.z);
        targetPose.position = _homePosition + _homeRotation * (_fieldCenterOffset + relative);
    }
}
