using System.Text.Json;
using System.Text.Json.Serialization;
using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Core.Transforms;

/// <summary>
/// データ変換の1ステップ。宣言的な記録として JSON シリアライズ可能（履歴・将来の再適用に使う）。
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RenameColumnStep), "rename")]
[JsonDerivedType(typeof(ConvertTypeStep), "convertType")]
[JsonDerivedType(typeof(FilterStep), "filter")]
[JsonDerivedType(typeof(AggregateStep), "aggregate")]
[JsonDerivedType(typeof(RemoveDuplicatesStep), "removeDuplicates")]
[JsonDerivedType(typeof(DropMissingStep), "dropMissing")]
public abstract class TransformStep
{
    public DateTime AppliedAt { get; set; } = DateTime.Now;

    /// <summary>履歴表示用の日本語説明。</summary>
    public abstract string Describe();

    public abstract DataFrame Apply(DataFrame input);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string SerializeList(IEnumerable<TransformStep> steps)
        => JsonSerializer.Serialize(steps.ToList(), SerializerOptions);

    public static List<TransformStep> DeserializeList(string json)
        => JsonSerializer.Deserialize<List<TransformStep>>(json, SerializerOptions) ?? new List<TransformStep>();
}

public sealed class RenameColumnStep : TransformStep
{
    public required string OldName { get; set; }
    public required string NewName { get; set; }

    public override string Describe() => $"列名を変更: {OldName} → {NewName}";

    public override DataFrame Apply(DataFrame input)
    {
        if (string.IsNullOrWhiteSpace(NewName))
        {
            throw new TransformException("新しい列名を入力してください。");
        }

        if (input.HasColumn(NewName) && OldName != NewName)
        {
            throw new TransformException($"列名 '{NewName}' は既に存在します。");
        }

        var output = input.Clone();
        output.Columns[output.GetColumnIndex(OldName)].Name = NewName.Trim();
        return output;
    }
}

public sealed class ConvertTypeStep : TransformStep
{
    public required string Column { get; set; }
    public required ColumnType NewType { get; set; }

    public override string Describe() => $"型を変換: {Column} → {TypeLabel(NewType)}";

    public override DataFrame Apply(DataFrame input)
    {
        var output = input.Clone();
        var index = output.GetColumnIndex(Column);
        output.Columns[index].Type = NewType;
        foreach (var row in output.Rows)
        {
            // 現セルの文字列表現から再変換（失敗時は元文字列を保持 = 型不一致として検出可能）
            var raw = CellToRaw(row[index]);
            row[index] = TypeInference.ConvertCell(raw, NewType);
        }

        return output;
    }

    private static string? CellToRaw(object? cell) => cell switch
    {
        null => null,
        double d => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-ddTHH:mm:ss"),
        bool b => b ? "true" : "false",
        _ => cell.ToString(),
    };

    public static string TypeLabel(ColumnType type) => type switch
    {
        ColumnType.Integer => "整数",
        ColumnType.Decimal => "小数",
        ColumnType.DateTime => "日付",
        ColumnType.Boolean => "真偽",
        _ => "文字列",
    };
}

public enum FilterOperator
{
    Equals,
    NotEquals,
    GreaterThan,
    LessThan,
    Contains,
    NotMissing,
}

public sealed class FilterStep : TransformStep
{
    public required string Column { get; set; }
    public required FilterOperator Operator { get; set; }
    public string? Value { get; set; }

    public override string Describe() => Operator switch
    {
        FilterOperator.Equals => $"フィルタ: {Column} が「{Value}」に一致",
        FilterOperator.NotEquals => $"フィルタ: {Column} が「{Value}」以外",
        FilterOperator.GreaterThan => $"フィルタ: {Column} > {Value}",
        FilterOperator.LessThan => $"フィルタ: {Column} < {Value}",
        FilterOperator.Contains => $"フィルタ: {Column} が「{Value}」を含む",
        FilterOperator.NotMissing => $"フィルタ: {Column} が欠損でない行のみ",
        _ => $"フィルタ: {Column}",
    };

    public override DataFrame Apply(DataFrame input)
    {
        var index = input.GetColumnIndex(Column);
        var type = input.Columns[index].Type;
        var output = input.Clone();
        output.Rows.Clear();
        output.Rows.AddRange(input.Rows.Where(row => Matches(row[index], type)));
        return output;
    }

    private bool Matches(object? cell, ColumnType type)
    {
        if (Operator == FilterOperator.NotMissing)
        {
            return cell is not null;
        }

        if (cell is null)
        {
            return false;
        }

        switch (Operator)
        {
            case FilterOperator.Contains:
                return cell.ToString()?.Contains(Value ?? string.Empty, StringComparison.OrdinalIgnoreCase) == true;
            case FilterOperator.Equals:
            case FilterOperator.NotEquals:
            {
                var equal = CompareCell(cell, type) == 0;
                return Operator == FilterOperator.Equals ? equal : !equal;
            }
            case FilterOperator.GreaterThan:
                return CompareCell(cell, type) > 0;
            case FilterOperator.LessThan:
                return CompareCell(cell, type) < 0;
            default:
                return false;
        }
    }

    /// <summary>セルと比較値を列型で比較する。比較不能時は 0 以外（不一致扱い）。</summary>
    private int CompareCell(object? cell, ColumnType type)
    {
        var raw = Value?.Trim() ?? string.Empty;
        switch (type)
        {
            case ColumnType.Integer or ColumnType.Decimal:
                if (cell is long or double && TypeInference.TryParseDecimal(raw, out var num))
                {
                    var actual = cell is long l ? l : (double)cell!;
                    return actual.CompareTo(num);
                }

                return int.MinValue;
            case ColumnType.DateTime:
                if (cell is DateTime dt && TypeInference.TryParseDateTime(raw, out var target))
                {
                    return dt.CompareTo(target);
                }

                return int.MinValue;
            case ColumnType.Boolean:
                if (cell is bool b && TypeInference.TryParseBoolean(raw, out var tb))
                {
                    return b.CompareTo(tb);
                }

                return int.MinValue;
            default:
                return string.Compare(cell?.ToString(), raw, StringComparison.Ordinal);
        }
    }
}

public enum AggregateFunction
{
    Sum,
    Average,
    Count,
    Min,
    Max,
}

public sealed class AggregateStep : TransformStep
{
    public required string GroupByColumn { get; set; }
    public required string TargetColumn { get; set; }
    public required AggregateFunction Function { get; set; }

    public override string Describe()
        => $"集計: {GroupByColumn} ごとに {TargetColumn} を{FunctionLabel(Function)}";

    public static string FunctionLabel(AggregateFunction f) => f switch
    {
        AggregateFunction.Sum => "合計",
        AggregateFunction.Average => "平均",
        AggregateFunction.Count => "件数",
        AggregateFunction.Min => "最小",
        AggregateFunction.Max => "最大",
        _ => f.ToString(),
    };

    public override DataFrame Apply(DataFrame input)
    {
        var groupIndex = input.GetColumnIndex(GroupByColumn);
        var targetIndex = input.GetColumnIndex(TargetColumn);
        var targetType = input.Columns[targetIndex].Type;
        if (Function is not AggregateFunction.Count &&
            targetType is not (ColumnType.Integer or ColumnType.Decimal))
        {
            throw new TransformException($"{FunctionLabel(Function)}は数値列にのみ適用できます（{TargetColumn} は {ConvertTypeStep.TypeLabel(targetType)}）。");
        }

        var groups = input.Rows
            .GroupBy(row => row[groupIndex]?.ToString() ?? "（欠損）")
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        var output = new DataFrame();
        output.Columns.Add(new ColumnInfo { Name = GroupByColumn, Type = ColumnType.String });
        var resultName = $"{TargetColumn}の{FunctionLabel(Function)}";
        output.Columns.Add(new ColumnInfo
        {
            Name = resultName,
            Type = Function == AggregateFunction.Count ? ColumnType.Integer : ColumnType.Decimal,
        });

        foreach (var group in groups)
        {
            var numbers = group
                .Select(row => row[targetIndex])
                .Where(v => v is long or double)
                .Select(v => v is long l ? l : (double)v!)
                .ToList();

            object? value = Function switch
            {
                AggregateFunction.Count => (long)group.Count(),
                _ when numbers.Count == 0 => null,
                AggregateFunction.Sum => numbers.Sum(),
                AggregateFunction.Average => numbers.Average(),
                AggregateFunction.Min => numbers.Min(),
                AggregateFunction.Max => numbers.Max(),
                _ => null,
            };
            output.Rows.Add(new[] { (object?)group.Key, value });
        }

        return output;
    }
}

public sealed class RemoveDuplicatesStep : TransformStep
{
    public override string Describe() => "重複行を削除";

    public override DataFrame Apply(DataFrame input)
    {
        var output = input.Clone();
        output.Rows.Clear();
        var seen = new HashSet<string>();
        foreach (var row in input.Rows)
        {
            var key = string.Join("\u001F", row.Select(v => v?.ToString() ?? "\u0000"));
            if (seen.Add(key))
            {
                output.Rows.Add(row);
            }
        }

        return output;
    }
}

public sealed class DropMissingStep : TransformStep
{
    /// <summary>対象列。null の場合はいずれかの列が欠損している行を削除。</summary>
    public string? Column { get; set; }

    public override string Describe()
        => Column is null ? "欠損を含む行を削除" : $"{Column} が欠損している行を削除";

    public override DataFrame Apply(DataFrame input)
    {
        var output = input.Clone();
        output.Rows.Clear();
        if (Column is null)
        {
            output.Rows.AddRange(input.Rows.Where(row => row.All(v => v is not null)));
        }
        else
        {
            var index = input.GetColumnIndex(Column);
            output.Rows.AddRange(input.Rows.Where(row => row[index] is not null));
        }

        return output;
    }
}

public sealed class TransformException : Exception
{
    public TransformException(string message) : base(message)
    {
    }
}
