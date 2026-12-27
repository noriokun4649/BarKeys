using BarKeys.Model;
using Microsoft.UI.Xaml.Media;

namespace BarKeys.UI;

/// <summary>レイヤー一覧の1項目</summary>
public sealed record LayerListItem(string Title, Brush Color, double Opacity)
{
    /// <summary>巡回しないレイヤーの控えめな表示</summary>
    private const double ExcludedOpacity = 0.55;

    public static LayerListItem Create(Layer layer)
    {
        double opacity = ExcludedOpacity;
        if (layer.InCycle)
        {
            opacity = 1;
        }

        return new LayerListItem(LayerTitles.Get(layer), BrushFactory.Create(layer.Color), opacity);
    }

    public override string ToString()
    {
        return Title;
    }
}
