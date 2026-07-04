using DataInsight.Core.Models;

namespace DataInsight.Core.Analysis;

public sealed class ChartSeriesPoint
{
    public required string Label { get; init; }
    public double Value { get; init; }
}

public sealed class ScatterPoint
{
    public double X { get; init; }
    public double Y { get; init; }
}

/// <summary>グラフ描画用のデータ系列を組み立てる（描画ライブラリ非依存）。</summary>
public static class ChartDataBuilder
{
    /// <summary>カテゴリ列 × 数値列 → 棒グラフ用の集計（合計）。カテゴリは値の降順、上位 limit 件。</summary>
    public static IReadOnlyList<ChartSeriesPoint> CategoryTotals(
        DataFrame frame, string categoryColumn, string valueColumn, int limit = 20)
    {
        var catIndex = frame.GetColumnIndex(categoryColumn);
        var valIndex = frame.GetColumnIndex(valueColumn);
        return frame.Rows
            .Where(r => r[catIndex] is not null)
            .GroupBy(r => r[catIndex]!.ToString() ?? string.Empty)
            .Select(g => new ChartSeriesPoint
            {
                Label = g.Key,
                Value = g.Sum(r => ToDouble(r[valIndex]) ?? 0),
            })
            .OrderByDescending(p => p.Value)
            .Take(limit)
            .ToList();
    }

    /// <summary>日付列 × 数値列 → 折れ線用の期間集計。期間は日数レンジに応じて日/月を自動選択。</summary>
    public static IReadOnlyList<ChartSeriesPoint> TimeSeries(
        DataFrame frame, string dateColumn, string valueColumn, out string periodLabel)
    {
        var dateIndex = frame.GetColumnIndex(dateColumn);
        var valIndex = frame.GetColumnIndex(valueColumn);
        var points = frame.Rows
            .Where(r => r[dateIndex] is DateTime)
            .Select(r => (Date: (DateTime)r[dateIndex]!, Value: ToDouble(r[valIndex]) ?? 0))
            .ToList();

        if (points.Count == 0)
        {
            periodLabel = "日";
            return Array.Empty<ChartSeriesPoint>();
        }

        var span = points.Max(p => p.Date) - points.Min(p => p.Date);
        var byMonth = span.TotalDays > 62;
        periodLabel = byMonth ? "月" : "日";

        return points
            .GroupBy(p => byMonth
                ? new DateTime(p.Date.Year, p.Date.Month, 1)
                : p.Date.Date)
            .OrderBy(g => g.Key)
            .Select(g => new ChartSeriesPoint
            {
                Label = byMonth ? g.Key.ToString("yyyy-MM") : g.Key.ToString("yyyy-MM-dd"),
                Value = g.Sum(p => p.Value),
            })
            .ToList();
    }

    /// <summary>数値列 → ヒストグラム用のビン分割。</summary>
    public static IReadOnlyList<ChartSeriesPoint> Histogram(DataFrame frame, string column, int binCount = 20)
    {
        var values = frame.GetNumericValues(column);
        if (values.Count == 0)
        {
            return Array.Empty<ChartSeriesPoint>();
        }

        double min = values.Min(), max = values.Max();
        if (min == max)
        {
            return new[] { new ChartSeriesPoint { Label = Format(min), Value = values.Count } };
        }

        var width = (max - min) / binCount;
        var bins = new int[binCount];
        foreach (var v in values)
        {
            var bin = (int)Math.Min((v - min) / width, binCount - 1);
            bins[bin]++;
        }

        return bins.Select((count, i) => new ChartSeriesPoint
        {
            Label = $"{Format(min + width * i)}〜{Format(min + width * (i + 1))}",
            Value = count,
        }).ToList();
    }

    /// <summary>数値列 × 数値列 → 散布図の点集合（両方が数値の行のみ）。</summary>
    public static IReadOnlyList<ScatterPoint> Scatter(DataFrame frame, string xColumn, string yColumn, int limit = 5000)
    {
        var xIndex = frame.GetColumnIndex(xColumn);
        var yIndex = frame.GetColumnIndex(yColumn);
        var result = new List<ScatterPoint>();
        foreach (var row in frame.Rows)
        {
            var x = ToDouble(row[xIndex]);
            var y = ToDouble(row[yIndex]);
            if (x is not null && y is not null)
            {
                result.Add(new ScatterPoint { X = x.Value, Y = y.Value });
                if (result.Count >= limit)
                {
                    break;
                }
            }
        }

        return result;
    }

    internal static double? ToDouble(object? cell) => cell switch
    {
        long l => l,
        double d => d,
        _ => null,
    };

    private static string Format(double v) => Math.Abs(v) >= 100 ? v.ToString("N0") : v.ToString("0.##");
}
