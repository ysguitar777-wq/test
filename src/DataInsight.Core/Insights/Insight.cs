namespace DataInsight.Core.Insights;

public enum InsightType
{
    Outlier,            // 外れ値
    Spike,              // 急増
    Drop,               // 急減
    CategoryImbalance,  // 特定カテゴリへの偏り
    Correlation,        // 相関が強い候補
    CategoryDifference, // カテゴリ間の差分
    MissingData,        // 欠損の多さ
}

public enum InsightSeverity
{
    Low,
    Medium,
    High,
}

public sealed class Insight
{
    public required InsightType Type { get; init; }
    public required InsightSeverity Severity { get; init; }

    /// <summary>一覧に表示する短いタイトル。</summary>
    public required string Title { get; init; }

    /// <summary>「なぜそれが示唆と言えるか」の短い説明。</summary>
    public required string Explanation { get; init; }

    /// <summary>関係する列名。</summary>
    public IReadOnlyList<string> Columns { get; init; } = Array.Empty<string>();

    /// <summary>根拠となる数値（UI 表示・保存用）。</summary>
    public IReadOnlyDictionary<string, string> Evidence { get; init; }
        = new Dictionary<string, string>();

    public static string TypeLabel(InsightType type) => type switch
    {
        InsightType.Outlier => "外れ値",
        InsightType.Spike => "急増",
        InsightType.Drop => "急減",
        InsightType.CategoryImbalance => "偏り",
        InsightType.Correlation => "相関",
        InsightType.CategoryDifference => "カテゴリ差",
        InsightType.MissingData => "欠損",
        _ => type.ToString(),
    };
}
