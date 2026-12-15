using System.Collections;
using UnityEngine;

public class StageFlow : MonoBehaviour
{
    [SerializeField] private StageManager _stages;
    [SerializeField] private OutcomePlayer _outcomes;
    [SerializeField] private QuestionRunner _questionRunner;
    [SerializeField] private QuestionScreen _questionScreen;
    [SerializeField] private AssistantController _assistant;
    [SerializeField] private float _advanceDelay = 2.5f;
    [SerializeField] private string _questionStageId = "S04";
    [SerializeField] private string _questionId = "S04_Q1";
    [SerializeField] private string _loadId = "item_load";

    private Coroutine _advance;
    private bool _loadGrabbed;

    public void Configure(StageManager stages, OutcomePlayer outcomes, QuestionRunner questionRunner,
        QuestionScreen questionScreen, AssistantController assistant, float advanceDelay = 2.5f)
    {
        _stages = stages;
        _outcomes = outcomes;
        _questionRunner = questionRunner;
        _questionScreen = questionScreen;
        _assistant = assistant;
        _advanceDelay = advanceDelay;
    }

    private void Awake()
    {
        ResolveQuestionScreen();
    }

    private void OnEnable()
    {
        ResolveQuestionScreen();
        if (_stages == null) return;
        _stages.StageEntered += OnStageEntered;
        _stages.StageExited += OnStageExited;
        _stages.InteractionReceived += OnInteraction;
        if (_outcomes != null) _outcomes.Played += OnOutcome;
        if (_questionRunner != null) _questionRunner.Completed += OnQuestionsCompleted;
    }

    private void OnDisable()
    {
        if (_stages == null) return;
        _stages.StageEntered -= OnStageEntered;
        _stages.StageExited -= OnStageExited;
        _stages.InteractionReceived -= OnInteraction;
        if (_outcomes != null) _outcomes.Played -= OnOutcome;
        if (_questionRunner != null) _questionRunner.Completed -= OnQuestionsCompleted;
    }

    private void OnStageEntered(StageData data)
    {
        _loadGrabbed = false;
        if (data == null) return;
        if (data.stageId == _questionStageId && _questionRunner != null)
            _questionRunner.StartRun(_questionId);
    }

    private void OnStageExited(StageData data)
    {
        if (_advance != null) StopCoroutine(_advance);
        _advance = null;
        ResolveQuestionScreen();
        if (data != null && data.stageId == _questionStageId && _questionScreen != null)
            _questionScreen.HideInstant();
    }

    private void OnOutcome(Outcome outcome)
    {
        if (outcome == null || outcome.kind != OutcomeKind.Correct) return;
        var stage = _stages != null ? _stages.Current : null;
        if (stage != null && stage.stageId == _questionStageId) return;
        ScheduleAdvance();
    }

    private void OnQuestionsCompleted(int firstTry, int total) => ScheduleAdvance();

    private void OnInteraction(InteractionEvent e)
    {
        if (_loadGrabbed || _stages == null || _stages.Current == null) return;
        if (_stages.Current.stageId != "S01") return;
        if (e.kind != InteractionKind.Grabbed || e.objectId != _loadId) return;

        _loadGrabbed = true;
        _assistant?.SayNow("S01_L03");
        ScheduleAdvance(4f);
    }

    private void ScheduleAdvance(float extraDelay = 0f)
    {
        if (_advance != null) StopCoroutine(_advance);
        _advance = StartCoroutine(Advance(extraDelay));
    }

    private IEnumerator Advance(float extraDelay)
    {
        if (extraDelay > 0f) yield return new WaitForSeconds(extraDelay);
        else yield return new WaitForSeconds(_advanceDelay);

        if (_assistant != null)
            while (_assistant.IsBusy) yield return null;
        if (_stages != null) _stages.Next();
        _advance = null;
    }

    private void ResolveQuestionScreen()
    {
        if (_questionScreen != null && _questionScreen.gameObject.scene.IsValid()
            && _questionScreen.gameObject.scene.isLoaded)
            return;

        var screens = UnityEngine.Object.FindObjectsByType<QuestionScreen>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var screen in screens)
        {
            if (screen != null && screen.gameObject.scene.IsValid() && screen.gameObject.scene.isLoaded)
            {
                _questionScreen = screen;
                return;
            }
        }
    }
}
