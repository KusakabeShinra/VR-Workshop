using UnityEngine;

[CreateAssetMenu(menuName = "VR Scenario/Result Data", fileName = "Result_")]
public class ResultData : ScriptableObject
{
    public string title;
    [TextArea(1, 4)] public string subtitle;
    public bool showStats = true;
}
