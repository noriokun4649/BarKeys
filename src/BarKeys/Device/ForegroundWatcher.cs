using System.Text;
using BarKeys.Interop;

namespace BarKeys.Device;

/// <summary>前面アプリの監視</summary>
public sealed class ForegroundWatcher : IDisposable
{
    private const int MaxPathLength = 1024;
    private const int MaxClassNameLength = 256;

    /// <summary>タスクバーと、隠れたトレイアイコンの一覧</summary>
    private static readonly string[] s_taskbarClasses =
    [
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland",
    ];

    /// <summary>GC による回収防止用の参照</summary>
    private readonly NativeMethods.WinEventProc _callback;
    private readonly nint _hook;

    public ForegroundWatcher()
    {
        _callback = (_, _, hwnd, _, _, _, _) => Notify(hwnd);
        _hook = NativeMethods.SetWinEventHook(
            NativeMethods.EventSystemForeground,
            NativeMethods.EventSystemForeground,
            0,
            _callback,
            0,
            0,
            NativeMethods.WinEventOutOfContext);
    }

    /// <summary>前面アプリの変更。引数は拡張子なしの実行ファイル名</summary>
    public event Action<string>? Changed;

    public void NotifyCurrent()
    {
        Notify(NativeMethods.GetForegroundWindow());
    }

    public void Dispose()
    {
        NativeMethods.UnhookWinEvent(_hook);
    }

    /// <summary>前面アプリの拡張子なしの実行ファイル名</summary>
    internal static string? GetForegroundApp()
    {
        return GetAppName(NativeMethods.GetForegroundWindow());
    }

    /// <summary>ウィンドウを持つアプリの拡張子なしの実行ファイル名</summary>
    internal static string? GetAppName(nint hwnd)
    {
        if (NativeMethods.GetWindowThreadProcessId(hwnd, out uint processId) == 0)
        {
            return null;
        }

        return GetProcessName(processId);
    }

    internal static string? GetProcessName(uint processId)
    {
        nint process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            var path = new StringBuilder(MaxPathLength);
            int size = path.Capacity;
            if (!NativeMethods.QueryFullProcessImageName(process, 0, path, ref size))
            {
                return null;
            }

            return Path.GetFileNameWithoutExtension(path.ToString());
        }
        finally
        {
            NativeMethods.CloseHandle(process);
        }
    }

    internal static string GetClassName(nint hwnd)
    {
        var name = new StringBuilder(MaxClassNameLength);
        _ = NativeMethods.GetClassName(hwnd, name, name.Capacity);
        return name.ToString();
    }

    /// <remarks>タスクバーの操作は、使用中のアプリの変更に含めない</remarks>
    private void Notify(nint hwnd)
    {
        uint threadId = NativeMethods.GetWindowThreadProcessId(hwnd, out uint processId);
        if (threadId == 0 || processId == Environment.ProcessId || s_taskbarClasses.Contains(GetClassName(hwnd)))
        {
            return;
        }

        if (GetProcessName(processId) is { } name)
        {
            Changed?.Invoke(name);
        }
    }
}
