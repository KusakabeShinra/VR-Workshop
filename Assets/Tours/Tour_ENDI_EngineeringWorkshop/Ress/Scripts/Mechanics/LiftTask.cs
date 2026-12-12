using UnityEngine;

[CreateAssetMenu(menuName = "VR Scenario/Lift Task", fileName = "Task_")]
public class LiftTask : ScriptableObject
{
    public string taskId;
    [Min(0f)] public float loadMass = 100f;
    [Min(0f)] public float height = 2f;
    [Min(0f)] public float maxEffort = 300f;
    [Min(0f)] public float handSpeed = 0.5f;
    [Min(0f)] public float maxLoadSpeed = 0.4f;
    [Min(0f)] public float maxHandPath = 10f;
}
