using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BarKeys.UI;

/// <summary>項目名と説明を左、操作欄を右に置く設定の1項目</summary>
public sealed partial class SettingCard : ContentControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingCard), new PropertyMetadata(string.Empty));

    private const string DescriptionTextName = "DescriptionText";

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild(DescriptionTextName) is TextBlock text)
        {
            text.SetVisible(Description.Length > 0);
        }
    }
}
