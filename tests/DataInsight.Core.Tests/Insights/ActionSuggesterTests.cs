using DataInsight.Core.Insights;

namespace DataInsight.Core.Tests.Insights;

public class ActionSuggesterTests
{
    [Theory]
    [InlineData(InsightType.Outlier)]
    [InlineData(InsightType.Spike)]
    [InlineData(InsightType.Drop)]
    [InlineData(InsightType.CategoryImbalance)]
    [InlineData(InsightType.Correlation)]
    [InlineData(InsightType.CategoryDifference)]
    [InlineData(InsightType.MissingData)]
    public void 全ての示唆タイプに行動案がある(InsightType type)
    {
        var insight = new Insight
        {
            Type = type,
            Severity = InsightSeverity.Medium,
            Title = "テスト",
            Explanation = "テスト",
            Columns = new[] { "金額" },
        };

        var actions = ActionSuggester.Suggest(insight);

        Assert.NotEmpty(actions);
        Assert.All(actions, a =>
        {
            Assert.False(string.IsNullOrWhiteSpace(a.Title));
            Assert.False(string.IsNullOrWhiteSpace(a.Description));
        });
    }

    [Fact]
    public void 外れ値の行動案には対象列名が含まれる()
    {
        var insight = new Insight
        {
            Type = InsightType.Outlier,
            Severity = InsightSeverity.High,
            Title = "t",
            Explanation = "e",
            Columns = new[] { "金額" },
        };

        var actions = ActionSuggester.Suggest(insight);
        Assert.Contains("金額", actions[0].Title);
    }
}
