namespace BarKeys.Actions;

/// <summary>1行1操作のマクロの解析</summary>
/// <example>Ctrl+C / wait 200 / text こんにちは / down Shift / up Shift / click left</example>
public static class MacroScript
{
    public const string TextCommand = "text";
    public const string WaitCommand = "wait";
    public const string ClickCommand = "click";
    public const string DownCommand = "down";
    public const string UpCommand = "up";
    public const string LeftButton = "left";
    public const string RightButton = "right";

    private const char CommentMark = '#';
    private const char Separator = ' ';
    private const int MaxWaitMs = 600_000;

    public static IReadOnlyList<MacroStep> Parse(string script)
    {
        var steps = new List<MacroStep>();
        string[] lines = script.ReplaceLineEndings("\n").Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].TrimStart();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith(CommentMark))
            {
                continue;
            }

            MacroStep step = ParseLine(line)
                ?? throw new FormatException($"{index + 1}行目を解釈できません: {line.Trim()}");
            steps.Add(step);
        }

        return steps;
    }

    /// <summary>最初の空白での、操作の種類と内容の分割</summary>
    internal static (string Command, string Argument) SplitLine(string line)
    {
        int length = line.IndexOf(Separator);
        if (length < 0)
        {
            return (line.TrimEnd().ToLowerInvariant(), string.Empty);
        }

        return (line[..length].TrimEnd().ToLowerInvariant(), line[(length + 1)..]);
    }

    private static MacroStep? ParseLine(string line)
    {
        (string command, string argument) = SplitLine(line);

        return command switch
        {
            TextCommand when argument.Length > 0 => new MacroStep(MacroStepKind.Text) { Text = argument },
            WaitCommand => ParseWait(argument),
            ClickCommand => ParseClick(argument),
            DownCommand when argument.Length > 0 => ParseDown(argument),
            UpCommand when argument.Length > 0 => ParseKey(MacroStepKind.Up, argument),
            _ => ParsePress(line),
        };
    }

    private static MacroStep? ParseWait(string argument)
    {
        if (!int.TryParse(argument, out int milliseconds) || milliseconds is < 0 or > MaxWaitMs)
        {
            return null;
        }

        return new MacroStep(MacroStepKind.Wait) { Duration = TimeSpan.FromMilliseconds(milliseconds) };
    }

    private static MacroStep? ParseClick(string argument)
    {
        return argument.Trim().ToLowerInvariant() switch
        {
            LeftButton or "" => new MacroStep(MacroStepKind.Click),
            RightButton => new MacroStep(MacroStepKind.Click) { IsRightClick = true },
            _ => null,
        };
    }

    private static MacroStep? ParseDown(string argument)
    {
        MacroStep? step = ParseKey(MacroStepKind.Down, argument);

        // Win+F16(終了画面)の誤発動防止
        if (step is not null && KeyNames.IsWin(step.Hotkey.Key))
        {
            throw new FormatException("Win キーは押し続けられません。\"Win+D\" のように1行で書いてください。");
        }

        return step;
    }

    private static MacroStep? ParseKey(MacroStepKind kind, string argument)
    {
        if (!KeyNames.TryParseKey(argument, out int virtualKey))
        {
            return null;
        }

        return new MacroStep(kind) { Hotkey = new Hotkey([], virtualKey) };
    }

    private static MacroStep? ParsePress(string line)
    {
        if (!KeyNames.TryParse(line, out Hotkey hotkey))
        {
            return null;
        }

        return new MacroStep(MacroStepKind.Press) { Hotkey = hotkey };
    }
}
