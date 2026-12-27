using BarKeys.Model;

namespace BarKeys.UI;

/// <summary>レイヤーの見出し</summary>
public static class LayerTitles
{
    private const string PinnedMark = "(固定)";
    private const string OnceMark = "(1回だけ)";
    private const string AutomaticMark = "(自動)";

    public static string Get(Layer layer)
    {
        if (layer.Pinned)
        {
            return layer.Name + PinnedMark;
        }

        return layer.Name;
    }

    /// <summary>切替方法を含む現在のレイヤーの見出し</summary>
    public static string GetCurrent(LayerController layers)
    {
        if (layers.IsOnce)
        {
            return layers.Current.Name + OnceMark;
        }

        if (layers.IsAutomatic)
        {
            return layers.Current.Name + AutomaticMark;
        }

        return Get(layers.Current);
    }
}
