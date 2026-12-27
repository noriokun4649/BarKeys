using BarKeys.Device;
using BarKeys.Interop;
using BarKeys.Model;

namespace BarKeys.Actions;

/// <summary>Windows の音、ウィンドウ、クリップボードの操作</summary>
public sealed class SystemController : ISystemController
{
    public string ReadClipboard()
    {
        return ClipboardReader.Read()
            ?? throw new InvalidOperationException("クリップボードを読み取れませんでした。もう一度お試しください。");
    }

    public bool TryActivate(string target)
    {
        return WindowActivator.TryActivate(target);
    }

    public bool ToggleMicrophone()
    {
        return AudioDevices.ToggleMicrophones();
    }

    public string SwitchOutput(string deviceId)
    {
        return AudioDevices.SwitchOutput(deviceId);
    }

    public string ChangeAppVolume(AppVolumeChange change)
    {
        string app = ForegroundWatcher.GetForegroundApp()
            ?? throw new InvalidOperationException("前面のアプリを確認できませんでした。");
        return AudioDevices.ChangeAppVolume(app, change);
    }
}
