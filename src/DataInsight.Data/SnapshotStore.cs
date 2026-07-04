using System.Globalization;
using System.Text;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Data;

/// <summary>
/// 整形後 DataFrame のスナップショットを CSV ファイルとして保存/復元する。
/// 型情報は ColumnsJson として別途 DB に保存し、復元時に適用する。
/// </summary>
public static class SnapshotStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private sealed record ColumnDef(string Name, ColumnType Type);

    public static string SerializeColumns(DataFrame frame)
        => JsonSerializer.Serialize(frame.Columns.Select(c => new ColumnDef(c.Name, c.Type)), JsonOptions);

    public static void Save(DataFrame frame, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));
        foreach (var column in frame.Columns)
        {
            csv.WriteField(column.Name);
        }

        csv.NextRecord();
        foreach (var row in frame.Rows)
        {
            foreach (var cell in row)
            {
                csv.WriteField(CellToString(cell));
            }

            csv.NextRecord();
        }
    }

    public static DataFrame Load(string path, string columnsJson)
    {
        var defs = JsonSerializer.Deserialize<List<ColumnDef>>(columnsJson, JsonOptions)
                   ?? throw new InvalidOperationException("列定義を復元できません。");

        var frame = new DataFrame();
        frame.Columns.AddRange(defs.Select(d => new ColumnInfo { Name = d.Name, Type = d.Type }));

        using var reader = new StreamReader(path, Encoding.UTF8);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            BadDataFound = null,
            MissingFieldFound = null,
            HeaderValidated = null,
        });

        if (!csv.Read())
        {
            return frame;
        }

        csv.ReadHeader();
        while (csv.Read())
        {
            var row = new object?[frame.ColumnCount];
            for (var i = 0; i < frame.ColumnCount; i++)
            {
                var raw = csv.TryGetField<string>(i, out var value) ? value : null;
                row[i] = TypeInference.ConvertCell(raw, frame.Columns[i].Type);
            }

            frame.Rows.Add(row);
        }

        return frame;
    }

    /// <summary>ConvertCell で復元可能な、カルチャ非依存の文字列表現。</summary>
    private static string? CellToString(object? cell) => cell switch
    {
        null => null,
        long l => l.ToString(CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        _ => cell.ToString(),
    };
}
