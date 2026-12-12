using UnityEngine;

public class PartHolder : MonoBehaviour
{
    [SerializeField] private MechanismPart _part;
    public MechanismPart Part => _part;

    public void Configure(MechanismPart part) => _part = part;
}
