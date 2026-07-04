using DataInsight.Core.Models;

namespace DataInsight.Core.Import;

public enum SourceType
{
    Csv,
    Excel,
    Json,
}

public sealed class ImportOptions
{
    /// <summary>読み込む最大行数。超過分は切り捨てて警告を返す（メモリ保護）。</summary>
    public int MaxRows { get; set; } = 200_000;

    /// <summary>型推定の成功率しきい値。</summary>
    public double TypeInferenceThreshold { get; set; } = 0.95;
}

public sealed class ImportResult
{
    public required DataFrame Table { get; init; }
    public required SourceType SourceType { get; init; }
    public required string SourceFileName { get; init; }
    public string? EncodingName { get; init; }
    public List<string> Warnings { get; } = new();
    public bool Truncated { get; set; }
}

public sealed class ImportException : Exception
{
    public ImportException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
