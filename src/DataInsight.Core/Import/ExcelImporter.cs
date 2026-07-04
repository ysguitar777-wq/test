using System.Globalization;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DataInsight.Core.Import;

/// <summary>Excel (.xlsx) の取り込み。最初のワークシートの使用範囲を対象とし、1行目をヘッダーとみなす。</summary>
public sealed class ExcelImporter
{
    private readonly ILogger _logger;

    public ExcelImporter(ILogger<ExcelImporter>? logger = null)
    {
        _logger = logger ?? NullLogger<ExcelImporter>.Instance;
    }

    public ImportResult Import(string path, ImportOptions? options = null)
    {
        options ??= new ImportOptions();
        try
        {
            using var workbook = new XLWorkbook(path);
            var sheet = workbook.Worksheets.FirstOrDefault()
                        ?? throw new ImportException("ワークシートがありません。");
            var range = sheet.RangeUsed();
            if (range is null || range.RowCount() < 2)
            {
                throw new ImportException("データ行がありません（ヘッダー + 1 行以上が必要です）。");
            }

            var headerRow = range.Row(1);
            var columnCount = range.ColumnCount();
            var headers = new List<string>(columnCount);
            for (var c = 1; c <= columnCount; c++)
            {
                headers.Add(headerRow.Cell(c).GetString());
            }

            var rawRows = new List<string?[]>();
            var truncated = false;
            for (var r = 2; r <= range.RowCount(); r++)
            {
                if (rawRows.Count >= options.MaxRows)
                {
                    truncated = true;
                    break;
                }

                var row = new string?[columnCount];
                for (var c = 1; c <= columnCount; c++)
                {
                    row[c - 1] = CellToString(range.Row(r).Cell(c));
                }

                rawRows.Add(row);
            }

            var frame = RawTableBuilder.Build(headers, rawRows, options);
            var result = new ImportResult
            {
                Table = frame,
                SourceType = SourceType.Excel,
                SourceFileName = Path.GetFileName(path),
                Truncated = truncated,
            };
            if (truncated)
            {
                result.Warnings.Add($"行数が上限（{options.MaxRows:N0} 行）を超えたため、先頭 {options.MaxRows:N0} 行のみ読み込みました。");
            }

            _logger.LogInformation("Excel 取込完了: {File} sheet={Sheet} rows={Rows}", path, sheet.Name, frame.RowCount);
            return result;
        }
        catch (ImportException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excel 取込失敗: {File}", path);
            throw new ImportException($"Excel ファイルの読み込みに失敗しました: {ex.Message}", ex);
        }
    }

    private static string? CellToString(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        return cell.Value.Type switch
        {
            XLDataType.DateTime => cell.GetDateTime().ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            XLDataType.Number => cell.GetDouble().ToString("R", CultureInfo.InvariantCulture),
            XLDataType.Boolean => cell.GetBoolean() ? "true" : "false",
            XLDataType.TimeSpan => cell.GetTimeSpan().ToString(),
            _ => cell.GetString(),
        };
    }
}
