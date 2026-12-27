namespace BarKeys.Actions;

/// <summary>マクロの1行。一覧での編集用</summary>
/// <param name="Command">操作の種類。空文字はキーの同時押し</param>
/// <param name="Argument">操作の内容</param>
public sealed record MacroLine(string Command, string Argument)
{
    public const string PressCommand = "";
    public const string CommentCommand = "#";

    private static readonly string[] s_commands =
    [
        MacroScript.TextCommand,
        MacroScript.WaitCommand,
        MacroScript.ClickCommand,
        MacroScript.DownCommand,
        MacroScript.UpCommand,
    ];

    /// <summary>空行を除く全行の分解</summary>
    public static IReadOnlyList<MacroLine> ParseAll(string script)
    {
        return
        [
            .. script.ReplaceLineEndings("\n")
                .Split('\n')
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(Parse),
        ];
    }

    public static string FormatAll(IEnumerable<MacroLine> lines)
    {
        return string.Join(Environment.NewLine, lines.Select(line => line.Format()));
    }

    public string Format()
    {
        return Command switch
        {
            PressCommand => Argument,
            CommentCommand => Command + Argument,
            _ => $"{Command} {Argument}",
        };
    }

    private static MacroLine Parse(string line)
    {
        string trimmed = line.TrimStart();
        if (trimmed.StartsWith(CommentCommand, StringComparison.Ordinal))
        {
            return new MacroLine(CommentCommand, trimmed[CommentCommand.Length..]);
        }

        (string command, string argument) = MacroScript.SplitLine(trimmed);
        if (s_commands.Contains(command))
        {
            return new MacroLine(command, argument);
        }

        return new MacroLine(PressCommand, trimmed.TrimEnd());
    }
}
