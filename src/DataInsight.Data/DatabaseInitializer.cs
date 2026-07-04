using Microsoft.EntityFrameworkCore;

namespace DataInsight.Data;

public static class DatabaseInitializer
{
    /// <summary>SQLite データベースを作成する（MVP はマイグレーションなしの EnsureCreated 運用）。</summary>
    public static void EnsureCreated(IDbContextFactory<AppDbContext> contextFactory)
    {
        using var db = contextFactory.CreateDbContext();
        db.Database.EnsureCreated();
    }
}
