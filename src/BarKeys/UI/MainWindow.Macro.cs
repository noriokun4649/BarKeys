using System.Collections.ObjectModel;
using BarKeys.Actions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace BarKeys.UI;

/// <content>マクロの一覧での編集</content>
public partial class MainWindow
{
    private const string ArgumentBoxName = "ArgumentBox";

    private readonly ObservableCollection<MacroLineItem> _macroItems = [];

    private static MacroLineItem GetMacroItem(object sender)
    {
        return (MacroLineItem)((FrameworkElement)sender).Tag;
    }

    /// <summary>一覧と文字の編集欄の切替。記録中は文字の編集欄</summary>
    private void UpdateMacroView()
    {
        bool isText = IsChecked(MacroTextModeBox) || IsChecked(RecordButton);
        MacroValueBox.SetVisible(isText);
        MacroListPanel.SetVisible(!isText);
        if (!isText)
        {
            LoadMacroLines();
        }
    }

    private void LoadMacroLines()
    {
        _macroItems.Clear();
        foreach (MacroLine line in MacroLine.ParseAll(SelectedAction.Value))
        {
            AddMacroItem(line);
        }
    }

    private void AddMacroItem(MacroLine line)
    {
        var item = new MacroLineItem(line);
        item.PropertyChanged += (_, _) => ApplyMacroLines();
        _macroItems.Add(item);
    }

    private void ApplyMacroLines()
    {
        CommitMacro(MacroLine.FormatAll(_macroItems.Select(item => item.Line)));
    }

    /// <summary>一覧または記録からの、マクロの内容の反映</summary>
    private void CommitMacro(string script)
    {
        _texts.SetText(MacroValueBox, script);
        SelectedAction.ChangeValue(script);
        RefreshKeyCaps();
        ShowProblem();
        CommitEdit();
    }

    private void FocusMacroLine(MacroLineItem item)
    {
        MacroList.UpdateLayout();
        if (MacroList.ContainerFromItem(item) is ListViewItem { ContentTemplateRoot: FrameworkElement root } container
            && root.FindName(ArgumentBoxName) is TextBox textBox)
        {
            textBox.Focus(FocusState.Programmatic);
            textBox.SelectionStart = textBox.Text.Length;
            container.StartBringIntoView();
        }
    }

    private void OnMacroViewChanged(object sender, RoutedEventArgs e)
    {
        UpdateMacroView();
    }

    private void OnAddMacroLineClicked(object sender, RoutedEventArgs e)
    {
        AddMacroItem(new MacroLine(MacroLine.PressCommand, string.Empty));
        FocusMacroLine(_macroItems[^1]);
    }

    private void OnDeleteMacroLineClicked(object sender, RoutedEventArgs e)
    {
        _macroItems.Remove(GetMacroItem(sender));
        ApplyMacroLines();
    }

    private void OnMacroLinesReordered(ListViewBase sender, DragItemsCompletedEventArgs e)
    {
        ApplyMacroLines();
    }

    /// <summary>Alt+↑↓ での並べ替え</summary>
    private void OnMacroLineKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (!IsKeyDown(VirtualKey.Menu) || e.Key is not (VirtualKey.Up or VirtualKey.Down))
        {
            return;
        }

        e.Handled = true;
        int offset = 1;
        if (e.Key == VirtualKey.Up)
        {
            offset = -1;
        }

        MacroLineItem item = GetMacroItem(sender);
        int source = _macroItems.IndexOf(item);
        int destination = source + offset;
        if (destination >= 0 && destination < _macroItems.Count)
        {
            _macroItems.Move(source, destination);
            ApplyMacroLines();
            FocusMacroLine(item);
        }
    }
}
