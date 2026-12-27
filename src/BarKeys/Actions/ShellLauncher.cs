using System.ComponentModel;
using System.Diagnostics;
using BarKeys.Interop;

namespace BarKeys.Actions;

/// <summary>アプリ、ファイル、フォルダー、Web ページを開く処理</summary>
/// <remarks>管理者で実行中でも、開く相手は普段の権限にする</remarks>
internal static class ShellLauncher
{
    /// <exception cref="Win32Exception">開けない対象</exception>
    public static void Open(string target, string arguments = "")
    {
        if (!Elevation.IsElevated)
        {
            OpenDirectly(target, arguments);
            return;
        }

        int errorCode = Elevation.StartAsUser(
            [Environment.ProcessPath!, CommandLineOptions.OpenOption, target, arguments],
            waitsForExit: true);
        if (errorCode != 0)
        {
            throw new Win32Exception(errorCode);
        }
    }

    /// <summary>今の権限のままで開く処理</summary>
    public static void OpenDirectly(string target, string arguments)
    {
        var startInfo = new ProcessStartInfo(target)
        {
            UseShellExecute = true,
            Arguments = arguments,
        };
        if (File.Exists(target))
        {
            startInfo.WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(target));
        }

        using Process? process = Process.Start(startInfo);
    }
}
