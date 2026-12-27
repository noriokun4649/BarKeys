using System.Drawing;
using System.Runtime.InteropServices;

namespace BarKeys.Interop;

/// <summary>ディスプレイの構成を調べる Win32 API の宣言</summary>
internal static class DisplayInterop
{
    internal const uint OnlyActivePaths = 2;
    internal const uint DefaultToNearest = 2;
    internal const uint PrimaryMonitor = 1;

    /// <summary>Windows の拡大率に基づく細かさ</summary>
    internal const int EffectiveDpi = 0;

    /// <summary>画面の実寸に基づく細かさ</summary>
    internal const int RawDpi = 2;

    [return: MarshalAs(UnmanagedType.Bool)]
    internal delegate bool MonitorProc(nint monitor, nint deviceContext, nint area, nint parameter);

    internal enum DeviceInfoType : uint
    {
        SourceName = 1,
        TargetName = 2,
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ScreenArea
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public readonly Rectangle ToRectangle()
        {
            return Rectangle.FromLTRB(Left, Top, Right, Bottom);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MonitorInfo
    {
        public int Size;
        public ScreenArea Bounds;
        public ScreenArea WorkingArea;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct AdapterId
    {
        public uint Low;
        public int High;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathSource
    {
        public AdapterId Adapter;
        public uint Id;
        public uint ModeIndex;
        public uint Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathTarget
    {
        public AdapterId Adapter;
        public uint Id;
        public uint ModeIndex;
        public uint OutputTechnology;
        public uint Rotation;
        public uint Scaling;
        public uint RefreshNumerator;
        public uint RefreshDenominator;
        public uint ScanLineOrdering;
        public int IsAvailable;
        public uint Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DisplayPath
    {
        public PathSource Source;
        public PathTarget Target;
        public uint Flags;
    }

    /// <summary>内容を使わないモード情報の領域</summary>
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    internal struct DisplayMode
    {
        public ulong Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceInfoHeader
    {
        public DeviceInfoType Type;
        public int Size;
        public AdapterId Adapter;
        public uint Id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SourceDeviceName
    {
        public DeviceInfoHeader Header;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct TargetDeviceName
    {
        public DeviceInfoHeader Header;
        public uint Flags;
        public uint OutputTechnology;
        public ushort ManufacturerId;
        public ushort ProductId;
        public uint ConnectorInstance;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string FriendlyName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DevicePath;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumDisplayMonitors(nint deviceContext, nint area, MonitorProc callback, nint parameter);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    internal static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll")]
    internal static extern nint MonitorFromPoint(NativeMethods.ScreenPoint point, uint flags);

    [DllImport("shcore.dll")]
    internal static extern int GetDpiForMonitor(nint monitor, int type, out uint horizontal, out uint vertical);

    [DllImport("user32.dll")]
    internal static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

    [DllImport("user32.dll")]
    internal static extern int QueryDisplayConfig(
        uint flags,
        ref uint pathCount,
        [In, Out] DisplayPath[] paths,
        ref uint modeCount,
        [In, Out] DisplayMode[] modes,
        nint topologyId);

    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    internal static extern int GetSourceName(ref SourceDeviceName name);

    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    internal static extern int GetTargetName(ref TargetDeviceName name);
}
