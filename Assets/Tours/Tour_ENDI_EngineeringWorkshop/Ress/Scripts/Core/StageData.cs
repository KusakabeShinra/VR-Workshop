using UnityEngine;

[CreateAssetMenu(menuName = "VR Scenario/Stage Data", fileName = "Stage_")]
public class StageData : ScriptableObject
{
    public string stageId;
    public string title;
    public string[] entryLineIds = new string[0];
    public string[] highlightIds = new string[0];
}
