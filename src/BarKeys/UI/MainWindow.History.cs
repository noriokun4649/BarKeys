using BarKeys.Device;
using BarKeys.Model;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace BarKeys.UI;

/// <content>編集の取り消しとやり直し</content>
public partial class MainWindow
{
    private void UpdateHistoryButtons()
    {
        UndoButton.IsEnabled = _app.History.CanUndo;
        RedoButton.IsEnabled = _app.History.CanRedo;
        RevertButton.IsEnabled = _app.History.Capture() != _initialState;
    }

    private void OnUndoClicked(object sender, RoutedEventArgs e)
    {
        ShowEditedPlace(_app.History.Undo());
    }

    private void OnRedoClicked(object sender, RoutedEventArgs e)
    {
        ShowEditedPlace(_app.History.Redo());
    }

    private void OnRevertClicked(object sender, RoutedEventArgs e)
    {
        EditPlace place = CurrentPlace;
        _app.History.RevertTo(_initialState, place);
        ShowEditedPlace(place);
    }

    private static bool IsKeyDown(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }

    private void OnHistoryKeyDown(object sender, KeyRoutedEventArgs e)
    {
        // キー入力欄とマクロ記録の優先
        if (HotkeyBox.FocusState != FocusState.Unfocused || IsChecked(RecordButton) || !IsKeyDown(VirtualKey.Control))
        {
            return;
        }

        switch (IsKeyDown(VirtualKey.Shift), e.Key)
        {
            case (false, VirtualKey.Z):
                e.Handled = true;
                ShowEditedPlace(_app.History.Undo());
                break;
            case (false, VirtualKey.Y):
            case (true, VirtualKey.Z):
                e.Handled = true;
                ShowEditedPlace(_app.History.Redo());
                break;
        }
    }

    /// <summary>変更箇所の表示</summary>
    private void ShowEditedPlace(EditPlace? place)
    {
        if (place is null)
        {
            return;
        }

        _app.ApplyEdit();
        _isLoading = true;
        LoadSettings();
        PageIndex = place.TabIndex;
        _keyIndex = place.KeyIndex;
        _gesture = place.Gesture;
        GetGestureButton(place.Gesture).IsChecked = true;
        LoadLayers(Layers.FirstOrDefault(layer => layer.Id == place.LayerId) ?? Layers[^1]);
        if (GetFocusedElement() is TextBox textBox)
        {
            textBox.SelectionStart = textBox.Text.Length;
        }

        UpdateStatus();
    }

    private RadioButton GetGestureButton(Gesture gesture)
    {
        return gesture switch
        {
            Gesture.DoubleTap => DoubleTab,
            Gesture.Hold => HoldTab,
            _ => TapTab,
        };
    }
}
