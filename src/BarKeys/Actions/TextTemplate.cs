using System.Globalization;
using System.Text.RegularExpressions;

namespace BarKeys.Actions;

/// <summary>文章への日付やクリップボードの差し込み</summary>
public static partial class TextTemplate
{
    public const string Date = "{日付}";
    public const string Time = "{時刻}";
    public const string Clipboard = "{クリップボード}";

    /// <param name="text">差し込み前の文章</param>
    /// <param name="now">現在日時</param>
    /// <param name="readClipboard">クリップボードの読み取り。使用時のみ呼び出し</param>
    public static string Expand(string text, DateTime now, Func<string> readClipboard)
    {
        // 差し込んだ内容の再展開を防ぐための一括置換
        return PlaceholderPattern().Replace(text, match => match.Value switch
        {
            Date => now.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
            Time => now.ToString("HH:mm", CultureInfo.InvariantCulture),
            _ => readClipboard(),
        });
    }

    [GeneratedRegex(@"\{(日付|時刻|クリップボード)\}")]
    private static partial Regex PlaceholderPattern();
}
