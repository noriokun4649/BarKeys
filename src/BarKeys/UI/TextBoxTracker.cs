using Microsoft.UI.Xaml.Controls;

namespace BarKeys.UI;

/// <summary>プログラムによる文字の設定と、利用者の入力の区別</summary>
/// <remarks>TextChanged が設定の後に遅れて届くための対策</remarks>
internal sealed class TextBoxTracker
{
    private readonly Dictionary<TextBox, string> _loadedTexts = [];

    /// <summary>改行を統一した入力内容</summary>
    public static string GetText(TextBox textBox)
    {
        return textBox.Text.ReplaceLineEndings();
    }

    public void SetText(TextBox textBox, string text)
    {
        string normalized = text.ReplaceLineEndings();
        _loadedTexts[textBox] = normalized;
        if (GetText(textBox) != normalized)
        {
            textBox.Text = normalized;
        }
    }

    /// <summary>設定した内容のままかどうかの確認。変更後は以降の通知をすべて入力として扱う</summary>
    public bool IsUnchanged(object sender)
    {
        if (sender is not TextBox textBox || !_loadedTexts.TryGetValue(textBox, out string? loadedText))
        {
            return false;
        }

        if (GetText(textBox) == loadedText)
        {
            return true;
        }

        _loadedTexts.Remove(textBox);
        return false;
    }
}
