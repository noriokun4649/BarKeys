namespace BarKeys.UI;

/// <summary>値と表示名の組</summary>
public sealed record Choice<T>(T Value, string Text)
{
    public override string ToString()
    {
        return Text;
    }
}
