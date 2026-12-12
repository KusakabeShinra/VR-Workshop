using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestionScreen : UIScreen
{
    [Serializable]
    private class OptionView
    {
        public Button button;
        public TMP_Text label;
        public Image background;
    }

    [SerializeField] private TMP_Text _promptText;
    [SerializeField] private TMP_Text _feedbackText;
    [SerializeField] private OptionView[] _optionViews = Array.Empty<OptionView>();
    [SerializeField] private Button _continueButton;
    [SerializeField] private OutcomePlayer _outcomes;
    [SerializeField] private Color _normalColor = new(0.18f, 0.20f, 0.25f);
    [SerializeField] private Color _correctColor = new(0.15f, 0.50f, 0.25f);
    [SerializeField] private Color _wrongColor = new(0.60f, 0.20f, 0.20f);

    private static readonly string[] Letters = { "А", "Б", "В", "Г" };

    private QuestionData _question;
    private bool _allowRetry;
    private bool _locked;
    private bool _completed;
    private int _wrongCount;

    public event Action<QuestionData, int, bool> Answered;
    public event Action<QuestionData, bool> Finished;

    private OutcomePlayer Outcomes => _outcomes != null ? _outcomes : _outcomes = FindFirstObjectByType<OutcomePlayer>();

    public void Configure(TMP_Text promptText, TMP_Text feedbackText, Button[] buttons, TMP_Text[] labels,
        Image[] backgrounds, Button continueButton, OutcomePlayer outcomes)
    {
        _promptText = promptText;
        _feedbackText = feedbackText;
        _continueButton = continueButton;
        _outcomes = outcomes;

        int count = buttons != null ? buttons.Length : 0;
        _optionViews = new OptionView[count];
        for (int i = 0; i < count; i++)
        {
            _optionViews[i] = new OptionView
            {
                button = buttons[i],
                label = labels != null && i < labels.Length ? labels[i] : null,
                background = backgrounds != null && i < backgrounds.Length ? backgrounds[i] : null
            };
        }
    }

    protected override void Awake()
    {
        base.Awake();
        for (int i = 0; i < _optionViews.Length; i++)
        {
            int index = i;
            if (_optionViews[i]?.button != null)
                _optionViews[i].button.onClick.AddListener(() => OnOptionClicked(index));
        }
        if (_continueButton != null)
            _continueButton.onClick.AddListener(OnContinue);
    }

    public void Show(QuestionData question, bool allowRetry)
    {
        if (question == null) return;
        _question = question;
        _allowRetry = allowRetry;
        _locked = false;
        _completed = false;
        _wrongCount = 0;

        if (_promptText != null) _promptText.text = question.prompt;
        if (_feedbackText != null) _feedbackText.text = string.Empty;
        if (_continueButton != null) _continueButton.gameObject.SetActive(false);

        for (int i = 0; i < _optionViews.Length; i++)
        {
            bool used = i < question.options.Count;
            if (_optionViews[i]?.button == null) continue;
            _optionViews[i].button.gameObject.SetActive(used);
            if (!used) continue;
            if (_optionViews[i].label != null)
                _optionViews[i].label.text = $"{Letters[i]}) {question.options[i].text}";
            _optionViews[i].button.interactable = true;
            Paint(i, _normalColor);
        }

        Show();
    }

    private void OnOptionClicked(int index)
    {
        if (_locked || _question == null || index < 0 || index >= _question.options.Count) return;
        _locked = true;

        var option = _question.options[index];
        bool correct = option.correct;
        Outcomes?.Play(BuildOutcome(option, correct));
        Answered?.Invoke(_question, index, correct);

        if (_feedbackText != null)
        {
            string feedback = !string.IsNullOrEmpty(option.feedback)
                ? option.feedback
                : correct ? _question.explanation : string.Empty;
            _feedbackText.text = BuildFeedback(correct, feedback);
        }

        if (correct)
        {
            Paint(index, _correctColor);
            Finish();
            return;
        }

        _wrongCount++;
        Paint(index, _wrongColor);
        if (_optionViews[index]?.button != null) _optionViews[index].button.interactable = false;

        if (_allowRetry)
        {
            _locked = false;
            return;
        }

        int right = _question.options.FindIndex(o => o.correct);
        if (right >= 0) Paint(right, _correctColor);
        Finish();
    }

    private void Finish()
    {
        foreach (var view in _optionViews)
            if (view?.button != null) view.button.interactable = false;
        if (_continueButton != null) _continueButton.gameObject.SetActive(true);
    }

    private void OnContinue()
    {
        if (_completed) return;
        _completed = true;
        if (_continueButton != null) _continueButton.gameObject.SetActive(false);
        Finished?.Invoke(_question, _wrongCount == 0);
    }

    private static string BuildFeedback(bool correct, string feedback)
    {
        string prefix = correct ? "Верно. " : "Неверно. ";
        if (string.IsNullOrEmpty(feedback)) return prefix.TrimEnd();
        if (correct && (feedback.StartsWith("Верно") || feedback.StartsWith("Правильно"))) return feedback;
        return prefix + feedback;
    }

    private Outcome BuildOutcome(AnswerOption option, bool correct)
    {
        string line = !string.IsNullOrEmpty(option.lineId) ? option.lineId
                    : correct ? _question.correctLineId : _question.wrongLineId;
        return new Outcome
        {
            kind = correct ? OutcomeKind.Correct : OutcomeKind.Wrong,
            lineId = line
        };
    }

    private void Paint(int index, Color color)
    {
        if (index >= 0 && index < _optionViews.Length && _optionViews[index]?.background != null)
            _optionViews[index].background.color = color;
    }
}
