using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BarKeys.Interop;

namespace BarKeys.Device;

/// <summary>タッチバー本体からの入力の受信</summary>
/// <remarks>押下は WM_HOTKEY、解放とセンサー値は Raw Input での受信</remarks>
public sealed class TouchBarDevice : IDisposable
{
    private const string DeviceId = "VID_0E55&PID_110C";
    private const string WindowName = "BarKeysInput";

    private const ushort GenericDesktopPage = 0x01;
    private const ushort VendorPage = 0xFF00;
    private const ushort KeyboardUsage = 0x06;
    private const ushort VendorUsage = 0x01;

    private const int HotKeyVirtualKeyShift = 16;
    private const int HotKeyVirtualKeyMask = 0xFFFF;

    /// <summary>本体のキーと同時押しする修飾キーの組み合わせ</summary>
    private static readonly NativeMethods.HotKeyModifiers[] s_modifierCombinations =
    [
        NativeMethods.HotKeyModifiers.None,
        NativeMethods.HotKeyModifiers.Alt,
        NativeMethods.HotKeyModifiers.Control,
        NativeMethods.HotKeyModifiers.Shift,
        NativeMethods.HotKeyModifiers.Alt | NativeMethods.HotKeyModifiers.Control,
        NativeMethods.HotKeyModifiers.Alt | NativeMethods.HotKeyModifiers.Shift,
        NativeMethods.HotKeyModifiers.Control | NativeMethods.HotKeyModifiers.Shift,
        NativeMethods.HotKeyModifiers.Alt | NativeMethods.HotKeyModifiers.Control | NativeMethods.HotKeyModifiers.Shift,
    ];

    private readonly HiddenWindow _window;
    private readonly bool _acceptInjected;
    private readonly Dictionary<nint, bool> _knownDevices = [];
    private readonly List<int> _hotKeyIds = [];
    private bool _isCapturing;
    private bool _areSensorsEnabled;

    /// <param name="acceptInjected">合成キーの受け入れの有無(テスト用)</param>
    public TouchBarDevice(bool acceptInjected = false)
    {
        _acceptInjected = acceptInjected;
        _window = new HiddenWindow(WindowName, HandleMessage);

        if (!RegisterUsages([CreateUsage(GenericDesktopPage, KeyboardUsage)]))
        {
            throw new Win32Exception();
        }

        RefreshConnection();
    }

    /// <summary>キーの押下(true)と解放(false)</summary>
    public event Action<BarKey, bool>? KeyChanged;

    /// <summary>約0.5秒ごとのセンサー報告</summary>
    public event Action<SensorReport>? SensorReported;

    /// <summary>接続または競合状態の変化</summary>
    public event Action? StateChanged;

    public bool IsConnected { get; private set; }

    /// <summary>ほかのソフトによるキー使用の有無</summary>
    public bool HasConflict { get; private set; }

    /// <summary>センサー報告の受信の有無</summary>
    public bool SensorsEnabled
    {
        get => _areSensorsEnabled;
        set
        {
            if (value == _areSensorsEnabled)
            {
                return;
            }

            NativeMethods.RawInputDevice usage = CreateUsage(VendorPage, VendorUsage);
            if (!value)
            {
                usage.Flags = NativeMethods.RawInputDeviceFlags.Remove;
                usage.Target = 0;
            }

            if (RegisterUsages([usage]))
            {
                _areSensorsEnabled = value;
            }
        }
    }

    /// <summary>本体のキーの占有の有無</summary>
    public bool IsCapturing
    {
        get => _isCapturing;
        set
        {
            _isCapturing = value;
            UpdateHotKeys();
        }
    }

    public IReadOnlyList<BarKey> GetPressedKeys()
    {
        return [.. BarKeyMap.All.Where(pair => IsPressed(pair.Key)).Select(pair => pair.Value)];
    }

    public void RetryIfConflicted()
    {
        if (HasConflict)
        {
            UpdateHotKeys();
        }
    }

    public void Dispose()
    {
        IsCapturing = false;
        _window.Dispose();
    }

    private static bool IsPressed(int virtualKey)
    {
        return (NativeMethods.GetAsyncKeyState(virtualKey) & NativeMethods.KeyPressedMask) != 0;
    }

    private static bool RegisterUsages(NativeMethods.RawInputDevice[] usages)
    {
        return NativeMethods.RegisterRawInputDevices(usages, (uint)usages.Length, (uint)Unsafe.SizeOf<NativeMethods.RawInputDevice>());
    }

    private static byte[]? ReadRawInput(nint handle)
    {
        uint headerSize = (uint)Unsafe.SizeOf<NativeMethods.RawInputHeader>();
        uint size = 0;
        NativeMethods.GetRawInputData(handle, NativeMethods.RidInput, null, ref size, headerSize);
        if (size < headerSize)
        {
            return null;
        }

        byte[] data = new byte[size];
        uint copied = NativeMethods.GetRawInputData(handle, NativeMethods.RidInput, data, ref size, headerSize);
        if (copied != data.Length)
        {
            return null;
        }

        return data;
    }

    private NativeMethods.RawInputDevice CreateUsage(ushort page, ushort usage)
    {
        return new NativeMethods.RawInputDevice
        {
            UsagePage = page,
            Usage = usage,
            Flags = NativeMethods.RawInputDeviceFlags.InputSink | NativeMethods.RawInputDeviceFlags.DeviceNotify,
            Target = _window.Handle,
        };
    }

    private void UpdateHotKeys()
    {
        foreach (int id in _hotKeyIds)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, id);
        }

        _hotKeyIds.Clear();

        bool hasConflict = false;
        if (_isCapturing && (IsConnected || _acceptInjected))
        {
            hasConflict = !RegisterHotKeys();
        }

        if (hasConflict != HasConflict)
        {
            HasConflict = hasConflict;
            StateChanged?.Invoke();
        }
    }

    private bool RegisterHotKeys()
    {
        bool succeeded = true;
        int id = 0;
        foreach (int virtualKey in BarKeyMap.All.Keys)
        {
            foreach (NativeMethods.HotKeyModifiers modifiers in s_modifierCombinations)
            {
                id++;
                if (NativeMethods.RegisterHotKey(_window.Handle, id, modifiers | NativeMethods.HotKeyModifiers.NoRepeat, (uint)virtualKey))
                {
                    _hotKeyIds.Add(id);
                }
                else if (modifiers == NativeMethods.HotKeyModifiers.None)
                {
                    succeeded = false;
                }
            }
        }

        return succeeded;
    }

    private void RefreshConnection()
    {
        _knownDevices.Clear();
        bool isConnected = GetDevices().Any(item => IsTouchBar(item.Device));
        if (isConnected == IsConnected)
        {
            return;
        }

        IsConnected = isConnected;
        UpdateHotKeys();
        StateChanged?.Invoke();
    }

    private static IEnumerable<NativeMethods.RawInputDeviceListItem> GetDevices()
    {
        uint size = (uint)Unsafe.SizeOf<NativeMethods.RawInputDeviceListItem>();
        uint count = 0;
        NativeMethods.GetRawInputDeviceList(null, ref count, size);
        if (count == 0)
        {
            return [];
        }

        var devices = new NativeMethods.RawInputDeviceListItem[count];
        int copied = (int)NativeMethods.GetRawInputDeviceList(devices, ref count, size);
        return devices.Take(copied);
    }

    private bool IsTouchBar(nint device)
    {
        if (device == 0)
        {
            return _acceptInjected;
        }

        if (_knownDevices.TryGetValue(device, out bool isKnownTouchBar))
        {
            return isKnownTouchBar;
        }

        uint length = 0;
        NativeMethods.GetRawInputDeviceInfo(device, NativeMethods.RidiDeviceName, null, ref length);
        char[] name = new char[length + 1];
        NativeMethods.GetRawInputDeviceInfo(device, NativeMethods.RidiDeviceName, name, ref length);

        bool isTouchBar = new string(name).Contains(DeviceId, StringComparison.OrdinalIgnoreCase);
        _knownDevices[device] = isTouchBar;
        return isTouchBar;
    }

    private nint? HandleMessage(uint message, nint wParam, nint lParam)
    {
        switch (message)
        {
            case NativeMethods.WmInputDeviceChange:
                RefreshConnection();
                break;
            case NativeMethods.WmInput:
                HandleRawInput(lParam);
                break;
            case NativeMethods.WmHotKey:
                HandleHotKey(lParam);
                break;
        }

        return null;
    }

    private void HandleHotKey(nint lParam)
    {
        int virtualKey = (int)(lParam >> HotKeyVirtualKeyShift) & HotKeyVirtualKeyMask;
        if (BarKeyMap.TryGet(virtualKey, out BarKey key))
        {
            KeyChanged?.Invoke(key, true);
        }
    }

    private void HandleRawInput(nint handle)
    {
        if (ReadRawInput(handle) is not { } data)
        {
            return;
        }

        NativeMethods.RawInputHeader header = MemoryMarshal.Read<NativeMethods.RawInputHeader>(data);
        if (!IsTouchBar(header.Device))
        {
            return;
        }

        ReadOnlySpan<byte> body = data.AsSpan(Unsafe.SizeOf<NativeMethods.RawInputHeader>());
        switch (header.Type)
        {
            case NativeMethods.RawInputType.Keyboard:
                HandleKeyboard(MemoryMarshal.Read<NativeMethods.RawKeyboard>(body));
                break;
            case NativeMethods.RawInputType.Hid:
                HandleHid(body[Unsafe.SizeOf<NativeMethods.RawHidHeader>()..]);
                break;
        }
    }

    private void HandleKeyboard(NativeMethods.RawKeyboard keyboard)
    {
        if (BarKeyMap.TryGet(keyboard.VirtualKey, out BarKey key))
        {
            KeyChanged?.Invoke(key, !keyboard.Flags.HasFlag(NativeMethods.RawKeyFlags.KeyUp));
        }
    }

    private void HandleHid(ReadOnlySpan<byte> report)
    {
        if (SensorReport.Parse(report) is { } sensorReport)
        {
            SensorReported?.Invoke(sensorReport);
        }
    }
}
