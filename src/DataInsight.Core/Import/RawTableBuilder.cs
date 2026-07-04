using DataInsight.Core.Models;

namespace DataInsight.Core.Import;

/// <summary>
/// 「ヘッダー + 文字列の行データ」から型推定を通して DataFrame を組み立てる共通処理。
/// </summary>
internal static class RawTableBuilder
{
    public static DataFrame Build(IReadOnlyList<string> headers, List<string?[]> rawRows, ImportOptions options)
    {
        var frame = new DataFrame();
        var usedNames = new HashSet<string>();
        for (var i = 0; i < headers.Count; i++)
        {
            var name = string.IsNullOrWhiteSpace(headers[i]) ? $"列{i + 1}" : headers[i].Trim();
            var unique = name;
            var suffix = 2;
            while (!usedNames.Add(unique))
            {
                unique = $"{name}_{suffix++}";
            }

            frame.Columns.Add(new ColumnInfo { Name = unique });
        }

        for (var col = 0; col < frame.ColumnCount; col++)
        {
            var c = col;
            frame.Columns[col].Type = TypeInference.InferType(
                rawRows.Select(r => c < r.Length ? r[c] : null),
                options.TypeInferenceThreshold);
        }

        foreach (var raw in rawRows)
        {
            var row = new object?[frame.ColumnCount];
            for (var col = 0; col < frame.ColumnCount; col++)
            {
                var value = col < raw.Length ? raw[col] : null;
                row[col] = TypeInference.ConvertCell(value, frame.Columns[col].Type);
            }

            frame.Rows.Add(row);
        }

        return frame;
    }
}
