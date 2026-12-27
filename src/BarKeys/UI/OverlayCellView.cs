using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BarKeys.UI;

/// <summary>画面表示の1マスの組み立て</summary>
internal static class OverlayCellView
{
    private const double Width = 84;
    private const double Height = 50;
    private const double Padding = 2.5;
    private const double OutlineWidth = 1.5;
    private const double Radius = 6;
    private const double CaptionFontSize = 10;
    private const double CaptionOpacity = 0.7;
    private const double TextFontSize = 12;
    private const int MaxTextLines = 2;

    public static Border Create(OverlayCell cell)
    {
        var border = new Border
        {
            Width = Width,
            Height = Height,
            Padding = new Thickness(Padding),
            Background = cell.Background,
            BorderBrush = cell.Outline ?? cell.Background,
            BorderThickness = new Thickness(OutlineWidth),
            CornerRadius = new CornerRadius(Radius),
            Child = CreateContent(cell),
        };
        if (cell.IsActive)
        {
            // 塗りつぶした色の上では、テーマに関係なく白い文字
            border.RequestedTheme = ElementTheme.Dark;
        }

        return border;
    }

    private static StackPanel CreateContent(OverlayCell cell)
    {
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (cell.Caption.Length > 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = cell.Caption,
                FontSize = CaptionFontSize,
                Opacity = CaptionOpacity,
                HorizontalAlignment = HorizontalAlignment.Center,
            });
        }

        panel.Children.Add(new TextBlock
        {
            Text = cell.Text,
            FontSize = TextFontSize,
            MaxLines = MaxTextLines,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.Wrap,
        });
        return panel;
    }
}
