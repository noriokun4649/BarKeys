namespace BarKeys.Device;

/// <summary>押されたままのキーの検出</summary>
/// <remarks>解放信号の欠落による異常が対象</remarks>
public sealed class StuckKeyDetector
{
    private IReadOnlyList<BarKey> _previousKeys = [];
    private bool _isNotified;

    /// <summary>定期確認</summary>
    /// <returns>新たに検出したキー。通知済みの場合は空</returns>
    public IReadOnlyList<BarKey> Check(IReadOnlyList<BarKey> pressedKeys)
    {
        List<BarKey> stuckKeys = [.. pressedKeys.Intersect(_previousKeys)];
        _previousKeys = pressedKeys;

        bool wasNotified = _isNotified;
        _isNotified = stuckKeys.Count > 0;
        if (wasNotified)
        {
            return [];
        }

        return stuckKeys;
    }
}
