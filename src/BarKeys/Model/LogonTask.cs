using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;
using BarKeys.Interop;

namespace BarKeys.Model;

/// <summary>サインイン時に管理者で起動する、Windows のタスク</summary>
/// <remarks>自動起動のたびに確認画面を出さないための方式</remarks>
internal static class LogonTask
{
    private const string ToolName = "schtasks.exe";
    private const string ElevateVerb = "runas";

    /// <summary>通常の優先度。省略時は通常より低い値</summary>
    private const int NormalPriority = 5;

    /// <summary>インストーラと共通の名前</summary>
    private static readonly string s_name = $"{AppInfo.Name}-{Environment.UserName}";

    public static bool Exists()
    {
        return Run(["/Query", "/TN", s_name], isElevationNeeded: false) == 0;
    }

    public static void Create()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            File.WriteAllText(path, CreateDefinition(Environment.ProcessPath!, GetUserId()), Encoding.Unicode);
            ThrowIfFailed(Run(["/Create", "/TN", s_name, "/XML", path, "/F"], isElevationNeeded: true));
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static void Delete()
    {
        ThrowIfFailed(Run(["/Delete", "/TN", s_name, "/F"], isElevationNeeded: true));
    }

    /// <summary>電源の状態と経過時間で止まらないタスクの定義</summary>
    internal static string CreateDefinition(string programPath, string userId)
    {
        return $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Triggers>
                <LogonTrigger><UserId>{SecurityElement.Escape(userId)}</UserId></LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{SecurityElement.Escape(userId)}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>{NormalPriority}</Priority>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{SecurityElement.Escape(programPath)}</Command>
                  <Arguments>{CommandLineOptions.TrayOption}</Arguments>
                </Exec>
              </Actions>
            </Task>
            """;
    }

    private static string GetUserId()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User!.Value;
    }

    private static int Run(IEnumerable<string> arguments, bool isElevationNeeded)
    {
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, ToolName))
        {
            CreateNoWindow = true,
        };
        if (isElevationNeeded && !Elevation.IsElevated)
        {
            startInfo.UseShellExecute = true;
            startInfo.Verb = ElevateVerb;
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
        }

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo) ?? throw new Win32Exception();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static void ThrowIfFailed(int exitCode)
    {
        if (exitCode != 0)
        {
            throw new InvalidOperationException("管理者での自動起動を設定できませんでした。");
        }
    }
}
