using Microsoft.UI.Xaml;

namespace BarKeys.UI;

/// <summary>表示状態の切替</summary>
internal static class VisibilityExtensions
{
    public static void SetVisible(this UIElement element, bool isVisible)
    {
        element.Visibility = Visibility.Collapsed;
        if (isVisible)
        {
            element.Visibility = Visibility.Visible;
        }
    }
}
