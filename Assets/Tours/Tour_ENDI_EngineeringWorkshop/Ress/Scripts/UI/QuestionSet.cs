using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AnswerOption
{
    [TextArea(1, 3)] public string text;
    public bool correct;
    [TextArea(1, 3)] public string feedback;
    public string lineId;
}

[Serializable]
public class QuestionData
{
    public string id;
    [TextArea(2, 5)] public string prompt;
    public List<AnswerOption> options = new();
    public string correctLineId;
    public string wrongLineId;
    [TextArea(1, 3)] public string explanation;
}

[CreateAssetMenu(menuName = "VR Scenario/Question Set", fileName = "Questions_")]
public class QuestionSet : ScriptableObject
{
    [SerializeField] private List<QuestionData> _questions = new();

    public IEnumerable<QuestionData> All => _questions;

    public void SetQuestions(IEnumerable<QuestionData> questions)
        => _questions = new List<QuestionData>(questions ?? Array.Empty<QuestionData>());

    public QuestionData Get(string id) => _questions.Find(q => q.id == id);

    [ContextMenu("Проверить вопросы")]
    private void Validate()
    {
        var ids = new HashSet<string>();
        int errors = 0;
        foreach (var question in _questions)
        {
            if (!ids.Add(question.id))
            {
                Debug.LogError($"Повтор ID вопроса '{question.id}'", this);
                errors++;
            }
            if (question.options.Count > 4)
            {
                Debug.LogError($"{question.id}: больше 4 вариантов", this);
                errors++;
            }
            if (question.options.Count > 0 && question.options.FindAll(o => o.correct).Count != 1)
            {
                Debug.LogError($"{question.id}: должен быть ровно один верный вариант", this);
                errors++;
            }
        }
        Debug.Log(errors == 0 ? $"Вопросы в порядке: {_questions.Count}" : $"Ошибок: {errors}", this);
    }
}
