using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ValueDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text _valueText;
    [SerializeField] private Image _stateMarker;
    [SerializeField] private OutcomePlayer _followOutcomes;
    [SerializeField] private Color _neutral = new(0.5f, 0.5f, 0.55f);
    [SerializeField] private Color _ok = new(0.2f, 0.65f, 0.35f);
    [SerializeField] private Color _warn = new(0.85f, 0.65f, 0.15f);
    [SerializeField] private Color _error = new(0.75f, 0.25f, 0.25f);

    public void Configure(TMP_Text valueText, Image stateMarker, OutcomePlayer followOutcomes)
    {
        _valueText = valueText;
        _stateMarker = stateMarker;
        _followOutcomes = followOutcomes;
    }

    private void OnEnable()
    {
        if (_followOutcomes == null) _followOutcomes = FindFirstObjectByType<OutcomePlayer>();
        if (_followOutcomes != null) _followOutcomes.Played += OnPlayed;
        ClearState();
    }

    private void OnDisable()
    {
        if (_followOutcomes != null) _followOutcomes.Played -= OnPlayed;
    }

    private void OnPlayed(Outcome outcome) => SetState(outcome.kind);

    public void SetValue(string value)
    {
        if (_valueText != null) _valueText.text = value;
    }

    public void ClearState()
    {
        if (_stateMarker != null) _stateMarker.color = _neutral;
    }

    public void SetState(OutcomeKind kind)
    {
        if (_stateMarker == null) return;
        _stateMarker.color = kind switch
        {
            OutcomeKind.Correct => _ok,
            OutcomeKind.Almost => _warn,
            _ => _error
        };
    }
}
