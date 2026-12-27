using BarKeys.Interop;
using BarKeys.Model;

namespace BarKeys;

/// <summary>管理者としての実行の切り替え</summary>
/// <param name="options">今回の起動時の引数</param>
/// <param name="exit">アプリの終了処理</param>
public sealed class AdminSwitch(CommandLineOptions options, Action exit)
{
    private readonly AdminMode _mode = new(options.FolderPath);

    public bool IsEnabled => _mode.IsEnabled;

    /// <summary>自動起動の登録を変更してよいかどうか。試験用の設定での起動時は対象外</summary>
    private bool CanChangeAutoStart => !options.IsTest;

    /// <summary>設定の変更と、新しい権限での起動し直し</summary>
    public void SetEnabled(bool isEnabled)
    {
        if (isEnabled)
        {
            AdminMode.StartElevated(GetRestartArguments());
            _mode.SetEnabled(true);
            exit();
            return;
        }

        if (CanChangeAutoStart)
        {
            AutoStart.Convert(toAdmin: false);
        }

        _mode.SetEnabled(false);
        if (Elevation.IsElevated)
        {
            Elevation.StartAsUser([Environment.ProcessPath!, .. GetRestartArguments()], waitsForExit: false);
            exit();
        }
    }

    /// <summary>管理者での起動後の、自動起動の登録の方式の変更</summary>
    public void ConvertAutoStart()
    {
        if (CanChangeAutoStart && IsEnabled && Elevation.IsElevated)
        {
            AutoStart.Convert(toAdmin: true);
        }
    }

    private List<string> GetRestartArguments()
    {
        List<string> arguments = [CommandLineOptions.PreviousOption, $"{Environment.ProcessId}"];
        if (options.ConfigPath is not null)
        {
            arguments.AddRange([CommandLineOptions.ConfigOption, Path.GetFullPath(options.ConfigPath)]);
        }

        return arguments;
    }
}
