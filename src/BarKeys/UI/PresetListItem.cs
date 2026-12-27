using BarKeys.Model;
using Microsoft.UI.Xaml.Media;

namespace BarKeys.UI;

/// <summary>プリセット一覧の1項目</summary>
public sealed record PresetListItem(Preset Preset, Brush Color, string[] KeyLabels)
{
    public static PresetListItem Create(Preset preset)
    {
        return new PresetListItem(
            preset,
            BrushFactory.Create(preset.Color),
            [.. preset.Keys.Select(key => Model.KeyLabels.Get(key, []))]);
    }

    public override string ToString()
    {
        return $"{Preset.Name} {Preset.Description}";
    }
}
