namespace BarKeys.Model;

/// <summary>保存対象の全設定</summary>
public sealed class AppConfig
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    public string CurrentLayer { get; set; } = string.Empty;

    public Settings Settings { get; set; } = new();

    public List<Layer> Layers { get; set; } = [];

    /// <summary>参照を維持した内容の置換</summary>
    public void CopyFrom(AppConfig other)
    {
        CurrentLayer = other.CurrentLayer;
        Settings.CopyFrom(other.Settings);
        Layers.Clear();
        Layers.AddRange(other.Layers);
    }

    /// <summary>欠損値の補完と重複の解消</summary>
    public void Normalize()
    {
        CurrentLayer ??= string.Empty;
        Settings ??= new Settings();
        Settings.Normalize();

        Layers = [.. (Layers ?? []).Where(layer => layer is not null)];
        if (Layers.Count == 0)
        {
            Layers.AddRange(DefaultLayers.Create());
        }

        foreach (Layer layer in Layers)
        {
            layer.Normalize();
        }

        EnsureUniqueIds();
        ClearRedundantLabels();
    }

    private void EnsureUniqueIds()
    {
        var ids = new HashSet<string>();
        foreach (Layer layer in Layers)
        {
            while (string.IsNullOrEmpty(layer.Id) || !ids.Add(layer.Id))
            {
                layer.Id = Layer.CreateId();
            }
        }
    }

    /// <summary>自動命名と同じ表示名の消去</summary>
    private void ClearRedundantLabels()
    {
        foreach (KeyBinding key in Layers.SelectMany(layer => layer.Keys))
        {
            if (key.Label == KeyLabels.CreateAutomatic(key, Layers))
            {
                key.Label = string.Empty;
            }
        }
    }
}
