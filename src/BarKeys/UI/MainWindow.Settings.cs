using System.ComponentModel;
using BarKeys.Actions;
using BarKeys.Device;
using BarKeys.Interop;
using BarKeys.Model;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;

namespace BarKeys.UI;

/// <content>全体の設定とバックアップ</content>
public partial class MainWindow
{
    private const string BackupFileType = ".json";
    private const double MillisecondsPerSecond = 1000;

    /// <summary>Windows 側の設定の変更で想定する失敗</summary>
    private static bool IsSystemFailure(Exception exception)
    {
        return exception is InvalidOperationException or Win32Exception or IOException or UnauthorizedAccessException;
    }

    private void LoadSettings()
    {
        Settings settings = _app.Config.Settings;
        AdminBox.IsOn = _app.AdminSwitch.IsEnabled;
        AdminBox.IsEnabled = Elevation.CanSwitch;
        AutoStartBox.IsOn = AutoStart.IsEnabled(_app.AdminSwitch.IsEnabled);
        StartsInTrayBox.IsOn = settings.StartsInTray;
        AutoSwitchBox.IsOn = settings.AutoSwitch;
        ReversedBox.IsOn = settings.Reversed;
        OverlayBox.SelectValue(settings.Overlay);
        PositionBox.SelectValue(settings.Position);
        VerticalBox.IsOn = settings.Vertical;
        TransparencySlider.Value = settings.Transparency;
        OverlaySizeSlider.Value = settings.OverlaySize;
        OverlayTimeSlider.Value = settings.OverlayMs;
        FullScreenBox.IsOn = settings.HideOnFullScreen;
        UpdateOverlayOptions(settings.Overlay);
        LoadDisplays();
        HoldSlider.Value = settings.HoldMs;
        DoubleSlider.Value = settings.DoubleMs;
        PathBox.Text = _app.ConfigPath;
        VersionText.Text = $"{AppInfo.Name} {AppInfo.Version}";
        CopyrightText.Text = AppInfo.Copyright;
        UpdateSliderTexts();
    }

    /// <summary>接続中のディスプレイの選択肢への反映</summary>
    private void LoadDisplays()
    {
        string selected = _app.Config.Settings.Display;
        List<Choice<string>> choices =
        [
            new(string.Empty, "メインのディスプレイ"),
            new(Settings.CursorDisplay, "カーソルがあるディスプレイ"),
            new(Settings.ActiveDisplay, "操作中のウィンドウがあるディスプレイ"),
            .. DisplayDevices.GetAll().Select(device => new Choice<string>(device.Id, DisplayDevices.Describe(device))),
        ];
        if (choices.TrueForAll(choice => choice.Value != selected))
        {
            choices.Add(new Choice<string>(selected, "未接続のディスプレイ(メインに表示)"));
        }

        DisplayBox.ItemsSource = choices;
        DisplayBox.SelectValue(selected);
    }

    private void OnDisplayListOpened(object sender, object e)
    {
        _isLoading = true;
        LoadDisplays();
        _isLoading = false;
    }

    /// <summary>表示の見た目か場所の変更と、変更後の状態での表示</summary>
    private void OnAppearanceEdited(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        OnSettingEdited(sender, e);
        _app.PreviewOverlay();
    }

    /// <summary>表示するタイミングに関係する項目だけの有効化</summary>
    private void UpdateOverlayOptions(OverlayMode mode)
    {
        OverlayTimeSlider.IsEnabled = mode == OverlayMode.OnUse;
        FullScreenBox.IsEnabled = mode == OverlayMode.Always;
    }

    private void UpdateSliderTexts()
    {
        OverlayTimeText.Text = $"{OverlayTimeSlider.Value / MillisecondsPerSecond:0.0} 秒";
        OverlaySizeText.Text = $"{OverlaySizeSlider.Value:0}%";
        TransparencyText.Text = $"{TransparencySlider.Value:0}%";
        HoldText.Text = $"{HoldSlider.Value:0} ミリ秒";
        DoubleText.Text = $"{DoubleSlider.Value:0} ミリ秒";
    }

    private void OnSettingEdited(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        Settings settings = _app.Config.Settings;
        settings.StartsInTray = StartsInTrayBox.IsOn;
        settings.AutoSwitch = AutoSwitchBox.IsOn;
        settings.Reversed = ReversedBox.IsOn;
        settings.Vertical = VerticalBox.IsOn;
        settings.Transparency = (int)TransparencySlider.Value;
        settings.HideOnFullScreen = FullScreenBox.IsOn;
        settings.OverlaySize = (int)OverlaySizeSlider.Value;
        settings.OverlayMs = (int)OverlayTimeSlider.Value;
        settings.HoldMs = (int)HoldSlider.Value;
        settings.DoubleMs = (int)DoubleSlider.Value;
        if (OverlayBox.TryGetValue(out OverlayMode overlay))
        {
            settings.Overlay = overlay;
            UpdateOverlayOptions(overlay);
        }

        if (PositionBox.TryGetValue(out OverlayPosition position))
        {
            settings.Position = position;
        }

        if (DisplayBox.TryGetValue(out string? display))
        {
            settings.Display = display ?? string.Empty;
        }

        UpdateSliderTexts();
        _isLoading = true;
        RefreshKeyCaps();
        _isLoading = false;
        CommitEdit();
    }

    private async void OnAutoStartChanged(object sender, RoutedEventArgs e)
    {
        if (!_isLoading)
        {
            await ApplySystemSettingAsync(() => AutoStart.SetEnabled(AutoStartBox.IsOn, _app.AdminSwitch.IsEnabled));
        }
    }

    private async void OnAdminChanged(object sender, RoutedEventArgs e)
    {
        if (!_isLoading)
        {
            await ApplySystemSettingAsync(() => _app.AdminSwitch.SetEnabled(AdminBox.IsOn));
        }
    }

    /// <summary>Windows 側の設定の変更。失敗か取り消しのときは、スイッチを実際の状態に戻す</summary>
    private async Task ApplySystemSettingAsync(Action apply)
    {
        try
        {
            apply();
        }
        catch (Exception exception) when (IsSystemFailure(exception))
        {
            _isLoading = true;
            LoadSettings();
            _isLoading = false;
            if (exception is not Win32Exception { NativeErrorCode: AdminMode.CancelledError })
            {
                await ShowMessageAsync($"設定を変更できませんでした。\n{exception.Message}");
            }
        }
    }

    private void OnPreviewClicked(object sender, RoutedEventArgs e)
    {
        _app.PreviewOverlay();
    }

    private async void OnExportClicked(object sender, RoutedEventArgs e)
    {
        var picker = new FileSavePicker(AppWindow.Id)
        {
            SuggestedFileName = $"{AppInfo.Name}-{DateTime.Now:yyyyMMdd}",
            DefaultFileExtension = BackupFileType,
        };
        picker.FileTypeChoices.Add($"{AppInfo.Name} の設定", new List<string> { BackupFileType });
        if (await picker.PickSaveFileAsync() is not { } file)
        {
            return;
        }

        try
        {
            _app.ExportBackup(file.Path);
            BackupText.Text = $"保存しました: {file.Path}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await ShowMessageAsync($"保存できませんでした。\n{exception.Message}");
        }
    }

    private async void OnRestoreClicked(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker(AppWindow.Id);
        picker.FileTypeFilter.Add(BackupFileType);
        if (Directory.Exists(_app.BackupFolderPath))
        {
            picker.SuggestedStartFolder = _app.BackupFolderPath;
        }

        if (await picker.PickSingleFileAsync() is { } file && await ConfirmRestoreAsync(file.Path))
        {
            await RestoreAsync(file.Path);
        }
    }

    private async Task<bool> ConfirmRestoreAsync(string path)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            Title = "ファイルから復元",
            Content = $"今のレイヤーと設定を、次の内容に置き換えますか?\n{Path.GetFileName(path)}\n\n今の設定は自動で控えを残します。",
            PrimaryButtonText = "復元",
            CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Close,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    private async Task RestoreAsync(string path)
    {
        try
        {
            string snapshotPath = _app.RestoreBackup(path, CurrentPlace);
            _isLoading = true;
            LoadSettings();
            LoadLayers(_app.Layers.Current);
            UpdateStatus();
            BackupText.Text = $"復元しました。元の設定の控え: {snapshotPath}";
        }
        catch (Exception exception) when (exception is FormatException or IOException or UnauthorizedAccessException)
        {
            await ShowMessageAsync($"復元できませんでした。今の設定は変わっていません。\n{exception.Message}");
        }
    }

    private void OnOpenBackupsClicked(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_app.BackupFolderPath);
        ShellLauncher.Open(_app.BackupFolderPath);
    }

    private async void OnShowLicenseClicked(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(AppInfo.LicensePath))
        {
            await ShowMessageAsync($"オープンソースライセンスのファイルが見つかりません。\n{AppInfo.LicensePath}");
            return;
        }

        string document = await File.ReadAllTextAsync(AppInfo.LicensePath);
        await LicenseDialog.Create(RootGrid.XamlRoot, LicenseSection.Parse(document)).ShowAsync();
    }
}
