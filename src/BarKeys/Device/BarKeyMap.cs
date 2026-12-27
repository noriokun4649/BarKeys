using BarKeys.Actions;

namespace BarKeys.Device;

/// <summary>本体のキーと仮想キーコードの対応</summary>
public static class BarKeyMap
{
    /// <summary>割り当て可能なキーの数</summary>
    public const int KeyCount = 5;

    private static readonly Dictionary<int, BarKey> s_byVirtualKey = new()
    {
        [VirtualKeys.F18] = BarKey.Key1,
        [VirtualKeys.F17] = BarKey.Key2,
        [VirtualKeys.F16] = BarKey.Key3,
        [VirtualKeys.F20] = BarKey.Key4,
        [VirtualKeys.F13] = BarKey.Key5,
        [VirtualKeys.F19] = BarKey.Layer,
    };

    public static IReadOnlyDictionary<int, BarKey> All => s_byVirtualKey;

    public static bool TryGet(int virtualKey, out BarKey key)
    {
        return s_byVirtualKey.TryGetValue(virtualKey, out key);
    }

    public static string Display(BarKey key)
    {
        if (key == BarKey.Layer)
        {
            return "レイヤー";
        }

        return $"キー{(int)key + 1}";
    }
}
