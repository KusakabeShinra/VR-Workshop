using UnityEngine;

[CreateAssetMenu(menuName = "VR Scenario/Mechanism Part", fileName = "Part_")]
public class MechanismPart : ScriptableObject
{
    public string partId;
    public string displayName;
    [Min(0.01f)] public float effortMultiplier = 1f;
}
