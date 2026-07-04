namespace DataInsight.Core.Models;

/// <summary>列の論理型。</summary>
public enum ColumnType
{
    String,
    Integer,
    Decimal,
    DateTime,
    Boolean,
}

/// <summary>列のメタ情報。</summary>
public sealed class ColumnInfo
{
    public required string Name { get; set; }
    public ColumnType Type { get; set; } = ColumnType.String;

    public ColumnInfo Clone() => new() { Name = Name, Type = Type };
}

/// <summary>
/// アプリ内部の表データ表現。セルは object?（long / double / DateTime / bool / string / null）。
/// 型推定で列型に変換できなかったセルは元の文字列のまま保持し、プロファイリングで「型不一致」として検出する。
/// </summary>
public sealed class DataFrame
{
    public List<ColumnInfo> Columns { get; } = new();
    public List<object?[]> Rows { get; } = new();

    public int RowCount => Rows.Count;
    public int ColumnCount => Columns.Count;

    public int GetColumnIndex(string name)
    {
        var index = Columns.FindIndex(c => c.Name == name);
        if (index < 0)
        {
            throw new ArgumentException($"列 '{name}' が見つかりません。", nameof(name));
        }

        return index;
    }

    public bool HasColumn(string name) => Columns.Any(c => c.Name == name);

    public IEnumerable<object?> GetColumnValues(string name)
    {
        var index = GetColumnIndex(name);
        return Rows.Select(r => r[index]);
    }

    /// <summary>数値列の値を double として列挙する（null・型不一致セルは除外）。</summary>
    public IReadOnlyList<double> GetNumericValues(string name)
    {
        var index = GetColumnIndex(name);
        var result = new List<double>(Rows.Count);
        foreach (var row in Rows)
        {
            switch (row[index])
            {
                case long l:
                    result.Add(l);
                    break;
                case double d when !double.IsNaN(d):
                    result.Add(d);
                    break;
            }
        }

        return result;
    }

    public DataFrame Clone()
    {
        var clone = new DataFrame();
        clone.Columns.AddRange(Columns.Select(c => c.Clone()));
        clone.Rows.AddRange(Rows.Select(r => (object?[])r.Clone()));
        return clone;
    }
}
