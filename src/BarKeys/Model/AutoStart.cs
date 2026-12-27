using Microsoft.Win32;

namespace BarKeys.Model;

/// <summary>Windows 起動時の自動起動の登録</summary>
/// <remarks>管理者としての実行が有効な間は、タスクでの登録</remarks>
public static class AutoStart
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsEnabled(bool asAdmin)
    {
        return HasRunKey() || (asAdmin && LogonTask.Exists());
    }

    public static void SetEnabled(bool isEnabled, bool asAdmin)
    {
        if (asAdmin)
        {
            SetTask(isEnabled);
            SetRunKey(false);
            return;
        }

        SetRunKey(isEnabled);
    }

    /// <summary>管理者としての実行の切り替えに合わせた、登録の方式の変更</summary>
    public static void Convert(bool toAdmin)
    {
        if (toAdmin && HasRunKey())
        {
            SetEnabled(true, asAdmin: true);
        }
        else if (!toAdmin && LogonTask.Exists())
        {
            LogonTask.Delete();
            SetRunKey(true);
        }
    }

    private static void SetTask(bool isEnabled)
    {
        if (isEnabled)
        {
            LogonTask.Create();
        }
        else if (LogonTask.Exists())
        {
            LogonTask.Delete();
        }
    }

    private static bool HasRunKey()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(AppInfo.Name) is string;
    }

    private static void SetRunKey(bool isEnabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (isEnabled)
        {
            key.SetValue(AppInfo.Name, $"\"{Environment.ProcessPath}\" {CommandLineOptions.TrayOption}");
            return;
        }

        key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
    }
}
