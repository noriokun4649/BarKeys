using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using ColorTranslator = System.Drawing.ColorTranslator;

namespace BarKeys.UI;

/// <summary>色指定からのブラシの作成</summary>
public static class BrushFactory
{
    private static readonly Color s_fallbackColor = Colors.SteelBlue;

    public static SolidColorBrush Create(string color, byte alpha = byte.MaxValue)
    {
        Color parsed = Parse(color);
        parsed.A = alpha;
        return new SolidColorBrush(parsed);
    }

    /// <param name="color">元の色</param>
    /// <param name="shade">明るさの割合。1 は元のまま</param>
    public static SolidColorBrush CreateShaded(string color, double shade)
    {
        Color parsed = Parse(color);
        return new SolidColorBrush(Color.FromArgb(
            byte.MaxValue,
            (byte)(parsed.R * shade),
            (byte)(parsed.G * shade),
            (byte)(parsed.B * shade)));
    }

    /// <summary>色の解析。不正な指定時は既定色</summary>
    public static Color Parse(string color)
    {
        try
        {
            System.Drawing.Color parsed = ColorTranslator.FromHtml(color);
            return Color.FromArgb(byte.MaxValue, parsed.R, parsed.G, parsed.B);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            return s_fallbackColor;
        }
    }
}
