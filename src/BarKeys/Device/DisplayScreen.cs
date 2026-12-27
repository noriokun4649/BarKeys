using System.Drawing;
using System.Runtime.InteropServices;
using BarKeys.Interop;

namespace BarKeys.Device;

/// <summary>画面の位置と大きさ</summary>
/// <param name="DeviceName">Windows が割り当てる画面の名前</param>
/// <param name="Bounds">画面全体の範囲</param>
/// <param name="WorkingArea">タスクバーを除く範囲</param>
/// <param name="IsPrimary">メインのディスプレイ</param>
/// <param name="EffectiveDpi">Windows の拡大率に基づく、1インチあたりの画素数</param>
/// <param name="RawDpi">画面の実寸に基づく、1インチあたりの画素数。不明のときは0</param>
internal sealed record DisplayScreen(
    string DeviceName,
    Rectangle Bounds,
    Rectangle WorkingArea,
    bool IsPrimary,
    uint EffectiveDpi,
    uint RawDpi)
{
    public static IReadOnlyList<DisplayScreen> GetAll()
    {
        var screens = new List<DisplayScreen>();
        DisplayInterop.EnumDisplayMonitors(
            0,
            0,
            (monitor, _, _, _) =>
            {
                if (Create(monitor) is { } screen)
                {
                    screens.Add(screen);
                }

                return true;
            },
            0);
        return screens;
    }

    public static DisplayScreen? FindByWindow(nint window)
    {
        return Create(DisplayInterop.MonitorFromWindow(window, DisplayInterop.DefaultToNearest));
    }

    public static DisplayScreen? FindByCursor()
    {
        NativeMethods.GetCursorPos(out NativeMethods.ScreenPoint point);
        return Create(DisplayInterop.MonitorFromPoint(point, DisplayInterop.DefaultToNearest));
    }

    private static DisplayScreen? Create(nint monitor)
    {
        var info = new DisplayInterop.MonitorInfo { Size = Marshal.SizeOf<DisplayInterop.MonitorInfo>() };
        if (!DisplayInterop.GetMonitorInfo(monitor, ref info))
        {
            return null;
        }

        return new DisplayScreen(
            info.DeviceName,
            info.Bounds.ToRectangle(),
            info.WorkingArea.ToRectangle(),
            (info.Flags & DisplayInterop.PrimaryMonitor) != 0,
            GetDpi(monitor, DisplayInterop.EffectiveDpi),
            GetDpi(monitor, DisplayInterop.RawDpi));
    }

    private static uint GetDpi(nint monitor, int type)
    {
        if (DisplayInterop.GetDpiForMonitor(monitor, type, out uint dpi, out _) != 0)
        {
            return 0;
        }

        return dpi;
    }
}
