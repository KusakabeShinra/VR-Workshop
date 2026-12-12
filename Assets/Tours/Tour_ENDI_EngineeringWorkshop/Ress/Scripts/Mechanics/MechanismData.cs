using UnityEngine;

public enum LiftResult
{
    Ok,
    TooHeavy,
    TooFast,
    TooFar
}

public readonly struct LiftEvaluation
{
    public readonly float effort;
    public readonly float handPath;
    public readonly float loadSpeed;
    public readonly LiftResult result;

    public LiftEvaluation(float effort, float handPath, float loadSpeed, LiftResult result)
    {
        this.effort = effort;
        this.handPath = handPath;
        this.loadSpeed = loadSpeed;
        this.result = result;
    }
}

public static class MechanismModel
{
    private const float G = 9.81f;

    public static LiftEvaluation Evaluate(float totalMultiplier, LiftTask task)
    {
        float k = Mathf.Max(totalMultiplier, 0.01f);
        float effort = task.loadMass * G * k;
        float path = task.height / k;
        float speed = task.handSpeed * k;
        LiftResult result = effort > task.maxEffort ? LiftResult.TooHeavy
                          : speed > task.maxLoadSpeed ? LiftResult.TooFast
                          : path > task.maxHandPath ? LiftResult.TooFar
                          : LiftResult.Ok;
        return new LiftEvaluation(effort, path, speed, result);
    }
}
