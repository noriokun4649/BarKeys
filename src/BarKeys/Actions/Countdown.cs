namespace BarKeys.Actions;

/// <summary>キーで開始と停止を行うタイマー</summary>
public sealed class Countdown
{
    private object? _owner;
    private long _deadline;

    public bool IsRunning => _owner is not null;

    public TimeSpan Duration { get; private set; }

    /// <summary>開始。同じ開始元の実行中は停止</summary>
    /// <returns>開始の有無</returns>
    public bool Toggle(object owner, TimeSpan duration, long now)
    {
        if (ReferenceEquals(owner, _owner))
        {
            Stop();
            return false;
        }

        _owner = owner;
        _deadline = now + (long)duration.TotalMilliseconds;
        Duration = duration;
        return true;
    }

    public void Stop()
    {
        _owner = null;
    }

    public TimeSpan GetRemaining(long now)
    {
        return TimeSpan.FromMilliseconds(Math.Max(_deadline - now, 0));
    }
}
