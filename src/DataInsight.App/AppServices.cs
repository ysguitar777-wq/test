using Microsoft.Extensions.DependencyInjection;

namespace DataInsight.App;

/// <summary>
/// Blazor UI から利用するアプリケーションサービスの登録。
/// WPF シェルと MAUI シェル（将来）で共有できるよう 1 箇所に集約する。
/// </summary>
public static class AppServices
{
    public static void Configure(IServiceCollection services)
    {
        // 各タスクの進行に合わせてここへ Core / Data のサービスを登録していく
    }
}
