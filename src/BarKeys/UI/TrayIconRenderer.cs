using System.Drawing;
using System.Drawing.Drawing2D;

namespace BarKeys.UI;

/// <summary>トレイアイコンの描画</summary>
internal static class TrayIconRenderer
{
    private const int IconSize = 32;
    private const int Margin = 1;
    private const int CornerDiameter = 10;
    private const float FontSize = 18;
    private const float TextOffsetY = 1;
    private const float QuarterTurn = 90;
    private const float TopLeftAngle = 180;
    private const float TopRightAngle = 270;
    private const float BottomRightAngle = 0;
    private const float BottomLeftAngle = 90;

    /// <returns>アイコンのハンドル。破棄は呼び出し側</returns>
    public static nint Render(string text, string color)
    {
        Windows.UI.Color parsed = BrushFactory.Parse(color);
        using var bitmap = new Bitmap(IconSize, IconSize);
        using var graphics = Graphics.FromImage(bitmap);
        using var brush = new SolidBrush(Color.FromArgb(parsed.R, parsed.G, parsed.B));
        using GraphicsPath background = CreateRoundedSquare();
        using var font = new Font("Segoe UI", FontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(brush, background);
        graphics.DrawString(text, font, Brushes.White, new RectangleF(0, 0, IconSize, IconSize + TextOffsetY), format);
        return bitmap.GetHicon();
    }

    private static GraphicsPath CreateRoundedSquare()
    {
        const int Far = IconSize - Margin - CornerDiameter;

        var path = new GraphicsPath();
        path.AddArc(Margin, Margin, CornerDiameter, CornerDiameter, TopLeftAngle, QuarterTurn);
        path.AddArc(Far, Margin, CornerDiameter, CornerDiameter, TopRightAngle, QuarterTurn);
        path.AddArc(Far, Far, CornerDiameter, CornerDiameter, BottomRightAngle, QuarterTurn);
        path.AddArc(Margin, Far, CornerDiameter, CornerDiameter, BottomLeftAngle, QuarterTurn);
        path.CloseFigure();
        return path;
    }
}
