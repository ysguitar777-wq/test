using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DataInsight.Core.Import;

/// <summary>CSV/TSV の取り込み。エンコーディングと区切り文字を推定する。</summary>
public sealed class CsvImporter
{
    private readonly ILogger _logger;

    public CsvImporter(ILogger<CsvImporter>? logger = null)
    {
        _logger = logger ?? NullLogger<CsvImporter>.Instance;
    }

    public ImportResult Import(string path, ImportOptions? options = null)
    {
        options ??= new ImportOptions();
        try
        {
            var encoding = EncodingDetector.DetectFromFile(path);
            var delimiter = DetectDelimiter(path, encoding);

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = delimiter,
                BadDataFound = null,
                MissingFieldFound = null,
                HeaderValidated = null,
                DetectColumnCountChanges = false,
                TrimOptions = TrimOptions.Trim,
            };

            using var reader = new StreamReader(path, encoding);
            using var csv = new CsvReader(reader, config);

            if (!csv.Read())
            {
                throw new ImportException("ファイルが空です。");
            }

            csv.ReadHeader();
            var headers = csv.HeaderRecord ?? throw new ImportException("ヘッダー行を読み取れません。");

            var rawRows = new List<string?[]>();
            var truncated = false;
            while (csv.Read())
            {
                if (rawRows.Count >= options.MaxRows)
                {
                    truncated = true;
                    break;
                }

                var row = new string?[headers.Length];
                for (var i = 0; i < headers.Length; i++)
                {
                    row[i] = csv.TryGetField<string>(i, out var value) ? value : null;
                }

                rawRows.Add(row);
            }

            var frame = RawTableBuilder.Build(headers, rawRows, options);
            var result = new ImportResult
            {
                Table = frame,
                SourceType = SourceType.Csv,
                SourceFileName = Path.GetFileName(path),
                EncodingName = encoding.WebName,
                Truncated = truncated,
            };
            if (truncated)
            {
                result.Warnings.Add($"行数が上限（{options.MaxRows:N0} 行）を超えたため、先頭 {options.MaxRows:N0} 行のみ読み込みました。");
            }

            _logger.LogInformation("CSV 取込完了: {File} rows={Rows} encoding={Encoding} delimiter={Delimiter}",
                path, frame.RowCount, encoding.WebName, delimiter == "\t" ? "TAB" : delimiter);
            return result;
        }
        catch (ImportException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CSV 取込失敗: {File}", path);
            throw new ImportException($"CSV ファイルの読み込みに失敗しました: {ex.Message}", ex);
        }
    }

    private static string DetectDelimiter(string path, System.Text.Encoding encoding)
    {
        using var reader = new StreamReader(path, encoding);
        var firstLine = reader.ReadLine() ?? string.Empty;
        var candidates = new[] { ",", "\t", ";" };
        return candidates.MaxBy(c => firstLine.Count(ch => ch.ToString() == c)) ?? ",";
    }
}
