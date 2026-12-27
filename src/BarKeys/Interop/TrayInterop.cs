using System.Runtime.InteropServices;

namespace BarKeys.Interop;

/// <summary>通知領域のアイコンとメニューの Win32 API の宣言</summary>
internal static class TrayInterop
{
    internal const uint WmNull = 0x0000;
    internal const uint WmContextMenu = 0x007B;
    internal const uint WmLeftButtonUp = 0x0202;
    internal const uint WmLeftButtonDoubleClick = 0x0203;
    internal const uint WmTray = 0x8001;

    internal const uint AllowMessage = 1;
    internal const uint IconVersion = 4;
    internal const uint MenuString = 0x0000;
    internal const uint MenuChecked = 0x0008;
    internal const uint MenuSeparator = 0x0800;
    internal const uint TrackReturnCommand = 0x0100;
    internal const uint TrackRightButton = 0x0002;

    /// <summary>Windows の明暗のテーマに合わせるメニューの配色</summary>
    internal const int AllowDarkMode = 1;

    internal enum IconCommand : uint
    {
        Add = 0,
        Modify = 1,
        Delete = 2,
        SetVersion = 4,
    }

    [Flags]
    internal enum IconFields : uint
    {
        None = 0,
        Message = 0x01,
        Icon = 0x02,
        Tip = 0x04,
        ShowTip = 0x80,
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct IconData
    {
        public int Size;
        public nint Window;
        public uint Id;
        public IconFields Fields;
        public uint CallbackMessage;
        public nint Icon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Tip;

        public uint State;
        public uint StateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string Info;

        public uint Version;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string InfoTitle;

        public uint InfoFlags;
        public Guid ItemId;
        public nint BalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool NotifyIcon(IconCommand command, ref IconData data);

    /// <summary>管理者で実行中の、普段の権限のエクスプローラーからの通知の許可</summary>
    [DllImport("user32.dll", EntryPoint = "ChangeWindowMessageFilterEx")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ChangeMessageFilter(nint window, uint message, uint action, nint result);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")]
    internal static extern uint RegisterWindowMessage(string name);

    /// <summary>メニューの配色の指定(非公開 API)</summary>
    [DllImport("uxtheme.dll", EntryPoint = "#135")]
    internal static extern int SetPreferredAppMode(int mode);

    /// <summary>テーマの変更のメニューへの反映(非公開 API)</summary>
    [DllImport("uxtheme.dll", EntryPoint = "#136")]
    internal static extern void FlushMenuThemes();

    [DllImport("user32.dll")]
    internal static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "AppendMenuW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool AppendMenu(nint menu, uint flags, nuint id, string? text);

    [DllImport("user32.dll")]
    internal static extern int TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint parameters);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyMenu(nint menu);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);
}
