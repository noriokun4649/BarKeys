using BarKeys.Device;

namespace BarKeys.Model;

/// <summary>5つのキーの割り当ての組</summary>
public sealed class Layer
{
    private const int IdLength = 8;

    public string Id { get; set; } = CreateId();

    public string Name { get; set; } = "新しいレイヤー";

    public string Color { get; set; } = LayerColors.Blue;

    /// <summary>レイヤーボタンでの巡回対象</summary>
    public bool InCycle { get; set; } = true;

    /// <summary>選択中の自動切替の無効化</summary>
    public bool Pinned { get; set; }

    /// <summary>自動切替の対象アプリ(拡張子なしの実行ファイル名)</summary>
    public List<string> Apps { get; set; } = [];

    public List<KeyBinding> Keys { get; set; } = [];

    public static string CreateId()
    {
        return Guid.NewGuid().ToString("N")[..IdLength];
    }

    /// <summary>欠損値と不足キーの補完</summary>
    public void Normalize()
    {
        Name ??= string.Empty;
        Color ??= LayerColors.Blue;
        Apps = [.. (Apps ?? []).Where(app => app is not null)];
        Keys = [.. (Keys ?? []).Select(key => key ?? new KeyBinding())];
        while (Keys.Count < BarKeyMap.KeyCount)
        {
            Keys.Add(new KeyBinding());
        }

        foreach (KeyBinding key in Keys)
        {
            key.Normalize();
        }
    }
}
