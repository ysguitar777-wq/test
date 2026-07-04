using DataInsight.Core.Insights;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Insights;

public class InsightGeneratorTests
{
    private static DataFrame BuildHouseholdFrame()
    {
        // 家計簿風データ: 1〜3月の食費・交通費 + 3月に高額な外れ値 + 3月に支出急増
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });

        var random = new Random(42);
        for (var month = 1; month <= 2; month++)
        {
            for (var day = 1; day <= 20; day++)
            {
                frame.Rows.Add(new object?[]
                {
                    new DateTime(2026, month, day),
                    day % 4 == 0 ? "交通" : "食費",
                    (long)(800 + random.Next(400)),
                });
            }
        }

        // 3月: 支出が急増（高額行を多数追加）+ 明確な外れ値
        for (var day = 1; day <= 20; day++)
        {
            frame.Rows.Add(new object?[]
            {
                new DateTime(2026, 3, day),
                day % 4 == 0 ? "交通" : "食費",
                (long)(2500 + random.Next(400)),
            });
        }

        frame.Rows.Add(new object?[] { new DateTime(2026, 3, 21), "家電", 250000L });
        return frame;
    }

    [Fact]
    public void 外れ値の示唆が生成される()
    {
        var insights = new InsightGenerator().Generate(BuildHouseholdFrame());
        var outlier = insights.FirstOrDefault(i => i.Type == InsightType.Outlier);

        Assert.NotNull(outlier);
        Assert.Contains("金額", outlier.Columns);
        Assert.NotEmpty(outlier.Explanation);
        Assert.True(outlier.Evidence.ContainsKey("外れ値の例"));
    }

    [Fact]
    public void 急増の示唆が生成される()
    {
        var insights = new InsightGenerator().Generate(BuildHouseholdFrame());
        var spike = insights.FirstOrDefault(i => i.Type == InsightType.Spike);

        Assert.NotNull(spike);
        Assert.Contains("2026-03", spike.Title);
    }

    [Fact]
    public void カテゴリ偏りの示唆が生成される()
    {
        var insights = new InsightGenerator().Generate(BuildHouseholdFrame());
        var imbalance = insights.FirstOrDefault(i => i.Type == InsightType.CategoryImbalance);

        Assert.NotNull(imbalance);
        Assert.Contains("食費", imbalance.Title);
    }

    [Fact]
    public void 相関の示唆が生成される()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "歩数", Type = ColumnType.Integer });
        frame.Columns.Add(new ColumnInfo { Name = "消費カロリー", Type = ColumnType.Decimal });
        var random = new Random(1);
        for (var i = 0; i < 30; i++)
        {
            var steps = 3000 + random.Next(9000);
            frame.Rows.Add(new object?[] { (long)steps, steps * 0.04 + random.Next(30) });
        }

        var insights = new InsightGenerator().Generate(frame);
        var correlation = insights.FirstOrDefault(i => i.Type == InsightType.Correlation);

        Assert.NotNull(correlation);
        Assert.Equal(2, correlation.Columns.Count);
    }

    [Fact]
    public void カテゴリ差分の示唆が生成される()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        for (var i = 0; i < 10; i++)
        {
            frame.Rows.Add(new object?[] { "外食", (long)(3000 + i * 10) });
            frame.Rows.Add(new object?[] { "自炊", (long)(500 + i * 10) });
        }

        var insights = new InsightGenerator().Generate(frame);
        var diff = insights.FirstOrDefault(i => i.Type == InsightType.CategoryDifference);

        Assert.NotNull(diff);
        Assert.Contains("外食", diff.Explanation);
    }

    [Fact]
    public void 欠損の示唆が生成される()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "メモ", Type = ColumnType.String });
        for (var i = 0; i < 10; i++)
        {
            frame.Rows.Add(new object?[] { i < 4 ? null : $"メモ{i}" });
        }

        var insights = new InsightGenerator().Generate(frame);
        var missing = insights.FirstOrDefault(i => i.Type == InsightType.MissingData);

        Assert.NotNull(missing);
        Assert.Contains("40%", missing.Title);
    }

    [Fact]
    public void 問題のない小さなデータでは示唆が出ない()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "値", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { 1L });
        frame.Rows.Add(new object?[] { 2L });

        var insights = new InsightGenerator().Generate(frame);
        Assert.Empty(insights);
    }

    [Fact]
    public void 示唆は上限件数までに絞られる()
    {
        var insights = new InsightGenerator(new InsightGenerator.Options { MaxInsights = 3 })
            .Generate(BuildHouseholdFrame());
        Assert.True(insights.Count <= 3);
    }
}
