using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResultScreen : UIScreen
{
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _subtitleText;
    [SerializeField] private TMP_Text _statsText;
    [SerializeField] private AttemptStats _stats;
    [SerializeField] private ScreenPlacer _placer;
    [SerializeField] private Button _restartButton;

    public void Configure(TMP_Text titleText, TMP_Text subtitleText, TMP_Text statsText,
        AttemptStats stats, ScreenPlacer placer, Button restartButton)
    {
        _titleText = titleText;
        _subtitleText = subtitleText;
        _statsText = statsText;
        _stats = stats;
        _placer = placer;
        _restartButton = restartButton;
    }

    protected override void Awake()
    {
        base.Awake();
        if (_placer == null) _placer = GetComponent<ScreenPlacer>();
        if (_restartButton != null) _restartButton.onClick.AddListener(RestartScenario);
    }

    public void ShowResult(ResultData data)
    {
        if (data == null) return;
        if (_titleText != null) _titleText.text = data.title;
        if (_subtitleText != null) _subtitleText.text = data.subtitle;
        if (_statsText != null)
        {
            if (_stats == null) _stats = FindFirstObjectByType<AttemptStats>();
            _statsText.text = data.showStats && _stats != null
                ? $"Попыток: {_stats.Attempts}. Ошибок: {_stats.Wrong}."
                : string.Empty;
        }
        Place();
    }

    private void RestartScenario()
    {
        HideInstant();
        FindFirstObjectByType<StageManager>()?.Restart();
    }

    public void ShowScore(int correct, int total)
    {
        if (_titleText != null) _titleText.text = $"{correct} из {total}";
        if (_subtitleText != null) _subtitleText.text = "Верно с первой попытки";
        if (_statsText != null) _statsText.text = string.Empty;
        Place();
    }

    private void Place()
    {
        if (_placer == null) _placer = GetComponent<ScreenPlacer>();
        if (_placer != null) _placer.PlaceInFrontOfPlayer();
        Show();
    }
}
