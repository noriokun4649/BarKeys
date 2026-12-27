using BarKeys.Model;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace BarKeys.UI;

/// <summary>オープンソースライセンスの一覧</summary>
internal static class LicenseDialog
{
    private const double DialogWidth = 760;
    private const double ListWidth = 700;
    private const double TextFontSize = 12;
    private const double Spacing = 4;

    /// <summary>右端のスクロールバーを避ける余白</summary>
    private const double ScrollBarMargin = 16;
    private const string MaxWidthKey = "ContentDialogMaxWidth";

    public static ContentDialog Create(XamlRoot root, IEnumerable<LicenseSection> sections)
    {
        var list = new StackPanel { Spacing = Spacing, Padding = new Thickness(0, 0, ScrollBarMargin, 0) };
        foreach (LicenseSection section in sections)
        {
            list.Children.Add(CreateItem(section));
        }

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = "オープンソースライセンス",
            Content = new ScrollViewer { Content = list, Width = ListWidth },
            CloseButtonText = "閉じる",
        };
        dialog.Resources[MaxWidthKey] = DialogWidth;
        return dialog;
    }

    private static Expander CreateItem(LicenseSection section)
    {
        var item = new Expander
        {
            Header = section.Title,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };

        // 長い文書を開くまで作らないための遅延
        item.Expanding += (sender, _) => sender.Content ??= new TextBlock
        {
            Text = section.Text,
            FontFamily = new FontFamily("Consolas, Yu Gothic UI"),
            FontSize = TextFontSize,
            IsTextSelectionEnabled = true,
            TextWrapping = TextWrapping.Wrap,
        };
        return item;
    }
}
