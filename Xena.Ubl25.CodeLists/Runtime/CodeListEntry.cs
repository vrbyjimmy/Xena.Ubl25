namespace Xena.Ubl25.CodeLists;

/// <summary>A row of a code list.</summary>
public sealed class CodeListEntry
{
    private readonly IReadOnlyList<string> _columns;
    private readonly string[] _values;

    internal CodeListEntry(IReadOnlyList<string> columns, string[] values)
    {
        _columns = columns;
        _values = values;
    }

    /// <summary>The code (column <c>code</c>).</summary>
    public string Code => this["code"]!;

    /// <summary>The name (column <c>name</c>), null if the list has none.</summary>
    public string? Name => this["name"];

    /// <summary>The value of a column (e.g. description, status, symbol), null if the list has no such column or the row no value.</summary>
    public string? this[string column]
    {
        get
        {
            for (var i = 0; i < _columns.Count; i++)
            {
                if (_columns[i] == column)
                {
                    return _values[i].Length == 0 ? null : _values[i];
                }
            }

            return null;
        }
    }

    /// <inheritdoc/>
    public override string ToString() => Name is null ? Code : $"{Code} ({Name})";
}
