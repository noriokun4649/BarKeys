using BarKeys.Model;

namespace BarKeys.Device;

/// <summary>キー信号とセンサー値による触れ方の判定</summary>
public sealed class GestureRecognizer(Func<BarKey, GestureCapabilities> getCapabilities)
{
    /// <summary>センサー値の途絶とみなすまでの時間</summary>
    private const int SensorTimeoutMs = 1200;

    private readonly Dictionary<BarKey, PendingPress> _pending = [];

    /// <summary>触れ方の確定。第3引数は <see cref="Press"/> の tag</summary>
    public event Action<BarKey, Gesture, object?>? Recognized;

    public int HoldMs { get; set; } = Settings.DefaultHoldMs;

    public int DoubleMs { get; set; } = Settings.DefaultDoubleMs;

    /// <summary>次回の <see cref="Tick"/> 予定時刻</summary>
    public long? NextDeadline => _pending.Values.Select(press => (long?)GetDeadline(press)).Min();

    public void Press(BarKey key, long now, object? tag = null)
    {
        Tick(now);
        if (_pending.Remove(key, out PendingPress? first))
        {
            if (first.CanDoubleTap && now - first.PressedAt <= DoubleMs)
            {
                Recognized?.Invoke(key, Gesture.DoubleTap, first.Tag);
                return;
            }

            Recognized?.Invoke(key, Gesture.Tap, first.Tag);
        }

        GestureCapabilities capabilities = getCapabilities(key);
        if (capabilities.CanDoubleTap || capabilities.CanHold)
        {
            _pending[key] = new PendingPress(now, capabilities.CanDoubleTap, capabilities.CanHold, tag);
            return;
        }

        Recognized?.Invoke(key, Gesture.Tap, tag);
    }

    /// <summary>センサー値の反映</summary>
    public void Sense(BarKey key, bool isTouched, long now)
    {
        if (!_pending.TryGetValue(key, out PendingPress? press) || !press.IsTouching)
        {
            return;
        }

        long elapsed = now - press.PressedAt;
        if (elapsed < SensorReport.SettleMs)
        {
            return;
        }

        if (isTouched)
        {
            if (elapsed >= HoldMs)
            {
                Resolve(key, Gesture.Hold);
            }

            return;
        }

        if (!press.CanDoubleTap)
        {
            Resolve(key, Gesture.Tap);
            return;
        }

        _pending[key] = press with { IsTouching = false };
        Tick(now);
    }

    /// <summary>期限切れの判定待ちの確定</summary>
    public void Tick(long now)
    {
        foreach ((BarKey key, PendingPress press) in _pending.ToArray())
        {
            if (now >= GetDeadline(press))
            {
                Resolve(key, Gesture.Tap);
            }
        }
    }

    public void Reset()
    {
        _pending.Clear();
    }

    private long GetDeadline(PendingPress press)
    {
        if (press.IsTouching)
        {
            return press.PressedAt + HoldMs + SensorTimeoutMs;
        }

        return press.PressedAt + DoubleMs;
    }

    private void Resolve(BarKey key, Gesture gesture)
    {
        if (_pending.Remove(key, out PendingPress? press))
        {
            Recognized?.Invoke(key, gesture, press.Tag);
        }
    }

    private sealed record PendingPress(long PressedAt, bool CanDoubleTap, bool IsTouching, object? Tag);
}
