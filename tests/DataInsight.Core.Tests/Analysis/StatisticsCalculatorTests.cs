using DataInsight.Core.Analysis;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Analysis;

public class StatisticsCalculatorTests
{
    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        object?[][] rows =
        {
            new object?[] { 100L, "食費", new DateTime(2026, 1, 1) },
            new object?[] { 200L, "食費", new DateTime(2026, 1, 15) },
            new object?[] { 300L, "交通", new DateTime(2026, 2, 1) },
            new object?[] { 400L, "食費", null },
            new object?[] { null, "娯楽", new DateTime(2026, 3, 1) },
        };
        frame.Rows.AddRange(rows);
        return frame;
    }

    [Fact]
    public void 数値列の統計を計算できる()
    {
        var stats = StatisticsCalculator.CalculateColumn(BuildFrame(), "金額");

        Assert.Equal(4, stats.Count);
        Assert.Equal(1, stats.MissingCount);
        Assert.Equal(250.0, stats.Mean);
        Assert.Equal(250.0, stats.Median);
        Assert.Equal(100.0, stats.Min);
        Assert.Equal(400.0, stats.Max);
        Assert.NotNull(stats.Variance);
        Assert.NotNull(stats.StdDev);
    }

    [Fact]
    public void カテゴリ列は上位カテゴリを返す()
    {
        var stats = StatisticsCalculator.CalculateColumn(BuildFrame(), "カテゴリ");

        Assert.Equal(3, stats.UniqueCount);
        Assert.Equal("食費", stats.TopCategories[0].Value);
        Assert.Equal(3, stats.TopCategories[0].Count);
    }

    [Fact]
    public void 日付列は期間を返す()
    {
        var stats = StatisticsCalculator.CalculateColumn(BuildFrame(), "日付");

        Assert.Equal(new DateTime(2026, 1, 1), stats.MinDate);
        Assert.Equal(new DateTime(2026, 3, 1), stats.MaxDate);
    }

    [Fact]
    public void 全列の統計を一括計算できる()
    {
        var all = StatisticsCalculator.Calculate(BuildFrame());
        Assert.Equal(3, all.Count);
    }
}
