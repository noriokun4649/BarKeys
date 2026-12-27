using System.Drawing;
using System.Runtime.InteropServices;
using BarKeys.Interop;
using BarKeys.Model;

namespace BarKeys.Device;

/// <summary>ディスプレイの一覧と、表示先の決定</summary>
internal static class DisplayDevices
{
    private const string UnknownName = "名前のないディスプレイ";

    /// <summary>接続中のディスプレイ。取得できないときは空</summary>
    public static IReadOnlyList<DisplayDevice> GetAll()
    {
        if (DisplayInterop.GetDisplayConfigBufferSizes(DisplayInterop.OnlyActivePaths, out uint pathCount, out uint modeCount) != 0)
        {
            return [];
        }

        var paths = new DisplayInterop.DisplayPath[pathCount];
        var modes = new DisplayInterop.DisplayMode[modeCount];
        if (DisplayInterop.QueryDisplayConfig(DisplayInterop.OnlyActivePaths, ref pathCount, paths, ref modeCount, modes, 0) != 0)
        {
            return [];
        }

        return [.. paths.Take((int)pathCount).Select(Create).OfType<DisplayDevice>()];
    }

    /// <summary>設定に合う画面。未接続のときはメインのディスプレイ</summary>
    public static DisplayScreen? FindScreen(string display, IReadOnlyList<DisplayDevice> devices)
    {
        if (display == Settings.ActiveDisplay)
        {
            return DisplayScreen.FindByWindow(NativeMethods.GetForegroundWindow());
        }

        if (display == Settings.CursorDisplay)
        {
            return DisplayScreen.FindByCursor();
        }

        string? screenName = devices.FirstOrDefault(device => device.Id == display)?.ScreenName;
        IReadOnlyList<DisplayScreen> screens = DisplayScreen.GetAll();
        return screens.FirstOrDefault(screen => screen.DeviceName == screenName)
            ?? screens.FirstOrDefault(screen => screen.IsPrimary);
    }

    /// <summary>選択肢に表示する説明</summary>
    public static string Describe(DisplayDevice device)
    {
        DisplayScreen? screen = DisplayScreen.GetAll().FirstOrDefault(screen => screen.DeviceName == device.ScreenName);
        if (screen is null)
        {
            return device.Name;
        }

        Rectangle bounds = screen.Bounds;
        return $"{device.Name}({bounds.Width}×{bounds.Height})";
    }

    private static DisplayDevice? Create(DisplayInterop.DisplayPath path)
    {
        var source = new DisplayInterop.SourceDeviceName
        {
            Header = new DisplayInterop.DeviceInfoHeader
            {
                Type = DisplayInterop.DeviceInfoType.SourceName,
                Size = Marshal.SizeOf<DisplayInterop.SourceDeviceName>(),
                Adapter = path.Source.Adapter,
                Id = path.Source.Id,
            },
        };
        var target = new DisplayInterop.TargetDeviceName
        {
            Header = new DisplayInterop.DeviceInfoHeader
            {
                Type = DisplayInterop.DeviceInfoType.TargetName,
                Size = Marshal.SizeOf<DisplayInterop.TargetDeviceName>(),
                Adapter = path.Target.Adapter,
                Id = path.Target.Id,
            },
        };
        if (DisplayInterop.GetSourceName(ref source) != 0 || DisplayInterop.GetTargetName(ref target) != 0)
        {
            return null;
        }

        string name = target.FriendlyName;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = UnknownName;
        }

        return new DisplayDevice(target.DevicePath, source.DeviceName, name);
    }
}
