using DataInsight.Core.Import;
using DataInsight.Core.Insights;
using DataInsight.Core.Profiling;
using DataInsight.Core.Transforms;
using DataInsight.Data;

namespace DataInsight.App.Services;

public enum AppScreen
{
    Login,
    Home,
    Wizard,
    ProjectDetail,
}

/// <summary>分析ウィザードの進行状態。</summary>
public sealed class WizardState
{
    public int Step { get; set; } = 1;
    public string? FilePath { get; set; }
    public ImportResult? Import { get; set; }
    public TransformPipeline? Pipeline { get; set; }
    public TableProfile? Profile { get; set; }
    public IReadOnlyList<Insight> Insights { get; set; } = Array.Empty<Insight>();
    public string ProjectName { get; set; } = string.Empty;
    public string DatasetName { get; set; } = string.Empty;
}

/// <summary>画面遷移とログインユーザーを保持するアプリ状態。</summary>
public sealed class AppState
{
    public UserEntity? CurrentUser { get; private set; }
    public AppScreen Screen { get; private set; } = AppScreen.Login;
    public WizardState? Wizard { get; private set; }
    public int? OpenProjectId { get; private set; }

    public event Action? Changed;

    public void SignIn(UserEntity user)
    {
        CurrentUser = user;
        Screen = AppScreen.Home;
        Notify();
    }

    public void SignOut()
    {
        CurrentUser = null;
        Wizard = null;
        OpenProjectId = null;
        Screen = AppScreen.Login;
        Notify();
    }

    public void GoHome()
    {
        Wizard = null;
        OpenProjectId = null;
        Screen = AppScreen.Home;
        Notify();
    }

    public void StartWizard()
    {
        Wizard = new WizardState();
        Screen = AppScreen.Wizard;
        Notify();
    }

    public void OpenProject(int projectId)
    {
        Wizard = null;
        OpenProjectId = projectId;
        Screen = AppScreen.ProjectDetail;
        Notify();
    }

    private void Notify() => Changed?.Invoke();
}
