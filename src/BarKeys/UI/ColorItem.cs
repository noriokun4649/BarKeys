using Microsoft.UI.Xaml.Media;

namespace BarKeys.UI;

/// <summary>レイヤーの色の選択肢</summary>
public sealed record ColorItem(string Value, string Name, Brush Brush)
{
    public static ColorItem Create(string value)
    {
        return new ColorItem(value, $"色 {value}", BrushFactory.Create(value));
    }
}
