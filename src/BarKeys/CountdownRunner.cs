using BarKeys.Actions;
using BarKeys.Interop;
using BarKeys.Model;
using BarKeys.UI;
using Microsoft.UI.Xaml;

namespace BarKeys;

/// <summary>タイマーの動作の進行と画面表示</summary>
internal sealed class CountdownRunner
{
    private static readonly TimeSpan s_updateInterval = TimeSpan.FromMilliseconds(200);

    private readonly OverlayWindow _overlay;
    private readonly Countdown _countdown = new();
    private readonly DispatcherTimer _timer = new() { Interval = s_updateInterval };

    public CountdownRunner(OverlayWindow overlay)
    {
        _overlay = overlay;
        _timer.Tick += (_, _) => Update();
    }

    /// <summary>開始。同じキーの動作中は停止</summary>
    public void Toggle(KeyAction action)
    {
        if (!TimerDuration.TryParse(action.Value, out TimeSpan duration))
        {
            _overlay.ShowMessage("タイマーの時間を解釈できません。");
            return;
        }

        if (!_countdown.Toggle(action, duration, Environment.TickCount64))
        {
            End("タイマーを停止しました");
            return;
        }

        _timer.Start();
        Update();
    }

    private void Update()
    {
        TimeSpan remaining = _countdown.GetRemaining(Environment.TickCount64);
        if (remaining > TimeSpan.Zero)
        {
            _overlay.ShowCountdown($"残り {TimerDuration.DisplayRemaining(remaining)}");
            return;
        }

        _countdown.Stop();
        End($"{TimerDuration.Display(_countdown.Duration)}のタイマーが終わりました");
        NativeMethods.MessageBeep(NativeMethods.BeepExclamation);
    }

    private void End(string message)
    {
        _timer.Stop();
        _overlay.ShowCountdown(null);
        _overlay.ShowMessage(message);
    }
}
