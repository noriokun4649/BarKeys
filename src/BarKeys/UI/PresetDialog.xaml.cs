using BarKeys.Model;
using Microsoft.UI.Xaml.Controls;

namespace BarKeys.UI;

/// <summary>プリセットの選択画面</summary>
public sealed partial class PresetDialog : ContentDialog
{
    private readonly List<PresetListItem> _items = [.. Presets.All.Select(PresetListItem.Create)];

    public PresetDialog()
    {
        InitializeComponent();
        PresetList.ItemsSource = _items;
    }

    /// <summary>選択されたプリセット(一覧順)</summary>
    public IReadOnlyList<Preset> SelectedPresets =>
        [.. _items.Where(PresetList.SelectedItems.Contains).Select(item => item.Preset)];

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int count = PresetList.SelectedItems.Count;
        IsPrimaryButtonEnabled = count > 0;
        CountText.Text = string.Empty;
        if (count > 0)
        {
            CountText.Text = $"{count}件を選択中";
        }
    }
}
