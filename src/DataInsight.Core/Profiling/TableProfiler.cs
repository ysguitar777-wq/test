using DataInsight.Core.Models;

namespace DataInsight.Core.Profiling;

public sealed class ColumnProfile
{
    public required string Name { get; init; }
    public ColumnType Type { get; init; }
    public int MissingCount { get; init; }
    public int TypeMismatchCount { get; init; }
    public int UniqueCount { get; init; }
}

public sealed class TableProfile
{
    public int RowCount { get; init; }
    public int DuplicateRowCount { get; init; }
    public required IReadOnlyList<ColumnProfile> Columns { get; init; }

    public bool HasIssues => DuplicateRowCount > 0 ||
                             Columns.Any(c => c.MissingCount > 0 || c.TypeMismatchCount > 0);
}

/// <summary>欠損・重複・型不一致を検知するプロファイラ。</summary>
public static class TableProfiler
{
    public static TableProfile Profile(DataFrame frame)
    {
        var columns = new List<ColumnProfile>(frame.ColumnCount);
        for (var c = 0; c < frame.ColumnCount; c++)
        {
            var column = frame.Columns[c];
            int missing = 0, mismatch = 0;
            var unique = new HashSet<object>();
            foreach (var row in frame.Rows)
            {
                var cell = row[c];
                if (cell is null)
                {
                    missing++;
                    continue;
                }

                if (IsMismatch(cell, column.Type))
                {
                    mismatch++;
                }

                unique.Add(cell);
            }

            columns.Add(new ColumnProfile
            {
                Name = column.Name,
                Type = column.Type,
                MissingCount = missing,
                TypeMismatchCount = mismatch,
                UniqueCount = unique.Count,
            });
        }

        return new TableProfile
        {
            RowCount = frame.RowCount,
            DuplicateRowCount = CountDuplicateRows(frame),
            Columns = columns,
        };
    }

    /// <summary>セルの実際の型が列型と食い違う場合に true（推定型へ変換できなかった元文字列など）。</summary>
    public static bool IsMismatch(object cell, ColumnType columnType) => columnType switch
    {
        ColumnType.Integer => cell is not long,
        ColumnType.Decimal => cell is not (double or long),
        ColumnType.DateTime => cell is not DateTime,
        ColumnType.Boolean => cell is not bool,
        _ => false,
    };

    private static int CountDuplicateRows(DataFrame frame)
    {
        var seen = new HashSet<string>();
        var duplicates = 0;
        foreach (var row in frame.Rows)
        {
            var key = string.Join("\u001F", row.Select(v => v?.ToString() ?? "\u0000"));
            if (!seen.Add(key))
            {
                duplicates++;
            }
        }

        return duplicates;
    }
}
