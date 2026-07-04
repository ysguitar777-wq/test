using DataInsight.Core.Analysis;

namespace DataInsight.App.Services;

/// <summary>
/// ECharts のオプションオブジェクトを組み立てる。
/// 色は検証済みのカテゴリカルパレット（参照パレット準拠）を固定順で使用する。
/// </summary>
public static class ChartOptions
{
    private const string Series1 = "#2a78d6";
    private const string GridLine = "#e2e8f0";
    private const string AxisText = "#64748b";

    private static object BaseAxisLabel => new { color = AxisText, fontSize = 11 };

    private static object ValueAxis(string? name = null) => new
    {
        type = "value",
        name,
        axisLabel = BaseAxisLabel,
        splitLine = new { lineStyle = new { color = GridLine } },
    };

    /// <summary>横棒: カテゴリ別合計（カテゴリ名が長い日本語でも読めるよう横向き）。</summary>
    public static object Bar(IReadOnlyList<ChartSeriesPoint> points, string valueName)
    {
        var ordered = points.Reverse().ToList(); // 値の大きい順が上に来るように反転
        return new
        {
            color = new[] { Series1 },
            tooltip = new { trigger = "axis", axisPointer = new { type = "shadow" } },
            grid = new { left = 8, right = 24, top = 8, bottom = 8, containLabel = true },
            xAxis = ValueAxis(),
            yAxis = new
            {
                type = "category",
                data = ordered.Select(p => p.Label).ToArray(),
                axisLabel = BaseAxisLabel,
            },
            series = new object[]
            {
                new
                {
                    name = valueName,
                    type = "bar",
                    data = ordered.Select(p => Math.Round(p.Value, 2)).ToArray(),
                    barMaxWidth = 18,
                    itemStyle = new { borderRadius = new[] { 0, 4, 4, 0 } },
                },
            },
        };
    }

    /// <summary>折れ線: 時系列合計。</summary>
    public static object Line(IReadOnlyList<ChartSeriesPoint> points, string valueName)
        => new
        {
            color = new[] { Series1 },
            tooltip = new { trigger = "axis" },
            grid = new { left = 8, right = 24, top = 24, bottom = 8, containLabel = true },
            xAxis = new
            {
                type = "category",
                boundaryGap = false,
                data = points.Select(p => p.Label).ToArray(),
                axisLabel = BaseAxisLabel,
            },
            yAxis = ValueAxis(),
            series = new object[]
            {
                new
                {
                    name = valueName,
                    type = "line",
                    data = points.Select(p => Math.Round(p.Value, 2)).ToArray(),
                    showSymbol = false,
                    lineStyle = new { width = 2 },
                },
            },
        };

    /// <summary>ヒストグラム: 数値列の分布。</summary>
    public static object Histogram(IReadOnlyList<ChartSeriesPoint> bins, string columnName)
        => new
        {
            color = new[] { Series1 },
            tooltip = new { trigger = "axis", axisPointer = new { type = "shadow" } },
            grid = new { left = 8, right = 24, top = 24, bottom = 8, containLabel = true },
            xAxis = new
            {
                type = "category",
                data = bins.Select(b => b.Label).ToArray(),
                axisLabel = new { color = AxisText, fontSize = 10, rotate = 45 },
            },
            yAxis = ValueAxis("件数"),
            series = new object[]
            {
                new
                {
                    name = columnName,
                    type = "bar",
                    data = bins.Select(b => b.Value).ToArray(),
                    barCategoryGap = "2px",
                    itemStyle = new { borderRadius = new[] { 4, 4, 0, 0 } },
                },
            },
        };

    /// <summary>散布図: 数値×数値。</summary>
    public static object Scatter(IReadOnlyList<ScatterPoint> points, string xName, string yName)
        => new
        {
            color = new[] { Series1 },
            tooltip = new { trigger = "item" },
            grid = new { left = 8, right = 24, top = 24, bottom = 8, containLabel = true },
            xAxis = ValueAxis(xName),
            yAxis = ValueAxis(yName),
            series = new object[]
            {
                new
                {
                    type = "scatter",
                    data = points.Select(p => new[] { Math.Round(p.X, 4), Math.Round(p.Y, 4) }).ToArray(),
                    symbolSize = 8,
                    itemStyle = new { opacity = 0.65 },
                },
            },
        };
}
