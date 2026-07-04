using DataInsight.Core.Models;
using DataInsight.Core.Profiling;

namespace DataInsight.Core.Tests.Profiling;

public class TableProfilerTests
{
    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Rows.Add(new object?[] { 100L, "食費" });
        frame.Rows.Add(new object?[] { null, "食費" });         // 欠損
        frame.Rows.Add(new object?[] { "不明", "交通" });        // 型不一致
        frame.Rows.Add(new object?[] { 100L, "食費" });          // 重複
        return frame;
    }

    [Fact]
    public void 欠損_型不一致_重複を検知できる()
    {
        var profile = TableProfiler.Profile(BuildFrame());

        Assert.Equal(4, profile.RowCount);
        Assert.Equal(1, profile.DuplicateRowCount);
        var amount = profile.Columns.Single(c => c.Name == "金額");
        Assert.Equal(1, amount.MissingCount);
        Assert.Equal(1, amount.TypeMismatchCount);
        Assert.True(profile.HasIssues);
    }

    [Fact]
    public void ユニーク数を数えられる()
    {
        var profile = TableProfiler.Profile(BuildFrame());
        var category = profile.Columns.Single(c => c.Name == "カテゴリ");
        Assert.Equal(2, category.UniqueCount);
    }

    [Fact]
    public void 問題がないデータはHasIssuesがfalse()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "n", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { 1L });
        frame.Rows.Add(new object?[] { 2L });

        Assert.False(TableProfiler.Profile(frame).HasIssues);
    }
}
