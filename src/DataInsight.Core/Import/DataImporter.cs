using Microsoft.Extensions.Logging;

namespace DataInsight.Core.Import;

/// <summary>拡張子に応じて適切なインポータへ振り分けるファサード。</summary>
public sealed class DataImporter
{
    private readonly CsvImporter _csv;
    private readonly ExcelImporter _excel;
    private readonly JsonImporter _json;

    public DataImporter(ILoggerFactory? loggerFactory = null)
    {
        _csv = new CsvImporter(loggerFactory?.CreateLogger<CsvImporter>());
        _excel = new ExcelImporter(loggerFactory?.CreateLogger<ExcelImporter>());
        _json = new JsonImporter(loggerFactory?.CreateLogger<JsonImporter>());
    }

    public static readonly string[] SupportedExtensions = { ".csv", ".tsv", ".txt", ".xlsx", ".json" };

    public ImportResult Import(string path, ImportOptions? options = null)
    {
        if (!File.Exists(path))
        {
            throw new ImportException($"ファイルが見つかりません: {path}");
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".csv" or ".tsv" or ".txt" => _csv.Import(path, options),
            ".xlsx" => _excel.Import(path, options),
            ".json" => _json.Import(path, options),
            _ => throw new ImportException($"未対応のファイル形式です: {ext}（対応形式: CSV / TSV / XLSX / JSON）"),
        };
    }
}
