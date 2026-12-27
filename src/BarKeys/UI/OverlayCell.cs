using Microsoft.UI.Xaml.Media;

namespace BarKeys.UI;

/// <summary>画面表示の1マス</summary>
public sealed record OverlayCell(string Caption, string Text, Brush Background)
{
    private const byte ActiveAlpha = 0xFF;
    private const byte InactiveAlpha = 0x38;

    /// <summary>レイヤーの色で塗りつぶす強調の有無</summary>
    public bool IsActive { get; init; }

    /// <summary>現在地の目印の枠</summary>
    public Brush? Outline { get; init; }

    public static OverlayCell Create(string text, string color, string caption = "", bool isActive = false)
    {
        byte alpha = InactiveAlpha;
        if (isActive)
        {
            alpha = ActiveAlpha;
        }

        return new OverlayCell(caption, text, BrushFactory.Create(color, alpha)) { IsActive = isActive };
    }
}
