using DataInsight.Core.Import;
using DataInsight.Core.Insights;
using DataInsight.Core.Models;
using DataInsight.Core.Profiling;

namespace DataInsight.Core.Tests;

/// <summary>同梱サンプルデータで「取込→プロファイル→示唆」のデモが成立することを保証する統合テスト。</summary>
public class SampleDataTests
{
    private static string SamplesDir
    {
        get
        {
            var dir = AppContext.BaseDirectory;
            while (dir is not null && !Directory.Exists(Path.Combine(dir, "samples")))
            {
                dir = Path.GetDirectoryName(dir);
            }

            Assert.NotNull(dir);
            return Path.Combine(dir!, "samples");
        }
    }

    [Fact]
    public void 家計簿CSV_取込から示唆生成まで通る()
    {
        var result = new DataImporter().Import(Path.Combine(SamplesDir, "kakeibo_2026.csv"));
        var frame = result.Table;

        // 型推定
        Assert.Equal(ColumnType.DateTime, frame.Columns.Single(c => c.Name == "日付").Type);
        Assert.Equal(ColumnType.Integer, frame.Columns.Single(c => c.Name == "金額").Type);

        // 意図的に仕込んだ品質問題が検知される
        var profile = TableProfiler.Profile(frame);
        Assert.True(profile.DuplicateRowCount >= 1);
        Assert.True(profile.Columns.Single(c => c.Name == "金額").MissingCount >= 2);
        Assert.True(profile.Columns.Single(c => c.Name == "金額").TypeMismatchCount >= 1);

        // 示唆: 外れ値(248,000円のPC)と3月の急増が見つかる
        var insights = new InsightGenerator().Generate(frame);
        Assert.Contains(insights, i => i.Type == InsightType.Outlier);
        Assert.Contains(insights, i => i.Type == InsightType.Spike && i.Title.Contains("2026-03"));

        // 全示唆に説明と行動案が付く
        Assert.All(insights, i =>
        {
            Assert.False(string.IsNullOrWhiteSpace(i.Explanation));
            Assert.NotEmpty(ActionSuggester.Suggest(i));
        });
    }

    [Fact]
    public void 家計簿Excel_取込できる()
    {
        var result = new DataImporter().Import(Path.Combine(SamplesDir, "kakeibo_2026_q1.xlsx"));

        Assert.True(result.Table.RowCount > 50);
        Assert.Equal(ColumnType.DateTime, result.Table.Columns.Single(c => c.Name == "日付").Type);
    }

    [Fact]
    public void 健康記録JSON_相関の示唆が見つかる()
    {
        var result = new DataImporter().Import(Path.Combine(SamplesDir, "kenko_2026.json"));
        var insights = new InsightGenerator().Generate(result.Table);

        Assert.Contains(insights, i =>
            i.Type == InsightType.Correlation &&
            i.Columns.Contains("歩数") && i.Columns.Contains("消費カロリー"));
    }
}
