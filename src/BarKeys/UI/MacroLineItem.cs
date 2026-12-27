using System.ComponentModel;
using System.Runtime.CompilerServices;
using BarKeys.Actions;

namespace BarKeys.UI;

/// <summary>マクロの一覧の1行</summary>
public sealed class MacroLineItem(MacroLine line) : INotifyPropertyChanged
{
    private const string DefaultWait = "100";

    private MacroLine _line = line;

    public event PropertyChangedEventHandler? PropertyChanged;

    public static List<Choice<string>> Commands { get; } =
    [
        new(MacroLine.PressCommand, "キーを押す"),
        new(MacroScript.TextCommand, "文章を入力"),
        new(MacroScript.WaitCommand, "待つ(ミリ秒)"),
        new(MacroScript.ClickCommand, "クリック"),
        new(MacroScript.DownCommand, "押したままにする"),
        new(MacroScript.UpCommand, "離す"),
        new(MacroLine.CommentCommand, "メモ"),
    ];

    public MacroLine Line => _line;

    /// <summary>操作の種類。変更時は種類に合う初期値を設定</summary>
    public string Command
    {
        get => _line.Command;
        set
        {
            if (value is null || value == _line.Command)
            {
                return;
            }

            _line = new MacroLine(value, GetInitialArgument(value));
            Notify(nameof(CommandIndex));
            Notify(nameof(Argument));
        }
    }

    /// <summary>選択肢の中での操作の種類の位置</summary>
    public int CommandIndex
    {
        get => Commands.FindIndex(choice => choice.Value == Command);
        set
        {
            if (value >= 0)
            {
                Command = Commands[value].Value;
            }
        }
    }

    public string Argument
    {
        get => _line.Argument;
        set
        {
            if (value != _line.Argument)
            {
                _line = _line with { Argument = value };
                Notify();
            }
        }
    }

    private string GetInitialArgument(string command)
    {
        return command switch
        {
            MacroScript.WaitCommand => DefaultWait,
            MacroScript.ClickCommand => MacroScript.LeftButton,
            _ when _line.Command is MacroScript.WaitCommand or MacroScript.ClickCommand => string.Empty,
            _ => _line.Argument,
        };
    }

    private void Notify([CallerMemberName] string name = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
