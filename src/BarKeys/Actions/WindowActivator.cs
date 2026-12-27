using System.Runtime.InteropServices;
using BarKeys.Device;
using BarKeys.Interop;

namespace BarKeys.Actions;

/// <summary>起動済みのアプリの前面表示</summary>
internal static class WindowActivator
{
    private const string ProgramExtension = ".exe";
    private const string ShortcutExtension = ".lnk";

    /// <summary>前面化の完了待ちの時間</summary>
    private static readonly TimeSpan s_activationDelay = TimeSpan.FromMilliseconds(50);

    /// <returns>対象のウィンドウの有無</returns>
    public static bool TryActivate(string target)
    {
        if (GetProgramName(target) is not { } program || FindWindow(program) is not { } window)
        {
            return false;
        }

        Activate(window);
        return true;
    }

    /// <summary>対象の実行ファイル名(拡張子なし)。アプリ以外は null</summary>
    public static string? GetProgramName(string target)
    {
        string path = target;
        if (HasExtension(path, ShortcutExtension) && File.Exists(path))
        {
            path = ResolveShortcut(path);
        }

        if (HasExtension(path, ProgramExtension))
        {
            return Path.GetFileNameWithoutExtension(path);
        }

        return null;
    }

    private static bool HasExtension(string path, string extension)
    {
        return Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveShortcut(string path)
    {
        try
        {
            return ShortcutInterop.GetTargetPath(path);
        }
        catch (Exception exception) when (exception is COMException or IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private static nint? FindWindow(string program)
    {
        nint? found = null;
        NativeMethods.EnumWindows(
            (window, _) =>
            {
                if (IsAppWindow(window)
                    && string.Equals(ForegroundWatcher.GetAppName(window), program, StringComparison.OrdinalIgnoreCase))
                {
                    found = window;
                }

                return found is null;
            },
            0);
        return found;
    }

    /// <summary>タスクバーに並ぶ通常のウィンドウの判定</summary>
    private static bool IsAppWindow(nint window)
    {
        var styles = (NativeMethods.ExtendedWindowStyles)NativeMethods.GetWindowLongPtr(window, NativeMethods.GwlExStyle);
        return NativeMethods.IsWindowVisible(window)
            && NativeMethods.GetWindow(window, NativeMethods.GwOwner) == 0
            && NativeMethods.GetWindowTextLength(window) > 0
            && !styles.HasFlag(NativeMethods.ExtendedWindowStyles.ToolWindow)
            && !IsCloaked(window);
    }

    /// <summary>休止中のアプリなど、実際には見えないウィンドウの判定</summary>
    private static bool IsCloaked(nint window)
    {
        int result = NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmCloaked, out int cloaked, sizeof(int));
        return result == 0 && (cloaked & ~NativeMethods.DwmCloakedShell) != 0;
    }

    private static void Activate(nint window)
    {
        if (NativeMethods.IsIconic(window))
        {
            NativeMethods.ShowWindowAsync(window, NativeMethods.SwRestore);
        }

        if (NativeMethods.SetForegroundWindow(window))
        {
            return;
        }

        // 前面のアプリの入力状態を借りた前面化
        uint currentThread = NativeMethods.GetCurrentThreadId();
        uint foregroundThread = NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out _);
        bool isAttached = NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
        try
        {
            NativeMethods.SetForegroundWindow(window);
        }
        finally
        {
            if (isAttached)
            {
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }

        Thread.Sleep(s_activationDelay);
        if (NativeMethods.GetForegroundWindow() != window)
        {
            throw new InvalidOperationException("開いている画面を前面に出せませんでした。タスクバーから選んでください。");
        }
    }
}
