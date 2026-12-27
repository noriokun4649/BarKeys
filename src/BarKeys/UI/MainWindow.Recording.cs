using System.Text;
using BarKeys.Actions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace BarKeys.UI;

/// <content>マクロのキー操作の記録</content>
public partial class MainWindow
{
    /// <summary>記録に残す最短の間隔</summary>
    private const int MinRecordedWaitMs = 10;

    private long? _lastRecordedAt;

    private void OnRecordClicked(object sender, RoutedEventArgs e)
    {
        _lastRecordedAt = null;
        bool isRecording = IsChecked(RecordButton);
        UpdateMacroView();

        // 記録中の日本語入力の防止
        MacroValueBox.IsReadOnly = isRecording;
        if (isRecording)
        {
            MacroValueBox.UpdateLayout();
            MacroValueBox.Focus(FocusState.Programmatic);
            MacroValueBox.SelectionStart = MacroValueBox.Text.Length;
        }
    }

    private void OnMacroKeyDown(object sender, KeyRoutedEventArgs e)
    {
        RecordKey(e, MacroScript.DownCommand, e.KeyStatus.WasKeyDown);
    }

    private void OnMacroKeyUp(object sender, KeyRoutedEventArgs e)
    {
        RecordKey(e, MacroScript.UpCommand, isRepeat: false);
    }

    private void RecordKey(KeyRoutedEventArgs e, string command, bool isRepeat)
    {
        if (!IsChecked(RecordButton))
        {
            return;
        }

        e.Handled = true;
        int virtualKey = (int)e.Key;
        if (!isRepeat && virtualKey != VirtualKeys.None)
        {
            AppendRecordedLines($"{command} {KeyNames.GetName(virtualKey)}");
        }
    }

    private void AppendRecordedLines(string line)
    {
        var script = new StringBuilder(TextBoxTracker.GetText(MacroValueBox));
        if (script.Length > 0 && script[^1] != '\n')
        {
            script.AppendLine();
        }

        long now = Environment.TickCount64;
        long? elapsed = now - _lastRecordedAt;
        if (elapsed >= MinRecordedWaitMs)
        {
            script.AppendLine($"{MacroScript.WaitCommand} {elapsed}");
        }

        script.AppendLine(line);
        _lastRecordedAt = now;
        CommitMacro(script.ToString());
        MacroValueBox.SelectionStart = MacroValueBox.Text.Length;
    }
}
