using DataInsight.Core.Models;
using MathNet.Numerics.Statistics;

namespace DataInsight.Core.Analysis;

public sealed class CategoryCount
{
    public required string Value { get; init; }
    public int Count { get; init; }
}

public sealed class ColumnStatistics
{
    public required string Name { get; init; }
    public ColumnType Type { get; init; }
    public int Count { get; init; }
    public int MissingCount { get; init; }
    public int UniqueCount { get; init; }

    // 数値列
    public double? Mean { get; init; }
    public double? Median { get; init; }
    public double? Variance { get; init; }
    public double? StdDev { get; init; }
    public double? Min { get; init; }
    public double? Max { get; init; }
    public double? Q1 { get; init; }
    public double? Q3 { get; init; }

    // 日付列
    public DateTime? MinDate { get; init; }
    public DateTime? MaxDate { get; init; }

    // カテゴリ（文字列/真偽）列
    public IReadOnlyList<CategoryCount> TopCategories { get; init; } = Array.Empty<CategoryCount>();
}

/// <summary>列ごとの基本統計を計算する。</summary>
public static class StatisticsCalculator
{
    public const int TopCategoryCount = 10;

    public static IReadOnlyList<ColumnStatistics> Calculate(DataFrame frame)
        => frame.Columns.Select(c => CalculateColumn(frame, c.Name)).ToList();

    public static ColumnStatistics CalculateColumn(DataFrame frame, string columnName)
    {
        var index = frame.GetColumnIndex(columnName);
        var column = frame.Columns[index];
        var values = frame.Rows.Select(r => r[index]).ToList();
        var nonNull = values.Where(v => v is not null).ToList();
        var unique = nonNull.Distinct().Count();

        double? mean = null, median = null, variance = null, stddev = null, min = null, max = null, q1 = null, q3 = null;
        DateTime? minDate = null, maxDate = null;
        IReadOnlyList<CategoryCount> top = Array.Empty<CategoryCount>();

        if (column.Type is ColumnType.Integer or ColumnType.Decimal)
        {
            var numbers = frame.GetNumericValues(columnName);
            if (numbers.Count > 0)
            {
                var array = numbers.ToArray();
                mean = array.Mean();
                median = array.Median();
                min = array.Minimum();
                max = array.Maximum();
                q1 = array.LowerQuartile();
                q3 = array.UpperQuartile();
                if (array.Length > 1)
                {
                    variance = array.Variance();
                    stddev = array.StandardDeviation();
                }
            }
        }
        else if (column.Type == ColumnType.DateTime)
        {
            var dates = nonNull.OfType<DateTime>().ToList();
            if (dates.Count > 0)
            {
                minDate = dates.Min();
                maxDate = dates.Max();
            }
        }
        else
        {
            top = nonNull
                .GroupBy(v => v!.ToString() ?? string.Empty)
                .Select(g => new CategoryCount { Value = g.Key, Count = g.Count() })
                .OrderByDescending(c => c.Count)
                .ThenBy(c => c.Value, StringComparer.Ordinal)
                .Take(TopCategoryCount)
                .ToList();
        }

        return new ColumnStatistics
        {
            Name = column.Name,
            Type = column.Type,
            Count = nonNull.Count,
            MissingCount = values.Count - nonNull.Count,
            UniqueCount = unique,
            Mean = mean,
            Median = median,
            Variance = variance,
            StdDev = stddev,
            Min = min,
            Max = max,
            Q1 = q1,
            Q3 = q3,
            MinDate = minDate,
            MaxDate = maxDate,
            TopCategories = top,
        };
    }
}
