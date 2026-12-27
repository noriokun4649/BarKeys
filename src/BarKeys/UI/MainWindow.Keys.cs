using System.Runtime.InteropServices;
using BarKeys.Actions;
using BarKeys.Device;
using BarKeys.Model;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;

namespace BarKeys.UI;

/// <content>キーの割り当ての編集</content>
public partial class MainWindow
{
    private const string AnyFileType = "*";

    private static string MarkIfSet(string name, KeyAction action)
    {
        if (action.IsSet)
        {
            return $"{name} ●";
        }

        return name;
    }

    private static string FindProblem(KeyAction action)
    {
        switch (action.Type)
        {
            case ActionType.Macro:
                return FindMacroProblem(action.Value);
            case ActionType.Open:
                string path = action.Value.Trim().Trim('"');
                if (Path.IsPathFullyQualified(path) && !Path.Exists(path))
                {
                    return "このファイルまたはフォルダーは見つかりません。";
                }

                break;
            case ActionType.Timer when !TimerDuration.TryParse(action.Value, out _):
                return "時間は「3」(3分)や「1:30」(1分30秒)のように入力してください。";
        }

        return string.Empty;
    }

    private static IReadOnlyList<AudioDevice> GetOutputs()
    {
        try
        {
            return AudioDevices.GetOutputs();
        }
        catch (COMException)
        {
            return [];
        }
    }

    private static string FindMacroProblem(string script)
    {
        try
        {
            MacroScript.Parse(script);
            return string.Empty;
        }
        catch (FormatException exception)
        {
            return exception.Message;
        }
    }

    private void LoadKey()
    {
        _isLoading = true;
        RecordButton.IsChecked = false;
        _app.History.Seal();
        UpdateHistoryButtons();
        _texts.SetText(KeyLabelBox, SelectedKey.Label);
        LoadAlternate();
        TypeBox.SelectValue(SelectedAction.Type);
        LoadAction();
        RefreshKeyCaps();
        _isLoading = false;
    }

    private void LoadAlternate()
    {
        bool hasAlternate = FirstAction.Alternate is not null;
        _isAlternate &= hasAlternate;
        AlternatePanel.SetVisible(FirstAction.IsSet);
        AlternateBox.IsChecked = hasAlternate;
        AlternateButtons.SetVisible(hasAlternate);
        FirstActionButton.IsChecked = !_isAlternate;
        SecondActionButton.IsChecked = _isAlternate;
    }

    private void LoadAction()
    {
        KeyAction action = SelectedAction;
        HotkeyPanel.SetVisible(action.Type == ActionType.Hotkey);
        TextPanel.SetVisible(action.Type == ActionType.Text);
        OpenPanel.SetVisible(action.Type == ActionType.Open);
        MacroPanel.SetVisible(action.Type == ActionType.Macro);
        LayerPanel.SetVisible(action.Type == ActionType.Layer);
        MicrophonePanel.SetVisible(action.Type == ActionType.Microphone);
        VolumePanel.SetVisible(action.Type == ActionType.AppVolume);
        OutputPanel.SetVisible(action.Type == ActionType.AudioOutput);
        TimerPanel.SetVisible(action.Type == ActionType.Timer);

        _texts.SetText(TextValueBox, string.Empty);
        _texts.SetText(OpenValueBox, string.Empty);
        _texts.SetText(MacroValueBox, string.Empty);
        switch (action.Type)
        {
            case ActionType.Hotkey:
                LoadHotkey();
                break;
            case ActionType.Text:
                _texts.SetText(TextValueBox, action.Value);
                TextEnterBox.IsChecked = action.Enter;
                break;
            case ActionType.Open:
                _texts.SetText(OpenValueBox, action.Value);
                _texts.SetText(OpenArgumentsBox, action.Arguments);
                OpenActivateBox.IsChecked = action.Activate;
                break;
            case ActionType.Macro:
                _texts.SetText(MacroValueBox, action.Value);
                _texts.SetText(MacroRepeatBox, action.Repeat.ToString());
                MacroEndlessBox.IsChecked = action.Endless;
                MacroRepeatBox.IsEnabled = !action.Endless;
                UpdateMacroView();
                break;
            case ActionType.Layer:
                TargetLayerBox.ItemsSource = Layers.Select(layer => new Choice<string>(layer.Id, layer.Name)).ToList();
                TargetLayerBox.SelectValue(action.Value);
                LayerOnceBox.IsChecked = action.Once;
                break;
            case ActionType.AppVolume:
                VolumeBox.SelectValue(action.Value);
                break;
            case ActionType.AudioOutput:
                LoadOutputs(action);
                break;
            case ActionType.Timer:
                _texts.SetText(TimerValueBox, action.Value);
                break;
        }

        ShowProblem();
    }

    private void LoadOutputs(KeyAction action)
    {
        List<Choice<string>> choices =
        [
            new(string.Empty, "順番に切り替える"),
            .. GetOutputs().Select(output => new Choice<string>(output.Id, output.Name)),
        ];
        if (choices.TrueForAll(choice => choice.Value != action.Value))
        {
            choices.Add(new Choice<string>(action.Value, $"{action.Name}(未接続)"));
        }

        OutputBox.ItemsSource = choices;
        OutputBox.SelectValue(action.Value);
    }

    private void RefreshKeyCaps()
    {
        var elements = new List<FrameworkElement>();
        for (int index = 0; index < _keyCaps.Length; index++)
        {
            RadioButton keyCap = _keyCaps[index];
            keyCap.Content = KeyCapContent.Create(index + 1, SelectedLayer.Keys[index], Layers);
            keyCap.BorderBrush = BrushFactory.Create(SelectedLayer.Color);
            keyCap.IsChecked = index == _keyIndex;
            elements.Add(keyCap);
        }

        UpdateKeyCapNames();
        elements.Add(new TextBlock
        {
            Text = "レイヤー\nボタン",
            Style = (Style)RootGrid.Resources[CaptionStyle],
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        });
        if (_app.Config.Settings.Reversed)
        {
            elements.Reverse();
        }

        PlaceKeyCaps(elements);
        RefreshKeyDetails();
    }

    /// <summary>キーの配置。順番が同じ間は、操作中の選択を保つために置き直さない</summary>
    private void PlaceKeyCaps(List<FrameworkElement> elements)
    {
        if (KeyRow.Children.Count > 0 && Grid.GetColumn(_keyCaps[0]) == elements.IndexOf(_keyCaps[0]))
        {
            return;
        }

        KeyRow.Children.Clear();
        KeyRow.ColumnDefinitions.Clear();
        foreach (FrameworkElement element in elements)
        {
            Grid.SetColumn(element, KeyRow.ColumnDefinitions.Count);
            KeyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            KeyRow.Children.Add(element);
        }
    }

    private void RefreshKeyDetails()
    {
        KeyLabelBox.PlaceholderText = "自動";
        string automaticLabel = KeyLabels.CreateAutomatic(SelectedKey, Layers);
        if (automaticLabel.Length > 0)
        {
            KeyLabelBox.PlaceholderText = $"自動: {automaticLabel}";
        }

        TapTab.Content = MarkIfSet("短押し", SelectedKey.Tap);
        DoubleTab.Content = MarkIfSet("2回押し", SelectedKey.DoubleTap);
        HoldTab.Content = MarkIfSet("長押し", SelectedKey.Hold);
        GestureHintText.Text = GetGestureHint();
    }

    private string GetGestureHint()
    {
        if (SelectedKey.Hold.IsSet)
        {
            return "長押しを設定したキーは、短押しの反応が最大0.6秒ほど遅くなります(本体が触れ続けているかを約0.5秒ごとにしか知らせないため)。";
        }

        if (SelectedKey.DoubleTap.IsSet)
        {
            return "2回押しを設定したキーは、短押しの反応が判定の分だけ少し遅くなります。";
        }

        return string.Empty;
    }

    private void ShowProblem()
    {
        ProblemText.Text = FindProblem(SelectedAction);
        ProblemText.SetVisible(ProblemText.Text.Length > 0);
    }

    private void OnGestureSelected(object sender, RoutedEventArgs e)
    {
        if (!_isLoading)
        {
            _gesture = (Gesture)((FrameworkElement)sender).Tag;
            _isAlternate = false;
            LoadKey();
        }
    }

    private void OnKeyEdited(object sender, RoutedEventArgs e)
    {
        if (!_isLoading && !_texts.IsUnchanged(sender))
        {
            SelectedKey.Label = KeyLabelBox.Text;
            RefreshKeyCaps();
            CommitEdit();
        }
    }

    private void OnTypeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && TypeBox.TryGetValue(out ActionType type) && type != SelectedAction.Type)
        {
            SelectedAction.Reset(type);
            LoadKey();
            CommitEdit();
        }
    }

    private void OnAlternateChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        FirstAction.Alternate = null;
        _isAlternate = IsChecked(AlternateBox);
        if (_isAlternate)
        {
            FirstAction.Alternate = new KeyAction();
        }

        LoadKey();
        CommitEdit();
    }

    private void OnAlternateSelected(object sender, RoutedEventArgs e)
    {
        if (!_isLoading)
        {
            _isAlternate = IsChecked(SecondActionButton);
            LoadKey();
        }
    }

    /// <summary>差し込み項目のカーソル位置への追加</summary>
    private void OnInsertClicked(object sender, RoutedEventArgs e)
    {
        TextValueBox.SelectedText = (string)((FrameworkElement)sender).Tag;
        TextValueBox.SelectionStart += TextValueBox.SelectionLength;
        TextValueBox.SelectionLength = 0;
        TextValueBox.Focus(FocusState.Programmatic);
    }

    private void OnValueEdited(object sender, RoutedEventArgs e)
    {
        if (_isLoading || _texts.IsUnchanged(sender))
        {
            return;
        }

        KeyAction action = SelectedAction;
        switch (action.Type)
        {
            case ActionType.Text:
                action.ChangeValue(TextBoxTracker.GetText(TextValueBox));
                action.Enter = IsChecked(TextEnterBox);
                break;
            case ActionType.Open:
                action.ChangeValue(OpenValueBox.Text);
                action.Arguments = OpenArgumentsBox.Text;
                action.Activate = IsChecked(OpenActivateBox);
                break;
            case ActionType.Macro:
                action.ChangeValue(TextBoxTracker.GetText(MacroValueBox));
                action.Endless = IsChecked(MacroEndlessBox);
                MacroRepeatBox.IsEnabled = !action.Endless;
                if (int.TryParse(MacroRepeatBox.Text, out int repeat) && repeat is >= KeyAction.MinRepeat and <= KeyAction.MaxRepeat)
                {
                    action.Repeat = repeat;
                }

                break;
            case ActionType.Layer:
                action.Once = IsChecked(LayerOnceBox);
                if (TargetLayerBox.TryGetValue(out string? layerId))
                {
                    action.ChangeValue(layerId!);
                }

                break;
            case ActionType.AppVolume when VolumeBox.TryGetValue(out string? change):
                action.ChangeValue(change!);
                break;
            case ActionType.AudioOutput when OutputBox.SelectedItem is Choice<string> output:
                action.ChangeValue(output.Value);
                action.Name = string.Empty;
                if (output.Value.Length > 0)
                {
                    action.Name = output.Text;
                }

                break;
            case ActionType.Timer:
                action.ChangeValue(TimerValueBox.Text);
                break;
        }

        RefreshKeyCaps();
        ShowProblem();
        CommitEdit();
    }

    private async void OnBrowseFileClicked(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker(AppWindow.Id);
        picker.FileTypeFilter.Add(AnyFileType);
        if (await picker.PickSingleFileAsync() is { } file)
        {
            OpenValueBox.Text = file.Path;
        }
    }

    private async void OnBrowseFolderClicked(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker(AppWindow.Id);
        if (await picker.PickSingleFolderAsync() is { } folder)
        {
            OpenValueBox.Text = folder.Path;
        }
    }
}
