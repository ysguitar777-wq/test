using System.IO;
using System.Windows;

namespace DataInsight.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DataInsightDesktop", "logs");
                Directory.CreateDirectory(dir);
                File.AppendAllText(
                    Path.Combine(dir, $"app-{DateTime.Now:yyyyMMdd}.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [Critical] UnhandledException: {args.Exception}{Environment.NewLine}");
            }
            catch
            {
                // ログ出力自体の失敗でアプリを落とさない
            }

            MessageBox.Show(
                $"予期しないエラーが発生しました。\n{args.Exception.Message}",
                "Data Insight Desktop", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}
