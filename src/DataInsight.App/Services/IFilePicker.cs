namespace DataInsight.App.Services;

/// <summary>ファイル選択ダイアログの抽象（MAUI 移行時に実装を差し替える）。</summary>
public interface IFilePicker
{
    string? PickFile(string filter);
}

public sealed class WpfFilePicker : IFilePicker
{
    public string? PickFile(string filter)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = filter };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
