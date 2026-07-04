using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DataInsight.Core.Import;

/// <summary>
/// JSON の取り込み。「オブジェクトの配列」を表とみなす。
/// ルートがオブジェクトの場合は、最初に見つかった「オブジェクト配列」のプロパティを利用する。
/// ネストしたオブジェクト/配列のプロパティはスキップし、警告を返す。
/// </summary>
public sealed class JsonImporter
{
    private readonly ILogger _logger;

    public JsonImporter(ILogger<JsonImporter>? logger = null)
    {
        _logger = logger ?? NullLogger<JsonImporter>.Instance;
    }

    public ImportResult Import(string path, ImportOptions? options = null)
    {
        options ??= new ImportOptions();
        try
        {
            var encoding = EncodingDetector.DetectFromFile(path);
            using var document = JsonDocument.Parse(File.ReadAllText(path, encoding));

            var array = FindRecordArray(document.RootElement)
                        ?? throw new ImportException("表形式に変換できる「オブジェクトの配列」が見つかりません。");

            var headers = new List<string>();
            var skippedNested = new HashSet<string>();
            var rawRecords = new List<Dictionary<string, string?>>();
            var truncated = false;

            foreach (var element in array.EnumerateArray())
            {
                if (rawRecords.Count >= options.MaxRows)
                {
                    truncated = true;
                    break;
                }

                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var record = new Dictionary<string, string?>();
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        skippedNested.Add(property.Name);
                        continue;
                    }

                    if (!headers.Contains(property.Name))
                    {
                        headers.Add(property.Name);
                    }

                    record[property.Name] = ValueToString(property.Value);
                }

                rawRecords.Add(record);
            }

            if (headers.Count == 0)
            {
                throw new ImportException("取り込める列がありません。");
            }

            var rawRows = rawRecords
                .Select(rec => headers.Select(h => rec.GetValueOrDefault(h)).ToArray())
                .ToList();

            var frame = RawTableBuilder.Build(headers, rawRows, options);
            var result = new ImportResult
            {
                Table = frame,
                SourceType = SourceType.Json,
                SourceFileName = Path.GetFileName(path),
                EncodingName = encoding.WebName,
                Truncated = truncated,
            };
            if (skippedNested.Count > 0)
            {
                result.Warnings.Add($"ネストしたプロパティはスキップしました: {string.Join(", ", skippedNested)}");
            }

            if (truncated)
            {
                result.Warnings.Add($"行数が上限（{options.MaxRows:N0} 行）を超えたため、先頭 {options.MaxRows:N0} 行のみ読み込みました。");
            }

            _logger.LogInformation("JSON 取込完了: {File} rows={Rows}", path, frame.RowCount);
            return result;
        }
        catch (ImportException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON パース失敗: {File}", path);
            throw new ImportException($"JSON の解析に失敗しました: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JSON 取込失敗: {File}", path);
            throw new ImportException($"JSON ファイルの読み込みに失敗しました: {ex.Message}", ex);
        }
    }

    private static JsonElement? FindRecordArray(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root;
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in root.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array &&
                    property.Value.EnumerateArray().Any(e => e.ValueKind == JsonValueKind.Object))
                {
                    return property.Value;
                }
            }
        }

        return null;
    }

    private static string? ValueToString(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number => value.GetDouble().ToString("R", CultureInfo.InvariantCulture),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => null,
    };
}
