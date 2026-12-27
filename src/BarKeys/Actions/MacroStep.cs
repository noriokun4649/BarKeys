namespace BarKeys.Actions;

/// <summary>マクロの1操作</summary>
public sealed record MacroStep(MacroStepKind Kind)
{
    public Hotkey Hotkey { get; init; } = new([], VirtualKeys.None);

    public TimeSpan Duration { get; init; }

    public string Text { get; init; } = string.Empty;

    public bool IsRightClick { get; init; }
}
