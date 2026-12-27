namespace BarKeys.Model;

/// <summary>レイヤーのひな形</summary>
public sealed record Preset(string Name, string Description, string Color, IReadOnlyList<string> Apps, IReadOnlyList<KeyBinding> Keys)
{
    /// <summary>ひな形からのレイヤーの作成</summary>
    /// <remarks>使用済みアプリの除外と、自動切替対象の巡回からの除外</remarks>
    public Layer CreateLayer(IEnumerable<Layer> existingLayers)
    {
        IEnumerable<string> usedApps = existingLayers.SelectMany(layer => layer.Apps);
        List<string> apps = [.. Apps.Except(usedApps, StringComparer.OrdinalIgnoreCase)];
        return new Layer
        {
            Name = Name,
            Color = Color,
            Apps = apps,
            InCycle = apps.Count == 0,
            Keys = [.. Keys.Select(key => key.Clone())],
        };
    }
}
