namespace DataInsight.Data;

public class UserEntity
{
    public int Id { get; set; }
    public required string UserName { get; set; }
    public required string PasswordHash { get; set; }
    public required string PasswordSalt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<ProjectEntity> Projects { get; set; } = new();
}

public class ProjectEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string Name { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public UserEntity? User { get; set; }
    public List<DatasetEntity> Datasets { get; set; } = new();
}

public class DatasetEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public required string Name { get; set; }
    public required string SourceFileName { get; set; }
    public required string SourceType { get; set; }
    public int RowCount { get; set; }

    /// <summary>列名と型（JSON）。スナップショット復元時の型情報。</summary>
    public string ColumnsJson { get; set; } = "[]";

    /// <summary>適用済み変換ステップの宣言的履歴（JSON）。</summary>
    public string TransformStepsJson { get; set; } = "[]";

    /// <summary>整形後データのスナップショット CSV への相対パス。</summary>
    public required string SnapshotPath { get; set; }

    public DateTime ImportedAt { get; set; } = DateTime.Now;

    public ProjectEntity? Project { get; set; }
    public List<InsightEntity> Insights { get; set; } = new();
}

public class InsightEntity
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public required string Type { get; set; }
    public required string Severity { get; set; }
    public required string Title { get; set; }
    public required string Explanation { get; set; }
    public string ColumnsJson { get; set; } = "[]";
    public string EvidenceJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DatasetEntity? Dataset { get; set; }
    public List<ActionItemEntity> Actions { get; set; } = new();
}

public class ActionItemEntity
{
    public int Id { get; set; }
    public int InsightId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public DateTime? DoneAt { get; set; }
    public int SortOrder { get; set; }

    public InsightEntity? Insight { get; set; }
}
