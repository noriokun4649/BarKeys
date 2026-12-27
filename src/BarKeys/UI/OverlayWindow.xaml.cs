using System.Drawing;
using BarKeys.Device;
using BarKeys.Interop;
using BarKeys.Model;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace BarKeys.UI;

/// <summary>キー名とレイヤーの画面表示</summary>
public sealed partial class OverlayWindow : Window
{
    /// <summary>拡大率の違うディスプレイへの移動で大きさが変わるための、位置決めの回数</summary>
    private const int MoveCount = 2;
    private const int ScreenMargin = 12;
    private const double HorizontalTitleWidth = 500;
    private const double VerticalTitleWidth = 84;
    private const double PercentScale = 100;
    private const string NeutralColor = "#888888";
    private const string EmptyColor = "#555555";

    /// <summary>明るいテーマで、レイヤーの色の文字を読みやすくする濃さ</summary>
    private const double LightTitleShade = 0.6;

    private const NativeMethods.ExtendedWindowStyles ClickThroughStyles =
        NativeMethods.ExtendedWindowStyles.Layered
        | NativeMethods.ExtendedWindowStyles.Transparent
        | NativeMethods.ExtendedWindowStyles.ToolWindow
        | NativeMethods.ExtendedWindowStyles.NoActivate;

    private static readonly TimeSpan s_messageDuration = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan s_fullScreenInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan s_followInterval = TimeSpan.FromMilliseconds(200);

    private readonly AppConfig _config;
    private readonly nint _handle;
    private readonly WindowMessageHook _hook;
    private readonly DispatcherTimer _hideTimer = new();

    /// <summary>カーソルと操作中のウィンドウの移動の確認用。表示中だけ動作</summary>
    private readonly DispatcherTimer _followTimer = new() { Interval = s_followInterval };
    private readonly DispatcherTimer _fullScreenTimer = new() { Interval = s_fullScreenInterval };

    /// <summary>キーごとの、触れた時点のレイヤー。切り替えた先のレイヤーでの強調の防止用</summary>
    private readonly Dictionary<BarKey, Layer> _touchedLayers = [];
    private bool _hasFullScreenApp;

    /// <summary>通常状態で表示するレイヤー</summary>
    private Layer? _lastLayer;

    /// <summary>内容を表示中のレイヤー。選択肢やお知らせの表示中は null</summary>
    private Layer? _shownLayer;
    private HashSet<BarKey> _touchedKeys = [];

    /// <summary>キーから指を離した後の、レイヤーの表示時間</summary>
    private TimeSpan _layerDuration;
    private string? _screenName;

    /// <summary>ディスプレイの一覧。構成の変化時は取得し直し</summary>
    private IReadOnlyList<DisplayDevice>? _displays;

    public OverlayWindow(AppConfig config)
    {
        _config = config;
        InitializeComponent();
        _handle = WindowNative.GetWindowHandle(this);
        _hook = new WindowMessageHook(_handle, HandleMessage);
        InitializeStyle();

        _hideTimer.Tick += (_, _) => Settle();
        _fullScreenTimer.Tick += (_, _) => WatchFullScreen();
        _followTimer.Tick += (_, _) => FollowDisplay();
        RootCanvas.ActualThemeChanged += (_, _) => OnThemeChanged();
        RootPanel.SizeChanged += (_, _) => UpdatePosition();
        Closed += (_, _) => _hook.Dispose();
    }

    private bool IsCountdownVisible => CountdownText.Visibility == Visibility.Visible;

    /// <summary>レイヤーの選択肢かお知らせの表示中</summary>
    private bool IsShowingNotice => _shownLayer is null
        && (CellPanel.Visibility == Visibility.Visible || MessageText.Visibility == Visibility.Visible);

    private bool IsTouched => _touchedKeys.Count > 0;

    private Settings Settings => _config.Settings;

    /// <summary>レイヤーの内容の表示</summary>
    /// <param name="layer">対象のレイヤー</param>
    /// <param name="nextLayer">キーから指を離した後に表示するレイヤー。省略時は対象のレイヤー</param>
    /// <param name="duration">表示時間。省略時は設定の時間</param>
    public void ShowLayer(Layer layer, Layer? nextLayer = null, TimeSpan? duration = null)
    {
        _lastLayer = nextLayer ?? layer;
        UpdateFullScreen();
        if (Settings.Overlay == OverlayMode.Off || _hasFullScreenApp)
        {
            HideContent();
            return;
        }

        RenderLayer(layer);
        Present();
        _layerDuration = duration ?? TimeSpan.FromMilliseconds(Settings.OverlayMs);
        if (!IsTouched)
        {
            StartHideTimer(_layerDuration);
        }
    }

    /// <summary>触れた時点のレイヤーの記録。選択肢からの選択は null で、強調の対象外</summary>
    public void SetTouchedLayer(BarKey key, Layer? layer)
    {
        _touchedLayers.Remove(key);
        if (layer is not null)
        {
            _touchedLayers[key] = layer;
        }
    }

    /// <summary>触れているキーの強調への反映</summary>
    public void SetTouchedKeys(IReadOnlyCollection<BarKey> keys)
    {
        _touchedKeys = [.. keys];
        if (_shownLayer is null || _lastLayer is null)
        {
            return;
        }

        if (IsTouched)
        {
            _hideTimer.Stop();
            RenderLayer(_shownLayer);
            return;
        }

        RenderLayer(_lastLayer);
        StartHideTimer(_layerDuration);
    }

    /// <summary>レイヤーの選択肢の表示</summary>
    /// <param name="page">並べるレイヤー</param>
    /// <param name="currentLayer">枠で示す現在のレイヤー</param>
    /// <param name="pickedLayer">触れて選んだレイヤー。未選択のときは null</param>
    /// <param name="hasNextPage">続きの有無</param>
    public void ShowPicker(IReadOnlyList<Layer> page, Layer currentLayer, Layer? pickedLayer, bool hasNextPage)
    {
        string buttonText = "閉じる";
        if (hasNextPage)
        {
            buttonText = "次へ";
        }

        IEnumerable<OverlayCell> layerCells = page.Select((layer, index) =>
            CreatePickerCell(layer, index + 1, layer == currentLayer, layer == pickedLayer));
        IEnumerable<OverlayCell> emptyCells = Enumerable.Repeat(
            OverlayCell.Create(string.Empty, EmptyColor),
            BarKeyMap.KeyCount - page.Count);

        RenderCells(
            [.. layerCells, .. emptyCells, OverlayCell.Create(buttonText, NeutralColor)],
            "切り替えるレイヤーに触れてください",
            titleColor: null);
        Present();
    }

    public void ShowMessage(string text)
    {
        _shownLayer = null;
        MessageText.Text = text;
        MessageText.Visibility = Visibility.Visible;
        CellPanel.Visibility = Visibility.Collapsed;
        Present();
        StartHideTimer(s_messageDuration);
    }

    /// <summary>タイマーの残り時間の表示。null は表示の終了</summary>
    public void ShowCountdown(string? text)
    {
        bool wasRunning = IsCountdownVisible;
        CountdownText.Text = text ?? string.Empty;
        CountdownText.SetVisible(text is not null);
        if (wasRunning != IsCountdownVisible && !_hideTimer.IsEnabled && !IsTouched)
        {
            Settle();
        }
    }

    /// <summary>通常状態への復帰</summary>
    public void Settle()
    {
        _hideTimer.Stop();
        UpdateFullScreen();
        if (Settings.Overlay != OverlayMode.Always || _hasFullScreenApp || _lastLayer is null)
        {
            HideContent();
            return;
        }

        RenderLayer(_lastLayer);
        Present();
    }

    /// <summary>前面のウィンドウの変化に合わせた移動</summary>
    public void FollowActiveWindow()
    {
        if (Settings.Display == Settings.ActiveDisplay)
        {
            UpdatePosition();
        }
    }

    /// <summary>全画面のアプリの有無の更新。隠す設定が有効な間だけ確認を継続</summary>
    private void UpdateFullScreen()
    {
        _hasFullScreenApp = false;
        _fullScreenTimer.Stop();
        if (Settings.Overlay == OverlayMode.Always && Settings.HideOnFullScreen)
        {
            _hasFullScreenApp = FindScreen() is { } screen && FullScreenDetector.Exists(screen);
            _fullScreenTimer.Start();
        }
    }

    /// <summary>全画面のアプリの開始と終了への追従。選択肢とお知らせの表示中は、その終了まで保留</summary>
    private void WatchFullScreen()
    {
        bool hadFullScreenApp = _hasFullScreenApp;
        UpdateFullScreen();
        if (hadFullScreenApp != _hasFullScreenApp && !IsShowingNotice)
        {
            Settle();
        }
    }

    /// <summary>設定に合う表示先</summary>
    private DisplayScreen? FindScreen()
    {
        _displays ??= DisplayDevices.GetAll();
        return DisplayDevices.FindScreen(Settings.Display, _displays);
    }

    /// <summary>枠のない、操作を通すウィンドウへの変更</summary>
    private void InitializeStyle()
    {
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;

        nint extendedStyle = NativeMethods.GetWindowLongPtr(_handle, NativeMethods.GwlExStyle);
        NativeMethods.SetWindowLongPtr(_handle, NativeMethods.GwlExStyle, extendedStyle | (nint)ClickThroughStyles);

        int corner = NativeMethods.DwmCornerRound;
        NativeMethods.DwmSetWindowAttribute(_handle, NativeMethods.DwmCornerPreference, ref corner, sizeof(int));
        int border = NativeMethods.DwmColorNone;
        NativeMethods.DwmSetWindowAttribute(_handle, NativeMethods.DwmBorderColor, ref border, sizeof(int));
        NativeMethods.SetWindowPos(_handle, 0, 0, 0, 0, 0, NativeMethods.SwpFrameChangedOnly);
    }

    private nint? HandleMessage(uint message, nint wParam, nint lParam)
    {
        switch (message)
        {
            // WinUI 3 が戻す枠の幅を0にする応答
            case NativeMethods.WmCalculateFrame when wParam != 0:
                return 0;
            case NativeMethods.WmDisplayChange:
                OnDisplayChanged();
                break;
        }

        return null;
    }

    private void OnDisplayChanged()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            _displays = null;
            UpdatePosition();
        });
    }

    /// <summary>タイマー以外の非表示</summary>
    private void HideContent()
    {
        _shownLayer = null;
        CellPanel.Visibility = Visibility.Collapsed;
        MessageText.Visibility = Visibility.Collapsed;
        if (!IsCountdownVisible)
        {
            _followTimer.Stop();
            AppWindow.Hide();
            return;
        }

        Present();
    }

    private bool IsHighlighted(Layer layer, BarKey key)
    {
        return _touchedKeys.Contains(key) && _touchedLayers.GetValueOrDefault(key) == layer;
    }

    private void RenderLayer(Layer layer)
    {
        IEnumerable<OverlayCell> keyCells = layer.Keys.Take(BarKeyMap.KeyCount).Select((key, index) =>
            OverlayCell.Create(KeyLabels.Get(key, _config.Layers), layer.Color, isActive: IsHighlighted(layer, (BarKey)index)));
        RenderCells([.. keyCells, CreateLayerButtonCell(layer)], LayerTitles.Get(layer), layer.Color);
        _shownLayer = layer;
    }

    private OverlayCell CreateLayerButtonCell(Layer layer)
    {
        Layer? next = LayerController.GetNext(layer, _config.Layers);
        if (next is null || next == layer)
        {
            return OverlayCell.Create("レイヤー", NeutralColor);
        }

        return OverlayCell.Create(next.Name, next.Color, "次");
    }

    private void RenderCells(IEnumerable<OverlayCell> cells, string title, string? titleColor)
    {
        _shownLayer = null;
        TitleText.Text = title;
        ApplyTitleColor(titleColor);
        TitleText.HorizontalAlignment = HorizontalAlignment.Right;
        IEnumerable<OverlayCell> orderedCells = cells;
        if (Settings.Reversed)
        {
            TitleText.HorizontalAlignment = HorizontalAlignment.Left;
            orderedCells = cells.Reverse();
        }

        CellList.Children.Clear();
        foreach (OverlayCell cell in orderedCells)
        {
            CellList.Children.Add(OverlayCellView.Create(cell));
        }

        ApplyDirection();
        CellPanel.Visibility = Visibility.Visible;
        MessageText.Visibility = Visibility.Collapsed;
    }

    /// <summary>見出しの色の反映。null は標準の文字の色</summary>
    private void ApplyTitleColor(string? color)
    {
        if (color is null)
        {
            TitleText.ClearValue(TextBlock.ForegroundProperty);
            return;
        }

        double shade = 1;
        if (RootCanvas.ActualTheme == ElementTheme.Light)
        {
            shade = LightTitleShade;
        }

        TitleText.Foreground = BrushFactory.CreateShaded(color, shade);
    }

    /// <summary>Windows の明暗のテーマの切り替えへの追従</summary>
    private void OnThemeChanged()
    {
        if (_shownLayer is not null)
        {
            RenderLayer(_shownLayer);
        }
    }

    private static OverlayCell CreatePickerCell(Layer layer, int number, bool isCurrent, bool isPicked)
    {
        var cell = OverlayCell.Create(layer.Name, layer.Color, $"{number}", isPicked);
        if (isCurrent)
        {
            return cell with { Outline = BrushFactory.Create(layer.Color) };
        }

        return cell;
    }

    /// <summary>並ぶ向きの反映</summary>
    private void ApplyDirection()
    {
        CellList.Orientation = Orientation.Horizontal;
        TitleText.MaxWidth = HorizontalTitleWidth;
        TitleText.TextWrapping = TextWrapping.NoWrap;
        TitleText.TextAlignment = TextAlignment.Left;
        if (Settings.Vertical)
        {
            CellList.Orientation = Orientation.Vertical;
            TitleText.MaxWidth = VerticalTitleWidth;
            TitleText.TextWrapping = TextWrapping.Wrap;
            TitleText.TextAlignment = TextAlignment.Center;
            TitleText.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    private void Present()
    {
        _hideTimer.Stop();
        byte alpha = (byte)Math.Round(byte.MaxValue * (1 - (Settings.Transparency / PercentScale)));
        NativeMethods.SetLayeredWindowAttributes(_handle, 0, alpha, NativeMethods.LayeredAlpha);
        AppWindow.Show(activateWindow: false);
        UpdatePosition();
    }

    private void StartHideTimer(TimeSpan duration)
    {
        _hideTimer.Interval = duration;
        _hideTimer.Start();
    }

    /// <summary>カーソルか操作中のウィンドウが、別のディスプレイに移ったときの移動</summary>
    private void FollowDisplay()
    {
        if (DisplayDevices.FindScreen(Settings.Display, [])?.DeviceName != _screenName)
        {
            UpdatePosition();
        }
    }

    private void UpdatePosition()
    {
        _followTimer.Stop();
        if (!AppWindow.IsVisible)
        {
            return;
        }

        if (Settings.Display is Settings.CursorDisplay or Settings.ActiveDisplay)
        {
            _followTimer.Start();
        }

        if (FindScreen() is not { } screen)
        {
            return;
        }

        _screenName = screen.DeviceName;
        RootPanel.UpdateLayout();

        for (int count = 0; count < MoveCount; count++)
        {
            MoveTo(screen);
        }
    }

    private void MoveTo(DisplayScreen screen)
    {
        double scale = OverlayPlacement.GetScale(screen.RawDpi, screen.EffectiveDpi, Settings.OverlaySize);

        // 標準の拡大率との差を補う拡大
        double zoom = scale * NativeMethods.DefaultDpi / NativeMethods.GetDpiForWindow(_handle);
        RootPanel.RenderTransform = new ScaleTransform { ScaleX = zoom, ScaleY = zoom };

        var size = new Size(
            (int)Math.Ceiling(RootPanel.ActualWidth * scale),
            (int)Math.Ceiling(RootPanel.ActualHeight * scale));
        int margin = (int)Math.Round(ScreenMargin * scale);
        var area = Rectangle.Inflate(screen.WorkingArea, -margin, -margin);
        Point point = OverlayPlacement.Locate(area, size, Settings.Position);
        AppWindow.MoveAndResize(new RectInt32(point.X, point.Y, size.Width, size.Height));
    }
}
