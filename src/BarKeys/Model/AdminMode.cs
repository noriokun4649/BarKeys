using System.ComponentModel;
using System.Diagnostics;
using BarKeys.Interop;

namespace BarKeys.Model;

/// <summary>管理者としての実行の設定と、起動し直し</summary>
/// <remarks>PC ごとの設定のため、バックアップと編集履歴の対象外</remarks>
public sealed class AdminMode(string folderPath)
{
    /// <summary>確認画面での取り消し</summary>
    public const int CancelledError = 1223;

    private const string FileName = "run-as-admin";
    private const string ElevateVerb = "runas";

    private readonly string _path = Path.Combine(folderPath, FileName);

    public bool IsEnabled => File.Exists(_path);

    public void SetEnabled(bool isEnabled)
    {
        if (isEnabled)
        {
            Directory.CreateDirectory(folderPath);
            File.WriteAllText(_path, string.Empty);
            return;
        }

        File.Delete(_path);
    }

    /// <summary>管理者としての起動。確認画面の表示</summary>
    /// <exception cref="Win32Exception">確認画面での取り消しなどの失敗</exception>
    public static void StartElevated(IEnumerable<string> arguments)
    {
        var startInfo = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = true,
            Verb = ElevateVerb,
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process? process = Process.Start(startInfo);
    }

    /// <summary>設定に合わせた、起動時の管理者への切り替え</summary>
    /// <returns>切り替えの有無。取り消されたときは今の権限で続行</returns>
    public bool TrySwitchOnStart(IEnumerable<string> arguments)
    {
        if (!IsEnabled || Elevation.IsElevated || !Elevation.CanSwitch)
        {
            return false;
        }

        try
        {
            StartElevated(arguments);
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
