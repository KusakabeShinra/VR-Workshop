using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JournalScreen : UIScreen
{
    [SerializeField] private JournalService _journal;
    [SerializeField] private TMP_Text[] _rows = new TMP_Text[0];
    [SerializeField] private TMP_Text _pageLabel;
    [SerializeField] private Button _prevButton;
    [SerializeField] private Button _nextButton;

    private int _page;

    public void Configure(JournalService journal, TMP_Text[] rows, TMP_Text pageLabel, Button prevButton, Button nextButton)
    {
        _journal = journal;
        _rows = rows ?? new TMP_Text[0];
        _pageLabel = pageLabel;
        _prevButton = prevButton;
        _nextButton = nextButton;
    }

    protected override void Awake()
    {
        base.Awake();
        ShowInstant();
        if (_prevButton != null) _prevButton.onClick.AddListener(() => SetPage(_page - 1));
        if (_nextButton != null) _nextButton.onClick.AddListener(() => SetPage(_page + 1));
    }

    private void OnEnable()
    {
        if (_journal == null) _journal = FindFirstObjectByType<JournalService>();
        if (_journal != null) _journal.Added += OnAdded;
        _page = PageCount - 1;
        Render();
    }

    private void OnDisable()
    {
        if (_journal != null) _journal.Added -= OnAdded;
    }

    private int PageCount => Mathf.Max(1, Mathf.CeilToInt((_journal != null ? _journal.Entries.Count : 0) / (float)Mathf.Max(1, _rows.Length)));

    private void OnAdded(JournalEntry entry)
    {
        _page = PageCount - 1;
        Render();
    }

    private void SetPage(int page)
    {
        _page = Mathf.Clamp(page, 0, PageCount - 1);
        Render();
    }

    public void Refresh() => Render();

    private void Render()
    {
        var entries = _journal != null ? _journal.Entries : null;
        for (int i = 0; i < _rows.Length; i++)
        {
            if (_rows[i] == null) continue;
            int index = _page * _rows.Length + i;
            _rows[i].text = entries != null && index >= 0 && index < entries.Count
                ? $"{index + 1}. {entries[index].text}"
                : string.Empty;
        }
        if (_pageLabel != null) _pageLabel.text = $"{_page + 1} / {PageCount}";
        if (_prevButton != null) _prevButton.interactable = _page > 0;
        if (_nextButton != null) _nextButton.interactable = _page < PageCount - 1;
    }
}
