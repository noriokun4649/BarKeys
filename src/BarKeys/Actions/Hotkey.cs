namespace BarKeys.Actions;

/// <summary>修飾キーと主キーの組み合わせ</summary>
public sealed record Hotkey(IReadOnlyList<int> Modifiers, int Key)
{
    public IEnumerable<int> AllKeys => Modifiers.Append(Key);
}
