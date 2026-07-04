using System.Windows;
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
        Resources.Add("services", services.BuildServiceProvider());

        InitializeComponent();
    }
}
