using BarKeys.Actions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace BarKeys.UI;

/// <content>ショートカットキーの編集</content>
public partial class MainWindow
{
    private void LoadHotkey()
    {
        KeyNames.TryParse(SelectedAction.Value, out Hotkey hotkey);
        HotkeyBox.Text = KeyNames.Display(SelectedAction.Value);
        SpecialKeyBox.SelectValue(hotkey.Key);

        List<int> modifiers = [.. hotkey.AllKeys.Where(KeyNames.IsModifier)];
        ControlBox.IsChecked = modifiers.Contains(VirtualKeys.Control);
        ShiftBox.IsChecked = modifiers.Contains(VirtualKeys.Shift);
        AltBox.IsChecked = modifiers.Contains(VirtualKeys.Alt);
        WinBox.IsChecked = modifiers.Contains(VirtualKeys.LeftWin);
    }

    private void OnHotkeyKeyDown(object sender, KeyRoutedEventArgs e)
    {
        e.Handled = true;
        int virtualKey = (int)e.Key;
        if (virtualKey == VirtualKeys.None || KeyNames.IsModifier(virtualKey))
        {
            return;
        }

        List<int> modifiers = CreateModifiers(
            IsKeyDown(VirtualKey.LeftWindows) || IsKeyDown(VirtualKey.RightWindows),
            IsKeyDown(VirtualKey.Control),
            IsKeyDown(VirtualKey.Menu),
            IsKeyDown(VirtualKey.Shift));
        SetHotkey([.. modifiers, virtualKey]);
    }

    private void OnModifierChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        List<int> keys = GetCheckedModifiers();
        KeyNames.TryParse(SelectedAction.Value, out Hotkey hotkey);
        if (hotkey.Key != VirtualKeys.None && !KeyNames.IsModifier(hotkey.Key))
        {
            keys.Add(hotkey.Key);
        }

        SetHotkey(keys);
    }

    private void OnSpecialKeySelected(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoading && SpecialKeyBox.TryGetValue(out int virtualKey) && !IsCurrentKey(virtualKey))
        {
            SetHotkey([.. GetCheckedModifiers(), virtualKey]);
        }
    }

    private bool IsCurrentKey(int virtualKey)
    {
        return KeyNames.TryParse(SelectedAction.Value, out Hotkey hotkey) && hotkey.Key == virtualKey;
    }

    private List<int> GetCheckedModifiers()
    {
        return CreateModifiers(IsChecked(WinBox), IsChecked(ControlBox), IsChecked(AltBox), IsChecked(ShiftBox));
    }

    private static List<int> CreateModifiers(bool hasWin, bool hasControl, bool hasAlt, bool hasShift)
    {
        (bool IsIncluded, int VirtualKey)[] candidates =
        [
            (hasWin, VirtualKeys.LeftWin),
            (hasControl, VirtualKeys.Control),
            (hasAlt, VirtualKeys.Alt),
            (hasShift, VirtualKeys.Shift),
        ];
        return [.. candidates.Where(candidate => candidate.IsIncluded).Select(candidate => candidate.VirtualKey)];
    }

    /// <summary>末尾を主キーとするショートカットの設定</summary>
    private void SetHotkey(IReadOnlyList<int> virtualKeys)
    {
        string value = string.Empty;
        if (virtualKeys.Count > 0)
        {
            value = KeyNames.Format(virtualKeys.SkipLast(1), virtualKeys[^1]);
        }

        SelectedAction.ChangeValue(value);
        _isLoading = true;
        LoadHotkey();
        RefreshKeyCaps();
        _isLoading = false;
        CommitEdit();
    }
}
