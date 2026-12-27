using System.ComponentModel;
using BarKeys.Actions;
using BarKeys.Device;
using BarKeys.Model;
using BarKeys.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace BarKeys;

/// <summary>本体の入力と動作の仲介</summary>
public sealed class AppController : IDisposable
{
    private static readonly TimeSpan s_saveDelay = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan s_deviceCheckInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan s_sensorTimeout = TimeSpan.FromSeconds(1.2);
    private static readonly TimeSpan s_onceTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan s_minTimerInterval = TimeSpan.FromMilliseconds(1);

    private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
    private readonly Action _exit;
    private readonly ConfigStore _configStore;
    private readonly BackupStore _backupStore;
    private readonly ActionLog _log;
    private readonly GestureRecognizer _gestures;
    private readonly StuckKeyDetector _stuckKeys = new();
    private readonly TouchTracker _touches = new();
    private readonly ActionRunner _runner = new(new InputSender(), new SystemController());
    private readonly ActionAlternator _alternator = new();
    private readonly ForegroundWatcher _foreground = new();
    private readonly OverlayWindow _overlay;
    private readonly LayerPicker _picker;
    private readonly CountdownRunner _countdown;
    private readonly TrayIcon _tray;
    private readonly DispatcherTimer _gestureTimer = new();
    private readonly DispatcherTimer _saveTimer = new() { Interval = s_saveDelay };
    private readonly DispatcherTimer _deviceCheckTimer = new() { Interval = s_deviceCheckInterval };
    private readonly DispatcherTimer _touchTimer = new() { Interval = s_sensorTimeout };
    private readonly DispatcherTimer _onceTimer = new() { Interval = s_onceTimeout };

    private MainWindow? _window;
    private long? _lastLayerPressedAt;
    private bool _isPaused;

    /// <param name="options">起動時の引数</param>
    /// <param name="exit">アプリの終了処理</param>
    public AppController(CommandLineOptions options, Action exit)
    {
        _exit = exit;
        AdminSwitch = new AdminSwitch(options, exit);
        _configStore = new ConfigStore(options.ConfigPath ?? ConfigStore.DefaultPath);
        _backupStore = new BackupStore(_configStore.FolderPath);
        _log = new ActionLog(_configStore.FolderPath);

        ConfigLoadResult loadResult = _configStore.Load();
        Config = loadResult.Config;
        IsFirstRun = loadResult.IsFirstRun;
        if (IsFirstRun)
        {
            Config.Layers.AddRange(VendorImport.LoadInstalled());
        }

        Layers = new LayerController(Config);
        History = new EditHistory(Config);
        Device = new TouchBarDevice(options.AcceptsInjected);
        _gestures = new GestureRecognizer(GetCapabilities);
        ApplySettings();
        _overlay = new OverlayWindow(Config);
        _picker = new LayerPicker(Config, Layers, _overlay);
        _countdown = new CountdownRunner(_overlay);
        _tray = new TrayIcon(this);

        SubscribeEvents();
        Start(loadResult);
        ConvertAutoStart();
    }

    /// <summary>接続、停止、レイヤーの状態の変化</summary>
    public event Action? StateChanged;

    public event Action? LedChanged;

    public AppConfig Config { get; }

    public LayerController Layers { get; }

    public EditHistory History { get; }

    public TouchBarDevice Device { get; }

    public bool IsFirstRun { get; }

    public AdminSwitch AdminSwitch { get; }

    /// <summary>LEDの光り方の番号。未受信時は null</summary>
    public int? Led { get; private set; }

    public string ConfigPath => _configStore.FilePath;

    public string BackupFolderPath => _backupStore.FolderPath;

    /// <summary>本体の入力の受付状態</summary>
    public bool IsActive => Device.IsConnected && !Device.HasConflict && !IsPaused;

    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            _isPaused = value;
            Device.IsCapturing = !value;
            if (value)
            {
                _runner.CancelMacro();
            }

            _gestures.Reset();
            ReleaseTouches();
            _picker.Close();
            OnDeviceStateChanged();
        }
    }

    public string StatusText
    {
        get
        {
            if (IsPaused)
            {
                return "一時停止中";
            }

            if (!Device.IsConnected)
            {
                return "未接続";
            }

            if (Device.HasConflict)
            {
                return "競合中(純正ソフトを終了してください)";
            }

            return "接続済み";
        }
    }

    /// <summary>編集内容の反映と保存の予約</summary>
    public void ApplyEdit()
    {
        ApplySettings();
        Layers.Reevaluate();
        _tray.Update();
        if (!_picker.IsOpen && Config.Settings.Overlay != OverlayMode.OnUse)
        {
            _overlay.ShowLayer(Layers.Current);
        }

        ScheduleSave();
    }

    /// <summary>レイヤーボタンの短押しと同じ巡回</summary>
    public void SelectNextLayer()
    {
        _picker.Close();
        Layers.SelectNext();
        _overlay.ShowLayer(Layers.Current);
    }

    /// <summary>ダブルクリックの1回目による <see cref="SelectNextLayer"/> の取り消し</summary>
    public void UndoSelectNextLayer()
    {
        Layers.UndoSelectNext();
    }

    public void PreviewOverlay()
    {
        _overlay.ShowLayer(Layers.Current);
    }

    public void ExportBackup(string path)
    {
        BackupStore.Export(Config, path);
    }

    /// <summary>バックアップからの復元</summary>
    /// <returns>復元前の設定の控えの場所</returns>
    public string RestoreBackup(string path, EditPlace place)
    {
        AppConfig restored = BackupStore.Import(path);
        string snapshotPath = _backupStore.CreateSnapshot(Config, BackupReason.Restore);

        _runner.CancelMacro();
        _gestures.Reset();
        _picker.Close();
        Config.CopyFrom(restored);
        History.Record(place, null, 0);
        ApplySettings();
        Layers.Reload();
        Save();
        return snapshotPath;
    }

    public void OpenSettings()
    {
        if (_window is null)
        {
            _window = new MainWindow(this);
            _window.Closed += (_, _) =>
            {
                _window = null;
                UpdateSensors();
            };
            UpdateSensors();
        }

        _window.ShowInFront();
    }

    /// <summary>アプリの終了</summary>
    public void Exit()
    {
        _exit();
    }

    public void Dispose()
    {
        _runner.CancelMacro();
        Save();
        _foreground.Dispose();
        Device.Dispose();
        _tray.Dispose();
    }

    /// <summary>自動起動の登録の、管理者としての実行への対応。失敗時は次回に再試行</summary>
    private void ConvertAutoStart()
    {
        try
        {
            AdminSwitch.ConvertAutoStart();
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or IOException)
        {
            _overlay.ShowMessage(exception.Message);
        }
    }

    /// <summary>動作の実行側からの通知の、画面のスレッドでの表示</summary>
    private void ShowMessage(string message)
    {
        _dispatcher.TryEnqueue(() => _overlay.ShowMessage(message));
    }

    private void SubscribeEvents()
    {
        Device.KeyChanged += OnKeyChanged;
        Device.SensorReported += OnSensorReported;
        Device.StateChanged += OnDeviceStateChanged;
        _gestures.Recognized += OnGestureRecognized;
        Layers.Changed += OnLayerChanged;
        _runner.Failed += ShowMessage;
        _runner.Notified += ShowMessage;
        _foreground.Changed += Layers.ChangeForegroundApp;
        _foreground.Changed += _ => _overlay.FollowActiveWindow();
        _gestureTimer.Tick += (_, _) =>
        {
            _gestures.Tick(Environment.TickCount64);
            ScheduleGestureTick();
        };
        _saveTimer.Tick += (_, _) => Save();
        _deviceCheckTimer.Tick += (_, _) => CheckDevice();
        _touches.Changed += () => _overlay.SetTouchedKeys(_touches.Keys);
        _touchTimer.Tick += (_, _) => ReleaseTouches();
        _onceTimer.Tick += (_, _) => Layers.EndOnce();
    }

    private void Start(ConfigLoadResult loadResult)
    {
        _deviceCheckTimer.Start();
        Device.IsCapturing = true;
        _foreground.NotifyCurrent();
        _tray.Update();

        if (Config.Settings.Overlay == OverlayMode.Always)
        {
            _overlay.ShowLayer(Layers.Current);
        }

        if (loadResult.BrokenFilePath is not null)
        {
            _overlay.ShowMessage($"設定ファイルが壊れていたため初期設定で起動しました。元のファイル: {loadResult.BrokenFilePath}");
        }
        else if (loadResult.IsFirstRun)
        {
            ScheduleSave();
        }
        else
        {
            CreateDailySnapshot();
        }
    }

    private GestureCapabilities GetCapabilities(BarKey key)
    {
        if (key == BarKey.Layer || _picker.IsOpen)
        {
            return default;
        }

        KeyBinding binding = Layers.Current.Keys[(int)key];
        return new GestureCapabilities(binding.DoubleTap.IsSet, binding.Hold.IsSet);
    }

    private void OnKeyChanged(BarKey key, bool isDown)
    {
        if (IsPaused || !isDown)
        {
            return;
        }

        if (_runner.CancelMacro())
        {
            _overlay.ShowMessage("マクロを停止しました");
            return;
        }

        ShowTouch(key);
        _gestures.Press(key, Environment.TickCount64, Layers.Current);
        ScheduleGestureTick();
    }

    /// <summary>触れた瞬間の表示。動作の確定が後になるキーも対象</summary>
    private void ShowTouch(BarKey key)
    {
        if (key == BarKey.Layer || !Device.SensorsEnabled)
        {
            return;
        }

        if (_picker.IsOpen)
        {
            _overlay.SetTouchedLayer(key, null);
        }
        else
        {
            _overlay.SetTouchedLayer(key, Layers.Current);
            _overlay.ShowLayer(Layers.Current);
        }

        _touches.Press(key, Environment.TickCount64);
        _touchTimer.Start();
    }

    /// <summary>センサー値の途絶時の、触れているキーの解除</summary>
    private void ReleaseTouches()
    {
        _touchTimer.Stop();
        _touches.Reset();
    }

    private void OnSensorReported(SensorReport report)
    {
        SetLed(report.Led);
        if (IsPaused)
        {
            return;
        }

        _touches.Sense(report.Touched, Environment.TickCount64);
        if (_touches.Keys.Count > 0)
        {
            _touchTimer.Start();
        }

        for (int index = 0; index < report.Touched.Count; index++)
        {
            _gestures.Sense((BarKey)index, report.Touched[index], Environment.TickCount64);
        }

        ScheduleGestureTick();
    }

    private void ScheduleGestureTick()
    {
        _gestureTimer.Stop();
        if (_gestures.NextDeadline is not { } deadline)
        {
            return;
        }

        var remaining = TimeSpan.FromMilliseconds(deadline - Environment.TickCount64);
        _gestureTimer.Interval = new[] { remaining, s_minTimerInterval }.Max();
        _gestureTimer.Start();
    }

    private void OnGestureRecognized(BarKey key, Gesture gesture, object? tag)
    {
        if (_picker.IsPicked)
        {
            return;
        }

        if (key == BarKey.Layer)
        {
            OnLayerButtonPressed();
            return;
        }

        if (_picker.IsOpen)
        {
            _picker.Pick(key);
            return;
        }

        Execute(tag as Layer ?? Layers.Current, key, gesture);
    }

    private void Execute(Layer layer, BarKey key, Gesture gesture)
    {
        KeyAction action = _alternator.Take(layer.Keys[(int)key].GetAction(gesture));
        LogAction(layer, key, gesture, action);
        Layers.EndOnce();
        _overlay.ShowLayer(layer, Layers.Current);

        switch (action.Type)
        {
            case ActionType.None:
                break;
            case ActionType.Layer when action.Once:
                Layers.SelectOnce(action.Value);
                break;
            case ActionType.Layer:
                Layers.Select(action.Value);
                break;
            case ActionType.Timer:
                _countdown.Toggle(action);
                break;
            default:
                _ = _runner.RunAsync(action);
                break;
        }
    }

    private void LogAction(Layer layer, BarKey key, Gesture gesture, KeyAction action)
    {
        string detail = string.Empty;
        if (action.Type == ActionType.Hotkey)
        {
            detail = action.Value;
        }

        _log.Write($"{BarKeyMap.Display(key)} {gesture} [{layer.Name}] {action.Type} {detail}");
    }

    private void OnLayerButtonPressed()
    {
        long now = Environment.TickCount64;
        bool isDoublePress = now - _lastLayerPressedAt <= Config.Settings.DoubleMs;
        _lastLayerPressedAt = now;

        if (_picker.IsOpen)
        {
            _picker.ShowNextPage();
            return;
        }

        if (!isDoublePress)
        {
            Layers.SelectNext();
            return;
        }

        // 1回目の押下による切替の取り消し
        Layers.UndoSelectNext();
        _picker.Open();
    }

    private void OnLayerChanged()
    {
        _log.Write($"レイヤー → {Layers.Current.Name}");
        _onceTimer.Stop();
        TimeSpan? duration = null;
        if (Layers.IsOnce)
        {
            _onceTimer.Start();
            duration = s_onceTimeout;
        }

        if (!_picker.IsOpen)
        {
            _overlay.ShowLayer(Layers.Current, duration: duration);
        }

        _tray.Update();
        ScheduleSave();
        StateChanged?.Invoke();
    }

    private void OnDeviceStateChanged()
    {
        if (!Device.IsConnected)
        {
            _gestures.Reset();
            _runner.CancelMacro();
            SetLed(null);
        }

        _tray.Update();
        StateChanged?.Invoke();
    }

    private void CheckDevice()
    {
        Device.RetryIfConflicted();

        IReadOnlyList<BarKey> pressedKeys = [];
        if (Device.IsConnected)
        {
            pressedKeys = Device.GetPressedKeys();
        }

        IReadOnlyList<BarKey> stuckKeys = _stuckKeys.Check(pressedKeys);
        if (stuckKeys.Count > 0)
        {
            string names = string.Join("、", stuckKeys.Select(BarKeyMap.Display));
            _log.Write($"押されたまま: {names}");
            _overlay.ShowMessage($"本体の{names}が押されたままです。同じキーにもう一度触れるか、USBを挿し直してください。");
        }
    }

    private void SetLed(int? led)
    {
        if (Led != led)
        {
            Led = led;
            LedChanged?.Invoke();
        }
    }

    private void ApplySettings()
    {
        UpdateSensors();
        _gestures.HoldMs = Config.Settings.HoldMs;
        _gestures.DoubleMs = Config.Settings.DoubleMs;
    }

    /// <summary>触れている状態を使う間だけのセンサー受信。長押しの判定、触れたキーの強調、設定画面のLEDの表示が対象</summary>
    private void UpdateSensors()
    {
        bool usesHold = Config.Layers.SelectMany(layer => layer.Keys).Any(key => key.Hold.IsSet);
        bool showsTouch = Config.Settings.Overlay != OverlayMode.Off;
        Device.SensorsEnabled = usesHold || showsTouch || _window is not null;
        if (!Device.SensorsEnabled)
        {
            SetLed(null);
        }
    }

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void Save()
    {
        _saveTimer.Stop();
        try
        {
            _configStore.Save(Config);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _overlay.ShowMessage($"設定を保存できませんでした: {exception.Message}");
        }
    }

    private void CreateDailySnapshot()
    {
        try
        {
            _backupStore.CreateDailySnapshot(Config);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _log.Write($"自動バックアップの失敗: {exception.Message}");
        }
    }
}
