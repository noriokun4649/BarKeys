namespace BarKeys.Device;

/// <summary>触れ続けているキーの追跡</summary>
/// <remarks>キー信号は触れた長さを表さないため、押下を開始、センサー値を終了の判断に使用</remarks>
public sealed class TouchTracker
{
    private readonly Dictionary<BarKey, long> _pressedAt = [];

    /// <summary>触れているキーの変化</summary>
    public event Action? Changed;

    public IReadOnlyCollection<BarKey> Keys => _pressedAt.Keys;

    public void Press(BarKey key, long now)
    {
        _pressedAt[key] = now;
        Changed?.Invoke();
    }

    /// <summary>センサー値の反映。離れたキーの除外</summary>
    public void Sense(IReadOnlyList<bool> touched, long now)
    {
        List<BarKey> releasedKeys =
        [
            .. _pressedAt
                .Where(pair => !touched[(int)pair.Key] && now - pair.Value >= SensorReport.SettleMs)
                .Select(pair => pair.Key),
        ];
        releasedKeys.ForEach(key => _pressedAt.Remove(key));
        if (releasedKeys.Count > 0)
        {
            Changed?.Invoke();
        }
    }

    public void Reset()
    {
        if (_pressedAt.Count > 0)
        {
            _pressedAt.Clear();
            Changed?.Invoke();
        }
    }
}
