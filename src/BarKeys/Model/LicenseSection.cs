namespace BarKeys.Model;

/// <summary>ライセンスの文書の1項目</summary>
public sealed record LicenseSection(string Title, string Text)
{
    private const string Separator = "====================";

    /// <summary>見出しの行数。「=」の行、見出し、「=」の行の順番</summary>
    private const int HeaderLineCount = 3;

    /// <summary>「=」の行で挟んだ見出しごとの分割</summary>
    public static List<LicenseSection> Parse(string document)
    {
        string[] lines = document.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        int[] headers = [.. Enumerable.Range(0, lines.Length).Where(index => IsHeader(lines, index))];

        // 見出しから次の見出しまでを1項目とする区切り
        return [.. headers.Zip([.. headers.Skip(1), lines.Length], (start, end) => Create(lines[start..end]))];
    }

    private static bool IsHeader(string[] lines, int index)
    {
        string[] header = [.. lines.Skip(index).Take(HeaderLineCount)];
        return header is [var first, var title, var last]
            && IsSeparator(first)
            && !IsSeparator(title)
            && IsSeparator(last);
    }

    private static bool IsSeparator(string line)
    {
        return line.StartsWith(Separator, StringComparison.Ordinal);
    }

    private static LicenseSection Create(string[] lines)
    {
        string text = string.Join('\n', lines.Skip(HeaderLineCount)).Trim('\n');
        return new LicenseSection(lines[1].Trim(), text);
    }
}
