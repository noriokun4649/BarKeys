using System.Runtime.InteropServices;
using BarKeys.Interop;
using BarKeys.Model;

namespace BarKeys.UI;

/// <summary>通知領域のアイコン</summary>
public sealed class TrayIcon : IDisposable
{
    private const string WindowName = "BarKeysTray";
    private const string TaskbarCreatedName = "TaskbarCreated";
    private const uint IconId = 1;
    private const int MessageMask = 0xFFFF;
    private const int MaxToolTipLength = 127;
    private const string InactiveColor = "#808080";
    private const string InactiveText = "–";

    private readonly AppController _app;
    private readonly HiddenWindow _window;
    private readonly uint _taskbarCreated = TrayInterop.RegisterWindowMessage(TaskbarCreatedName);

    /// <summary>表示中のメニューの動作。項目の番号は1からの順番</summary>
    private readonly List<Action> _menuActions = [];
    private string _toolTip = string.Empty;
    private nint _iconHandle;
    private bool _isDoubleClick;

    public TrayIcon(AppController app)
    {
        _app = app;
        _window = new HiddenWindow(WindowName, HandleMessage);
        TrayInterop.ChangeMessageFilter(_window.Handle, _taskbarCreated, TrayInterop.AllowMessage, 0);
        TrayInterop.ChangeMessageFilter(_window.Handle, TrayInterop.WmTray, TrayInterop.AllowMessage, 0);
        Render();
        Add();
    }

    /// <summary>状態の反映</summary>
    public void Update()
    {
        nint oldHandle = _iconHandle;
        Render();
        Send(TrayInterop.IconCommand.Modify);
        DestroyIcon(oldHandle);
    }

    public void Dispose()
    {
        Send(TrayInterop.IconCommand.Delete);
        _window.Dispose();
        DestroyIcon(_iconHandle);
    }

    private static void DestroyIcon(nint handle)
    {
        if (handle != 0)
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    private static string EscapeMnemonic(string text)
    {
        return text.Replace("&", "&&");
    }

    private void Render()
    {
        Layer layer = _app.Layers.Current;
        string status = _app.StatusText;
        string text = InactiveText;
        string color = InactiveColor;
        if (_app.IsActive)
        {
            status = layer.Name;
            text = $"{_app.Config.Layers.IndexOf(layer) + 1}";
            color = layer.Color;
        }

        _toolTip = string.Concat($"{AppInfo.Name} - {status}".Take(MaxToolTipLength));
        _iconHandle = TrayIconRenderer.Render(text, color);
    }

    private void Add()
    {
        Send(TrayInterop.IconCommand.Add);
        Send(TrayInterop.IconCommand.SetVersion);
    }

    private void Send(TrayInterop.IconCommand command)
    {
        var data = new TrayInterop.IconData
        {
            Size = Marshal.SizeOf<TrayInterop.IconData>(),
            Window = _window.Handle,
            Id = IconId,
            Fields = TrayInterop.IconFields.Message
                | TrayInterop.IconFields.Icon
                | TrayInterop.IconFields.Tip
                | TrayInterop.IconFields.ShowTip,
            CallbackMessage = TrayInterop.WmTray,
            Icon = _iconHandle,
            Tip = _toolTip,
            Info = string.Empty,
            InfoTitle = string.Empty,
            Version = TrayInterop.IconVersion,
        };
        TrayInterop.NotifyIcon(command, ref data);
    }

    private nint? HandleMessage(uint message, nint wParam, nint lParam)
    {
        if (message == _taskbarCreated)
        {
            // エクスプローラーの再起動後の復帰
            Add();
        }
        else if (message == TrayInterop.WmTray)
        {
            HandleTrayEvent((uint)(lParam & MessageMask));
            return 0;
        }

        return null;
    }

    private void HandleTrayEvent(uint trayEvent)
    {
        switch (trayEvent)
        {
            // ダブルクリックの通知の後に、2回目のボタンを離した通知が届く順番
            case TrayInterop.WmLeftButtonUp when _isDoubleClick:
                _isDoubleClick = false;
                break;
            case TrayInterop.WmLeftButtonUp:
                _app.SelectNextLayer();
                break;
            case TrayInterop.WmLeftButtonDoubleClick:
                _isDoubleClick = true;
                _app.UndoSelectNextLayer();
                _app.OpenSettings();
                break;
            case TrayInterop.WmContextMenu:
                ShowMenu();
                break;
        }
    }

    /// <summary>メニューの配色の更新。未対応の Windows では標準の色のまま</summary>
    private static void ApplyMenuTheme()
    {
        try
        {
            _ = TrayInterop.SetPreferredAppMode(TrayInterop.AllowDarkMode);
            TrayInterop.FlushMenuThemes();
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    private void ShowMenu()
    {
        ApplyMenuTheme();
        nint menu = TrayInterop.CreatePopupMenu();
        BuildMenu(menu);
        NativeMethods.GetCursorPos(out NativeMethods.ScreenPoint point);

        // メニューの外を選んだときに閉じるための、前面化と空の通知
        NativeMethods.SetForegroundWindow(_window.Handle);
        int selected = TrayInterop.TrackPopupMenuEx(
            menu,
            TrayInterop.TrackReturnCommand | TrayInterop.TrackRightButton,
            point.X,
            point.Y,
            _window.Handle,
            0);
        TrayInterop.PostMessage(_window.Handle, TrayInterop.WmNull, 0, 0);
        TrayInterop.DestroyMenu(menu);
        if (selected > 0)
        {
            _menuActions[selected - 1]();
        }
    }

    private void BuildMenu(nint menu)
    {
        _menuActions.Clear();
        AddItem(menu, "設定を開く", false, _app.OpenSettings);
        AddSeparator(menu);
        foreach (Layer layer in _app.Config.Layers)
        {
            AddItem(menu, layer.Name, layer == _app.Layers.Current, () => _app.Layers.Select(layer.Id));
        }

        AddSeparator(menu);
        AddItem(menu, "一時停止", _app.IsPaused, () => _app.IsPaused = !_app.IsPaused);
        AddItem(menu, "終了", false, _app.Exit);
    }

    private static void AddSeparator(nint menu)
    {
        TrayInterop.AppendMenu(menu, TrayInterop.MenuSeparator, 0, null);
    }

    private void AddItem(nint menu, string text, bool isChecked, Action action)
    {
        _menuActions.Add(action);
        uint flags = TrayInterop.MenuString;
        if (isChecked)
        {
            flags |= TrayInterop.MenuChecked;
        }

        TrayInterop.AppendMenu(menu, flags, (nuint)_menuActions.Count, EscapeMnemonic(text));
    }
}
