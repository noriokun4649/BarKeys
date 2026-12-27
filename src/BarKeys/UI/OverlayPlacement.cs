using System.Drawing;
using BarKeys.Interop;
using BarKeys.Model;

namespace BarKeys.UI;

/// <summary>画面表示の座標の計算</summary>
internal static class OverlayPlacement
{
    private const double PercentScale = 100;

    /// <summary>等倍で表示する画面の細かさ。27型 WQHD に相当</summary>
    private const double ReferenceDpi = 109;

    /// <summary>画面の細かさが違っても、見た目の大きさがそろう倍率</summary>
    /// <remarks>テレビなど画素の粗い画面と、実寸が不明な画面では Windows の拡大率を使用</remarks>
    public static double GetScale(uint rawDpi, uint effectiveDpi, int sizePercent)
    {
        double scale = Math.Max(Math.Max(rawDpi / ReferenceDpi, effectiveDpi / NativeMethods.DefaultDpi), 1);
        return scale * sizePercent / PercentScale;
    }

    /// <summary>作業領域の中での左上の座標</summary>
    public static Point Locate(Rectangle area, Size size, OverlayPosition position)
    {
        int right = area.Right - size.Width;
        int bottom = area.Bottom - size.Height;
        int center = area.Left + ((area.Width - size.Width) / 2);
        int middle = area.Top + ((area.Height - size.Height) / 2);

        return position switch
        {
            OverlayPosition.TopLeft => new Point(area.Left, area.Top),
            OverlayPosition.TopCenter => new Point(center, area.Top),
            OverlayPosition.TopRight => new Point(right, area.Top),
            OverlayPosition.BottomLeft => new Point(area.Left, bottom),
            OverlayPosition.BottomCenter => new Point(center, bottom),
            OverlayPosition.MiddleLeft => new Point(area.Left, middle),
            OverlayPosition.MiddleRight => new Point(right, middle),
            _ => new Point(right, bottom),
        };
    }
}
