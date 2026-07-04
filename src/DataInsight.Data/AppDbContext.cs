using Microsoft.EntityFrameworkCore;

namespace DataInsight.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<ProjectEntity> Projects => Set<ProjectEntity>();
    public DbSet<DatasetEntity> Datasets => Set<DatasetEntity>();
    public DbSet<InsightEntity> Insights => Set<InsightEntity>();
    public DbSet<ActionItemEntity> ActionItems => Set<ActionItemEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>()
            .HasIndex(u => u.UserName)
            .IsUnique();

        modelBuilder.Entity<UserEntity>()
            .HasMany(u => u.Projects)
            .WithOne(p => p.User)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProjectEntity>()
            .HasMany(p => p.Datasets)
            .WithOne(d => d.Project)
            .HasForeignKey(d => d.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DatasetEntity>()
            .HasMany(d => d.Insights)
            .WithOne(i => i.Dataset)
            .HasForeignKey(i => i.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InsightEntity>()
            .HasMany(i => i.Actions)
            .WithOne(a => a.Insight)
            .HasForeignKey(a => a.InsightId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
