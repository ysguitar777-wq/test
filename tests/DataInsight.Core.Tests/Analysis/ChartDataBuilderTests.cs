using DataInsight.Core.Analysis;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Analysis;

public class ChartDataBuilderTests
{
    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { new DateTime(2026, 1, 5), "食費", 100L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 1, 20), "食費", 200L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 2, 5), "交通", 300L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 3, 25), "食費", 50L });
        return frame;
    }

    [Fact]
    public void カテゴリ別合計を降順で返す()
    {
        var points = ChartDataBuilder.CategoryTotals(BuildFrame(), "カテゴリ", "金額");

        Assert.Equal("食費", points[0].Label);
        Assert.Equal(350.0, points[0].Value);
        Assert.Equal("交通", points[1].Label);
    }

    [Fact]
    public void 期間が長い場合は月次で集計される()
    {
        var points = ChartDataBuilder.TimeSeries(BuildFrame(), "日付", "金額", out var period);

        Assert.Equal("月", period);
        Assert.Equal(3, points.Count);
        Assert.Equal("2026-01", points[0].Label);
        Assert.Equal(300.0, points[0].Value);
    }

    [Fact]
    public void 期間が短い場合は日次で集計される()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        frame.Columns.Add(new ColumnInfo { Name = "値", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { new DateTime(2026, 1, 1), 10L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 1, 2), 20L });

        ChartDataBuilder.TimeSeries(frame, "日付", "値", out var period);
        Assert.Equal("日", period);
    }

    [Fact]
    public void ヒストグラムのビン合計は値の件数と一致する()
    {
        var bins = ChartDataBuilder.Histogram(BuildFrame(), "金額", binCount: 5);
        Assert.Equal(4, bins.Sum(b => b.Value));
    }

    [Fact]
    public void 散布図は数値ペアの行のみを返す()
    {
        var frame = BuildFrame();
        frame.Columns.Add(new ColumnInfo { Name = "個数", Type = ColumnType.Integer });
        foreach (var row in frame.Rows)
        {
            // 列追加に合わせて行を拡張
        }

        var frame2 = new DataFrame();
        frame2.Columns.Add(new ColumnInfo { Name = "x", Type = ColumnType.Integer });
        frame2.Columns.Add(new ColumnInfo { Name = "y", Type = ColumnType.Integer });
        frame2.Rows.Add(new object?[] { 1L, 2L });
        frame2.Rows.Add(new object?[] { null, 3L });
        frame2.Rows.Add(new object?[] { 3L, 4L });

        var points = ChartDataBuilder.Scatter(frame2, "x", "y");
        Assert.Equal(2, points.Count);
    }
}
