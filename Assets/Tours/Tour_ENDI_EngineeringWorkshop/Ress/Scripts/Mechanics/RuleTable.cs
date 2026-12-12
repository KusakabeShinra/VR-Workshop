using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "VR Scenario/Rule Table", fileName = "Rules_")]
public class RuleTable : ScriptableObject
{
    [Serializable]
    public class Row
    {
        public string a;
        public string b;
        public Outcome outcome = new Outcome();
    }

    [SerializeField] private List<Row> _rows = new();
    [SerializeField] private Outcome _fallback = new Outcome();

    public IReadOnlyList<Row> Rows => _rows;

    public void SetRows(IEnumerable<Row> rows, Outcome fallback)
    {
        _rows = new List<Row>(rows ?? Array.Empty<Row>());
        _fallback = fallback ?? new Outcome();
    }

    public bool TryGet(string a, string b, out Outcome outcome)
    {
        foreach (var row in _rows)
        {
            if (row.a == a && row.b == b)
            {
                outcome = row.outcome;
                return true;
            }
        }
        outcome = _fallback;
        return false;
    }

    [ContextMenu("Проверить таблицу")]
    private void Validate()
    {
        var seen = new HashSet<string>();
        int errors = 0;
        foreach (var row in _rows)
        {
            if (!seen.Add(row.a + "|" + row.b))
            {
                Debug.LogError($"Повтор пары ({row.a}, {row.b})", this);
                errors++;
            }
        }
        Debug.Log(errors == 0 ? $"Правила в порядке: {_rows.Count} строк" : $"Ошибок: {errors}", this);
    }
}
