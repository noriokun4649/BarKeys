using System.Diagnostics;
using System.Text;
using BarKeys.Model;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace BarKeys.UI;

/// <content>レイヤーの編集</content>
public partial class MainWindow
{
    private const string ProgramExtension = ".exe";
    private const string VendorFileType = ".txt";

    private static readonly char[] s_appSeparators = [',', '、'];

    /// <summary>編集欄に表示中のレイヤー</summary>
    private Layer? _loadedLayer;

    private static string RemoveProgramExtension(string app)
    {
        if (app.EndsWith(ProgramExtension, StringComparison.OrdinalIgnoreCase))
        {
            return app[..^ProgramExtension.Length];
        }

        return app;
    }

    /// <summary>ウィンドウを持つアプリの名前。終了済みの場合は null</summary>
    private static string? GetWindowedAppName(Process process)
    {
        try
        {
            if (process.MainWindowHandle == 0 || process.Id == Environment.ProcessId)
            {
                return null;
            }

            return process.ProcessName;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private void LoadLayers(Layer selectedLayer)
    {
        _isLoading = true;
        _layerItems.Clear();
        foreach (Layer layer in Layers)
        {
            _layerItems.Add(LayerListItem.Create(layer));
        }

        LayerList.SelectedIndex = Math.Max(_app.Config.Layers.IndexOf(selectedLayer), 0);
        LoadLayer();
    }

    private void LoadLayer()
    {
        _isLoading = true;
        _loadedLayer = SelectedLayer;
        _texts.SetText(LayerNameBox, SelectedLayer.Name);
        _texts.SetText(LayerAppsBox, string.Join(", ", SelectedLayer.Apps));
        InCycleBox.IsChecked = SelectedLayer.InCycle;
        PinnedBox.IsChecked = SelectedLayer.Pinned;
        LoadKey();
    }

    private void RefreshSelectedLayerItem()
    {
        _isLoading = true;
        int index = LayerList.SelectedIndex;
        _layerItems[index] = LayerListItem.Create(SelectedLayer);
        LayerList.SelectedIndex = index;
        _isLoading = false;
    }

    private void OnLayerSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && LayerList.SelectedIndex >= 0 && SelectedLayer != _loadedLayer)
        {
            LoadLayer();
        }
    }

    private void OnLayerEdited(object sender, RoutedEventArgs e)
    {
        if (_isLoading || _texts.IsUnchanged(sender))
        {
            return;
        }

        Layer layer = SelectedLayer;
        layer.Name = LayerNameBox.Text;
        layer.InCycle = IsChecked(InCycleBox);
        layer.Pinned = IsChecked(PinnedBox);
        layer.Apps =
        [
            .. LayerAppsBox.Text
                .Split(s_appSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(RemoveProgramExtension),
        ];
        RefreshSelectedLayerItem();
        CommitEdit();
    }

    private void OnSwatchClicked(object sender, RoutedEventArgs e)
    {
        SelectedLayer.Color = (string)((FrameworkElement)sender).Tag;
        RefreshSelectedLayerItem();
        CommitEdit();
        LoadLayer();
    }

    private void OnAddLayerClicked(object sender, RoutedEventArgs e)
    {
        AddLayers([new Layer { Color = LayerColors.Pick(Layers.Count) }]);
    }

    private async void OnPresetClicked(object sender, RoutedEventArgs e)
    {
        var dialog = new PresetDialog { XamlRoot = RootGrid.XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var layers = new List<Layer>();
        foreach (Preset preset in dialog.SelectedPresets)
        {
            layers.Add(preset.CreateLayer(Layers.Concat(layers)));
        }

        AddLayers(layers);
    }

    private void AddLayers(IReadOnlyList<Layer> layers)
    {
        if (layers.Count == 0)
        {
            return;
        }

        foreach (Layer layer in layers)
        {
            layer.Normalize();
            _app.Config.Layers.Add(layer);
        }

        CommitEdit();
        LoadLayers(layers[0]);
    }

    private async void OnDeleteLayerClicked(object sender, RoutedEventArgs e)
    {
        if (Layers.Count == 1)
        {
            await ShowMessageAsync("最後のレイヤーは削除できません。");
            return;
        }

        EditPlace place = CurrentPlace;
        int index = LayerList.SelectedIndex;
        _app.Config.Layers.RemoveAt(index);
        CommitEdit(place);
        LoadLayers(Layers[Math.Min(index, Layers.Count - 1)]);
    }

    private void OnMoveUpClicked(object sender, RoutedEventArgs e)
    {
        MoveSelectedLayer(-1);
    }

    private void OnMoveDownClicked(object sender, RoutedEventArgs e)
    {
        MoveSelectedLayer(1);
    }

    private void MoveSelectedLayer(int offset)
    {
        int source = LayerList.SelectedIndex;
        int destination = source + offset;
        if (source < 0 || destination < 0 || destination >= Layers.Count)
        {
            return;
        }

        EditPlace place = CurrentPlace;
        Layer layer = SelectedLayer;
        _app.Config.Layers.RemoveAt(source);
        _app.Config.Layers.Insert(destination, layer);
        CommitEdit(place);
        LoadLayers(layer);
    }

    private void OnRunningAppsOpened(object sender, object e)
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                if (GetWindowedAppName(process) is { } name)
                {
                    names.Add(name);
                }
            }
        }

        RunningAppsBox.ItemsSource = names.ToList();
    }

    private void OnRunningAppSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RunningAppsBox.SelectedItem is not string app)
        {
            return;
        }

        if (!SelectedLayer.Apps.Contains(app, StringComparer.OrdinalIgnoreCase))
        {
            LayerAppsBox.Text = string.Join(", ", SelectedLayer.Apps.Append(app));
        }

        RunningAppsBox.SelectedItem = null;
    }

    private async void OnImportClicked(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker(AppWindow.Id);
        picker.FileTypeFilter.Add(VendorFileType);
        if (Directory.Exists(VendorImport.InstalledFolderPath))
        {
            picker.SuggestedStartFolder = VendorImport.InstalledFolderPath;
        }

        IReadOnlyList<PickFileResult> files = await picker.PickMultipleFilesAsync();
        if (files.Count > 0)
        {
            await ImportFilesAsync(files.Select(file => file.Path));
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.Handled = true;
        }
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
            await ImportFilesAsync(items.Select(item => item.Path));
        }
    }

    private async Task ImportFilesAsync(IEnumerable<string> paths)
    {
        var layers = new List<Layer>();
        var errors = new StringBuilder();
        foreach (string path in paths)
        {
            try
            {
                layers.Add(VendorImport.Load(path, Layers.Count + layers.Count));
            }
            catch (Exception exception) when (exception is FormatException or IOException or UnauthorizedAccessException)
            {
                errors.AppendLine($"{Path.GetFileName(path)}: {exception.Message}");
            }
        }

        AddLayers(layers);
        if (errors.Length > 0)
        {
            await ShowMessageAsync($"読み込めなかったファイルがあります。\n\n{errors}");
        }
    }
}
