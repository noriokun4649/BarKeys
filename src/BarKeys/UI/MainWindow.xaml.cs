using System.Collections.ObjectModel;
using BarKeys.Device;
using BarKeys.Interop;
using BarKeys.Model;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace BarKeys.UI;

/// <summary>設定画面</summary>
public sealed partial class MainWindow : Window
{
    private const int DefaultWidth = 1160;
    private const int DefaultHeight = 760;
    private const int MinWidth = 980;
    private const int MinHeight = 600;
    private const string KeyCapStyle = "KeyCap";
    private const string KeyCapGroup = "Keys";
    private const string CaptionStyle = "Caption";

    /// <summary>作業フォルダーに左右されないアイコンの場所</summary>
    private static readonly string s_iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "BarKeys.ico");

    private readonly AppController _app;
    private readonly string _initialState;
    private readonly ObservableCollection<LayerListItem> _layerItems = [];
    private readonly RadioButton[] _keyCaps = new RadioButton[BarKeyMap.KeyCount];

    private readonly TextBoxTracker _texts = new();
    private readonly NavigationViewItem[] _pageItems;
    private readonly FrameworkElement[] _pages;

    /// <summary>画面への反映中の編集イベントの抑止</summary>
    private bool _isLoading = true;
    private int _keyIndex;
    private Gesture _gesture;

    /// <summary>交互に実行する2つ目の動作の編集中</summary>
    private bool _isAlternate;

    public MainWindow(AppController app)
    {
        _app = app;
        _initialState = app.History.Capture();
        InitializeComponent();
        InitializeWindow();
        _pages = [KeysPage, GeneralPage, OverlayPage, DevicePage, BackupPage, AboutPage];
        _pageItems = [.. Menu.MenuItems.Concat(Menu.FooterMenuItems).Cast<NavigationViewItem>()];
        PageIndex = 0;
        InitializeChoices();
        InitializeKeyCaps();
        LoadSettings();
        LoadLayers(_app.Layers.Current);

        _app.StateChanged += UpdateStatus;
        _app.LedChanged += UpdateLed;
        Closed += OnClosed;
        UpdateStatus();
    }

    /// <summary>表示中のページの番号</summary>
    private int PageIndex
    {
        get => Array.IndexOf(_pageItems, Menu.SelectedItem);
        set => Menu.SelectedItem = _pageItems[value];
    }

    private IReadOnlyList<Layer> Layers => _app.Config.Layers;

    private Layer SelectedLayer => Layers[Math.Max(LayerList.SelectedIndex, 0)];

    private KeyBinding SelectedKey => SelectedLayer.Keys[_keyIndex];

    /// <summary>選択中の触れ方の1つ目の動作</summary>
    private KeyAction FirstAction => SelectedKey.GetAction(_gesture);

    private KeyAction SelectedAction
    {
        get
        {
            if (_isAlternate && FirstAction.Alternate is { } alternate)
            {
                return alternate;
            }

            return FirstAction;
        }
    }

    private EditPlace CurrentPlace => new(SelectedLayer.Id, _keyIndex, _gesture, PageIndex);

    public void ShowInFront()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }

        Activate();
        NativeMethods.SetForegroundWindow(WindowNative.GetWindowHandle(this));
    }

    private static bool IsChecked(ToggleButton button)
    {
        return button.IsChecked == true;
    }

    private void InitializeWindow()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(s_iconPath);

        double scale = NativeMethods.GetDpiForWindow(WindowNative.GetWindowHandle(this)) / NativeMethods.DefaultDpi;
        RectInt32 area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        int width = Math.Min((int)(DefaultWidth * scale), area.Width);
        int height = Math.Min((int)(DefaultHeight * scale), area.Height);
        AppWindow.MoveAndResize(new RectInt32(
            area.X + ((area.Width - width) / 2),
            area.Y + ((area.Height - height) / 2),
            width,
            height));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(MinWidth * scale);
            presenter.PreferredMinimumHeight = (int)(MinHeight * scale);
        }
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        _app.StateChanged -= UpdateStatus;
        _app.LedChanged -= UpdateLed;
    }

    private void OnPageSelected(NavigationView sender, NavigationViewSelectionChangedEventArgs e)
    {
        for (int index = 0; index < _pages.Length; index++)
        {
            _pages[index].SetVisible(index == PageIndex);
        }
    }

    /// <summary>確認ボタンだけのお知らせ</summary>
    private async Task ShowMessageAsync(string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            Title = AppInfo.Name,
            Content = message,
            CloseButtonText = "OK",
        };
        await dialog.ShowAsync();
    }

    private void InitializeKeyCaps()
    {
        for (int index = 0; index < _keyCaps.Length; index++)
        {
            int keyIndex = index;
            var keyCap = new RadioButton { Style = (Style)RootGrid.Resources[KeyCapStyle], GroupName = KeyCapGroup };
            keyCap.Checked += (_, _) => SelectKey(keyIndex);
            _keyCaps[index] = keyCap;
        }
    }

    private void SelectKey(int index)
    {
        if (!_isLoading)
        {
            _keyIndex = index;
            _isAlternate = false;
            LoadKey();
        }
    }

    private void UpdateStatus()
    {
        UpdateLed();
        StatusText.Text = $"{_app.StatusText}   ・   現在のレイヤー: {LayerTitles.GetCurrent(_app.Layers)}";
        StatusDot.Fill = new SolidColorBrush(Colors.Orange);
        if (_app.IsActive)
        {
            StatusDot.Fill = new SolidColorBrush(Colors.MediumSeaGreen);
        }
    }

    private void UpdateLed()
    {
        string pattern = "未接続";
        if (_app.Device.IsConnected)
        {
            pattern = LedPattern.Name(_app.Led);
        }

        LedText.Text = $"現在のLED: {pattern}";
    }

    private void CommitEdit()
    {
        CommitEdit(CurrentPlace);
    }

    /// <summary>編集の記録と反映</summary>
    private void CommitEdit(EditPlace place)
    {
        _app.History.Record(place, GetContinuousInput(), Environment.TickCount64);
        _app.ApplyEdit();
        UpdateStatus();
        UpdateHistoryButtons();
    }

    private object? GetFocusedElement()
    {
        if (RootGrid.XamlRoot is null)
        {
            return null;
        }

        return FocusManager.GetFocusedElement(RootGrid.XamlRoot);
    }

    /// <summary>連続入力中の入力欄</summary>
    private object? GetContinuousInput()
    {
        object? focused = GetFocusedElement();
        if (focused is TextBox { IsReadOnly: false } or Slider)
        {
            return focused;
        }

        return null;
    }

    private void UpdateKeyCapNames()
    {
        foreach (RadioButton keyCap in _keyCaps)
        {
            AutomationProperties.SetName(keyCap, keyCap.Content.ToString());
        }
    }
}
