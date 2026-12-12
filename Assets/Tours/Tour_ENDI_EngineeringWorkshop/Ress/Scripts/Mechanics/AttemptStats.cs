using System.Collections.Generic;
using UnityEngine;

public class AttemptStats : MonoBehaviour
{
    private readonly Dictionary<string, int> _wrongByStage = new();

    public int Attempts { get; private set; }
    public int Correct { get; private set; }
    public int Almost { get; private set; }
    public int Wrong { get; private set; }

    public void Record(string stageId, OutcomeKind kind)
    {
        Attempts++;
        switch (kind)
        {
            case OutcomeKind.Correct:
                Correct++;
                break;
            case OutcomeKind.Almost:
                Almost++;
                break;
            case OutcomeKind.Wrong:
                Wrong++;
                _wrongByStage[stageId] = WrongAt(stageId) + 1;
                break;
        }
    }

    public int WrongAt(string stageId) => _wrongByStage.TryGetValue(stageId, out var count) ? count : 0;

    public void ResetAll()
    {
        Attempts = Correct = Almost = Wrong = 0;
        _wrongByStage.Clear();
    }
}
