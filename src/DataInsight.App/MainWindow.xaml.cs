using System.Windows;
using DataInsight.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DataInsight.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif
        AppServices.Configure(services);
        var provider = services.BuildServiceProvider();
        DatabaseInitializer.EnsureCreated(provider.GetRequiredService<IDbContextFactory<AppDbContext>>());
        Resources.Add("services", provider);

        InitializeComponent();
    }
}
