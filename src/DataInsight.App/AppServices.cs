using System.IO;
using DataInsight.App.Services;
using DataInsight.Core.Import;
using DataInsight.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DataInsight.App;

/// <summary>
/// Blazor UI から利用するアプリケーションサービスの登録。
/// WPF シェルと MAUI シェル（将来）で共有できるよう 1 箇所に集約する。
/// </summary>
public static class AppServices
{
    public static void Configure(IServiceCollection services)
    {
        var paths = new AppPaths();
        services.AddSingleton(paths);

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(new FileLoggerProvider(Path.Combine(paths.BaseDirectory, "logs")));
        });

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite($"Data Source={paths.DatabasePath}"));

        services.AddSingleton<AuthService>();
        services.AddSingleton<ProjectStore>();
        services.AddSingleton<AppState>();
        services.AddSingleton<IFilePicker, WpfFilePicker>();
        services.AddSingleton(sp => new DataImporter(sp.GetRequiredService<ILoggerFactory>()));
    }
}
