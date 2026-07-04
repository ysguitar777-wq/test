using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataInsight.Data.Tests;

/// <summary>一時ディレクトリ上の SQLite を使うテスト用フィクスチャ。</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("di-db").FullName;

    public TestDatabase()
    {
        Paths = new AppPaths(_dir);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={Paths.DatabasePath}")
            .Options;
        ContextFactory = new PooledDbContextFactory<AppDbContext>(options);
        DatabaseInitializer.EnsureCreated(ContextFactory);
    }

    public AppPaths Paths { get; }

    public IDbContextFactory<AppDbContext> ContextFactory { get; }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_dir, recursive: true);
    }
}
