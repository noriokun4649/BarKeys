using BarKeys.Model;

namespace BarKeys.UI;

/// <summary>設定画面のキーの表示内容</summary>
public sealed record KeyCapContent(string Header, string Label)
{
    private const string DoubleTapMark = " ②";
    private const string HoldMark = " 長";
    private const string UnsetText = "未設定";

    public static KeyCapContent Create(int number, KeyBinding key, IReadOnlyList<Layer> layers)
    {
        string header = $"{number}";
        if (key.DoubleTap.IsSet)
        {
            header += DoubleTapMark;
        }

        if (key.Hold.IsSet)
        {
            header += HoldMark;
        }

        string label = KeyLabels.Get(key, layers);
        if (label.Length == 0)
        {
            label = UnsetText;
        }

        return new KeyCapContent(header, label);
    }

    public override string ToString()
    {
        return $"キー{Header} {Label}";
    }
}
