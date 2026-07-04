using System.Text.Json;
using DataInsight.Core.Insights;
using DataInsight.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace DataInsight.Data;

/// <summary>
/// プロジェクト（データセット・示唆・行動リスト）の保存と復元。
/// データ本体はスナップショット CSV、メタ情報と履歴は SQLite に保存する。
/// </summary>
public class ProjectStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly AppPaths _paths;

    public ProjectStore(IDbContextFactory<AppDbContext> contextFactory, AppPaths paths)
    {
        _contextFactory = contextFactory;
        _paths = paths;
    }

    public async Task<List<ProjectEntity>> ListProjectsAsync(int userId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Projects
            .Where(p => p.UserId == userId)
            .Include(p => p.Datasets)
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync();
    }

    public async Task<ProjectEntity?> GetProjectAsync(int projectId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Projects
            .Include(p => p.Datasets)
            .ThenInclude(d => d.Insights)
            .ThenInclude(i => i.Actions.OrderBy(a => a.SortOrder))
            .FirstOrDefaultAsync(p => p.Id == projectId);
    }

    public async Task<ProjectEntity> CreateProjectAsync(int userId, string name, string description = "")
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("プロジェクト名を入力してください。", nameof(name));
        }

        await using var db = await _contextFactory.CreateDbContextAsync();
        var project = new ProjectEntity { UserId = userId, Name = name.Trim(), Description = description };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    public async Task DeleteProjectAsync(int projectId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        var project = await db.Projects.Include(p => p.Datasets).FirstOrDefaultAsync(p => p.Id == projectId);
        if (project is null)
        {
            return;
        }

        foreach (var dataset in project.Datasets)
        {
            var path = Path.Combine(_paths.SnapshotDirectory, dataset.SnapshotPath);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync();
    }

    /// <summary>整形後のデータセットと変換履歴、示唆・行動リストを一括保存する。</summary>
    public async Task<DatasetEntity> SaveDatasetAsync(
        int projectId,
        string name,
        string sourceFileName,
        string sourceType,
        DataFrame frame,
        string transformStepsJson,
        IReadOnlyList<Insight> insights)
    {
        var snapshotFullPath = _paths.NewSnapshotPath();
        SnapshotStore.Save(frame, snapshotFullPath);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var dataset = new DatasetEntity
        {
            ProjectId = projectId,
            Name = name,
            SourceFileName = sourceFileName,
            SourceType = sourceType,
            RowCount = frame.RowCount,
            ColumnsJson = SnapshotStore.SerializeColumns(frame),
            TransformStepsJson = transformStepsJson,
            SnapshotPath = Path.GetFileName(snapshotFullPath),
        };

        foreach (var insight in insights)
        {
            var entity = new InsightEntity
            {
                Type = insight.Type.ToString(),
                Severity = insight.Severity.ToString(),
                Title = insight.Title,
                Explanation = insight.Explanation,
                ColumnsJson = JsonSerializer.Serialize(insight.Columns, JsonOptions),
                EvidenceJson = JsonSerializer.Serialize(insight.Evidence, JsonOptions),
            };
            var order = 0;
            foreach (var action in ActionSuggester.Suggest(insight))
            {
                entity.Actions.Add(new ActionItemEntity
                {
                    Title = action.Title,
                    Description = action.Description,
                    SortOrder = order++,
                });
            }

            dataset.Insights.Add(entity);
        }

        db.Datasets.Add(dataset);
        var project = await db.Projects.FindAsync(projectId);
        if (project is not null)
        {
            project.UpdatedAt = DateTime.Now;
        }

        await db.SaveChangesAsync();
        return dataset;
    }

    /// <summary>スナップショットから DataFrame を復元する。</summary>
    public DataFrame LoadFrame(DatasetEntity dataset)
    {
        var path = Path.Combine(_paths.SnapshotDirectory, dataset.SnapshotPath);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"データスナップショットが見つかりません: {dataset.SnapshotPath}");
        }

        return SnapshotStore.Load(path, dataset.ColumnsJson);
    }

    public async Task SetActionDoneAsync(int actionId, bool isDone)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        var action = await db.ActionItems.FindAsync(actionId);
        if (action is null)
        {
            return;
        }

        action.IsDone = isDone;
        action.DoneAt = isDone ? DateTime.Now : null;
        await db.SaveChangesAsync();
    }

    public static IReadOnlyList<string> DeserializeColumns(string columnsJson)
        => JsonSerializer.Deserialize<List<string>>(columnsJson) ?? new List<string>();
}
