using System.Drawing;
using BarKeys.Interop;

namespace BarKeys.Device;

/// <summary>全画面のアプリの検出</summary>
internal static class FullScreenDetector
{
    /// <summary>デスクトップの背景のウィンドウ</summary>
    private static readonly string[] s_desktopClasses = ["Progman", "WorkerW"];

    /// <summary>画面を覆うアプリの有無。手前に最大化されたウィンドウがあるときは対象外</summary>
    public static bool Exists(DisplayScreen screen)
    {
        bool isFound = false;

        // 手前から順の確認
        NativeMethods.EnumWindows(
            (window, _) =>
            {
                if (!IsVisibleApp(window))
                {
                    return true;
                }

                NativeMethods.GetWindowRect(window, out DisplayInterop.ScreenArea area);
                Rectangle bounds = area.ToRectangle();
                isFound = bounds.Contains(screen.Bounds) && !IsMaximized(window);
                return !isFound && !bounds.Contains(screen.WorkingArea);
            },
            0);
        return isFound;
    }

    private static bool IsVisibleApp(nint window)
    {
        if (!NativeMethods.IsWindowVisible(window)
            || NativeMethods.IsIconic(window)
            || NativeMethods.GetWindowTextLength(window) == 0)
        {
            return false;
        }

        // 画面全体に重なる、ほかのソフトの透明な表示の除外
        var styles = (NativeMethods.ExtendedWindowStyles)NativeMethods.GetWindowLongPtr(window, NativeMethods.GwlExStyle);
        if ((styles & (NativeMethods.ExtendedWindowStyles.Transparent | NativeMethods.ExtendedWindowStyles.ToolWindow)) != 0)
        {
            return false;
        }

        int result = NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmCloaked, out int cloaked, sizeof(int));
        return (result != 0 || cloaked == 0) && !s_desktopClasses.Contains(ForegroundWatcher.GetClassName(window));
    }

    /// <summary>タイトルバーを残した最大化の判定。タスクバーを自動で隠す設定での誤検出の防止</summary>
    private static bool IsMaximized(nint window)
    {
        nint style = NativeMethods.GetWindowLongPtr(window, NativeMethods.GwlStyle);
        return NativeMethods.IsZoomed(window) && (style & NativeMethods.CaptionStyle) == NativeMethods.CaptionStyle;
    }
}
