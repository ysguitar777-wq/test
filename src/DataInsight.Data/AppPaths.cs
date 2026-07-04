namespace DataInsight.Data;

/// <summary>アプリのローカルデータ配置。テストでは基点ディレクトリを差し替える。</summary>
public sealed class AppPaths
{
    public AppPaths(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataInsightDesktop");
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(SnapshotDirectory);
    }

    public string BaseDirectory { get; }

    public string DatabasePath => Path.Combine(BaseDirectory, "datainsight.db");

    public string SnapshotDirectory => Path.Combine(BaseDirectory, "snapshots");

    public string NewSnapshotPath() => Path.Combine(SnapshotDirectory, $"{Guid.NewGuid():N}.csv");
}
