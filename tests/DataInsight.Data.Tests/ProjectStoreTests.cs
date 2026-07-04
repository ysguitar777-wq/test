using DataInsight.Core.Insights;
using DataInsight.Core.Models;
using DataInsight.Core.Transforms;
using DataInsight.Data;

namespace DataInsight.Data.Tests;

public class ProjectStoreTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly ProjectStore _store;
    private readonly int _userId;

    public ProjectStoreTests()
    {
        _store = new ProjectStore(_db.ContextFactory, _db.Paths);
        var auth = new AuthService(_db.ContextFactory);
        _userId = auth.RegisterAsync("taro", "password1").GetAwaiter().GetResult().Id;
    }

    public void Dispose() => _db.Dispose();

    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Columns.Add(new ColumnInfo { Name = "割引率", Type = ColumnType.Decimal });
        frame.Columns.Add(new ColumnInfo { Name = "定期", Type = ColumnType.Boolean });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 1), "食費", 1200L, 0.1, true });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 2), "交通, 電車", null, 0.25, false });
        frame.Rows.Add(new object?[] { null, "娯楽\"引用\"", 800L, null, null });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 3), "食費", "不明", 0.0, true }); // 型不一致セル
        return frame;
    }

    private static Insight BuildInsight() => new()
    {
        Type = InsightType.Outlier,
        Severity = InsightSeverity.High,
        Title = "「金額」に外れ値",
        Explanation = "テスト用の説明",
        Columns = new[] { "金額" },
        Evidence = new Dictionary<string, string> { ["件数"] = "1" },
    };

    [Fact]
    public async Task プロジェクトの作成と一覧取得ができる()
    {
        await _store.CreateProjectAsync(_userId, "家計簿分析", "7月分");
        var projects = await _store.ListProjectsAsync(_userId);

        Assert.Single(projects);
        Assert.Equal("家計簿分析", projects[0].Name);
    }

    [Fact]
    public async Task データセット保存とスナップショット復元がラウンドトリップする()
    {
        var project = await _store.CreateProjectAsync(_userId, "家計簿分析");
        var frame = BuildFrame();
        var pipeline = new TransformPipeline(frame);
        pipeline.Apply(new RenameColumnStep { OldName = "割引率", NewName = "割引" });

        var dataset = await _store.SaveDatasetAsync(
            project.Id, "7月データ", "kakeibo.csv", "Csv",
            pipeline.Current, pipeline.SerializeSteps(), new[] { BuildInsight() });

        var reloaded = await _store.GetProjectAsync(project.Id);
        var restoredDataset = reloaded!.Datasets.Single();
        var restored = _store.LoadFrame(restoredDataset);

        Assert.Equal(4, restored.RowCount);
        Assert.Equal(pipeline.Current.Columns.Select(c => c.Name), restored.Columns.Select(c => c.Name));
        Assert.Equal(pipeline.Current.Columns.Select(c => c.Type), restored.Columns.Select(c => c.Type));
        Assert.Equal(new DateTime(2026, 7, 1), restored.Rows[0][0]);
        Assert.Equal("交通, 電車", restored.Rows[1][1]);
        Assert.Equal("娯楽\"引用\"", restored.Rows[2][1]);
        Assert.Null(restored.Rows[1][2]);
        Assert.Equal(1200L, restored.Rows[0][2]);
        Assert.Equal(0.25, restored.Rows[1][3]);
        Assert.Equal(true, restored.Rows[0][4]);
        Assert.Equal("不明", restored.Rows[3][2]); // 型不一致セルも保持

        // 変換履歴も復元できる
        var steps = TransformStep.DeserializeList(restoredDataset.TransformStepsJson);
        Assert.Single(steps);
        Assert.Contains("割引", steps[0].Describe());
    }

    [Fact]
    public async Task 示唆と行動リストが保存される()
    {
        var project = await _store.CreateProjectAsync(_userId, "p");
        await _store.SaveDatasetAsync(project.Id, "d", "f.csv", "Csv",
            BuildFrame(), "[]", new[] { BuildInsight() });

        var reloaded = await _store.GetProjectAsync(project.Id);
        var insight = reloaded!.Datasets.Single().Insights.Single();

        Assert.Equal("Outlier", insight.Type);
        Assert.NotEmpty(insight.Actions);
        Assert.All(insight.Actions, a => Assert.False(a.IsDone));
    }

    [Fact]
    public async Task 行動の完了状態を切り替えられる()
    {
        var project = await _store.CreateProjectAsync(_userId, "p");
        await _store.SaveDatasetAsync(project.Id, "d", "f.csv", "Csv",
            BuildFrame(), "[]", new[] { BuildInsight() });
        var reloaded = await _store.GetProjectAsync(project.Id);
        var action = reloaded!.Datasets.Single().Insights.Single().Actions.First();

        await _store.SetActionDoneAsync(action.Id, true);

        var after = await _store.GetProjectAsync(project.Id);
        var updated = after!.Datasets.Single().Insights.Single().Actions
            .Single(a => a.Id == action.Id);
        Assert.True(updated.IsDone);
        Assert.NotNull(updated.DoneAt);
    }

    [Fact]
    public async Task プロジェクト削除でスナップショットも消える()
    {
        var project = await _store.CreateProjectAsync(_userId, "p");
        var dataset = await _store.SaveDatasetAsync(project.Id, "d", "f.csv", "Csv",
            BuildFrame(), "[]", Array.Empty<Insight>());
        var snapshotPath = Path.Combine(_db.Paths.SnapshotDirectory, dataset.SnapshotPath);
        Assert.True(File.Exists(snapshotPath));

        await _store.DeleteProjectAsync(project.Id);

        Assert.False(File.Exists(snapshotPath));
        Assert.Empty(await _store.ListProjectsAsync(_userId));
    }
}
