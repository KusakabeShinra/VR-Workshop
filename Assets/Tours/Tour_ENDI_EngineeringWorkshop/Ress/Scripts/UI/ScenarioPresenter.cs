using TMPro;
using UnityEngine;

public class ScenarioPresenter : MonoBehaviour
{
    [SerializeField] private StageManager _stages;
    [SerializeField] private TMP_Text _stageLabel;
    [SerializeField] private ResultScreen _resultScreen;
    [SerializeField] private ResultData _resultData;

    public void Configure(StageManager stages, TMP_Text stageLabel, ResultScreen resultScreen, ResultData resultData)
    {
        _stages = stages;
        _stageLabel = stageLabel;
        _resultScreen = resultScreen;
        _resultData = resultData;
    }

    private void Awake()
    {
        ResolveResultScreen();
    }

    private void OnEnable()
    {
        ResolveResultScreen();
        if (_stages == null) return;
        _stages.StageEntered += OnStageEntered;
        _stages.ScenarioCompleted += OnScenarioCompleted;
    }

    private void OnDisable()
    {
        if (_stages == null) return;
        _stages.StageEntered -= OnStageEntered;
        _stages.ScenarioCompleted -= OnScenarioCompleted;
    }

    private void Start()
    {
        if (_stages != null)
            OnStageEntered(_stages.Current);
    }

    private void OnStageEntered(StageData data)
    {
        if (_stageLabel == null) return;
        _stageLabel.text = data != null ? $"{data.stageId} · {data.title}" : string.Empty;
    }

    private void OnScenarioCompleted()
    {
        ResolveResultScreen();
        if (_resultScreen != null && _resultData != null)
            _resultScreen.ShowResult(_resultData);
    }

    private void ResolveResultScreen()
    {
        if (_resultScreen != null && _resultScreen.gameObject.scene.IsValid()
            && _resultScreen.gameObject.scene.isLoaded)
            return;

        var screens = UnityEngine.Object.FindObjectsByType<ResultScreen>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var screen in screens)
        {
            if (screen != null && screen.gameObject.scene.IsValid() && screen.gameObject.scene.isLoaded)
            {
                _resultScreen = screen;
                return;
            }
        }
    }
}
