using System.Globalization;
using BarKeys.Actions;

namespace BarKeys.Model;

/// <summary>キーの表示名の決定</summary>
public static class KeyLabels
{
    private const int MaxLength = 16;
    private const string Ellipsis = "…";
    private const string AlternateSeparator = " ⇄ ";
    private const string WebPrefix = "www.";

    private static readonly string[] s_programExtensions = [".exe", ".lnk", ".bat", ".cmd"];
    private static readonly int[] s_modifierOrder = [VirtualKeys.LeftWin, VirtualKeys.Control, VirtualKeys.Alt, VirtualKeys.Shift];

    private static readonly Dictionary<string, string> s_commonHotkeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl+A"] = "すべて選択",
        ["Ctrl+C"] = "コピー",
        ["Ctrl+F"] = "検索",
        ["Ctrl+N"] = "新規作成",
        ["Ctrl+O"] = "開く",
        ["Ctrl+P"] = "印刷",
        ["Ctrl+S"] = "保存",
        ["Ctrl+T"] = "新しいタブ",
        ["Ctrl+V"] = "貼り付け",
        ["Ctrl+W"] = "タブを閉じる",
        ["Ctrl+X"] = "切り取り",
        ["Ctrl+Y"] = "やり直し",
        ["Ctrl+Z"] = "元に戻す",
        ["Ctrl+Shift+T"] = "タブを復元",
        ["Alt+F4"] = "閉じる",
        ["Alt+Left"] = "戻る",
        ["Alt+Right"] = "進む",
        ["Win+D"] = "デスクトップ",
        ["Win+E"] = "エクスプローラー",
        ["Win+V"] = "クリップボード履歴",
        ["Win+Shift+S"] = "画面切り取り",
        ["F5"] = "再読み込み",
        ["MediaPlay"] = "再生/停止",
    };

    /// <summary>表示名。未指定時は自動命名</summary>
    public static string Get(KeyBinding key, IReadOnlyList<Layer> layers)
    {
        if (string.IsNullOrWhiteSpace(key.Label))
        {
            return CreateAutomatic(key, layers);
        }

        return key.Label;
    }

    /// <summary>動作の内容に基づく命名。未設定時は空文字</summary>
    public static string CreateAutomatic(KeyBinding key, IReadOnlyList<Layer> layers)
    {
        if (key.GetPrimaryAction() is not { } action)
        {
            return string.Empty;
        }

        string label = Describe(action, layers);
        if (action.Alternate is { IsSet: true } alternate)
        {
            label += AlternateSeparator + Describe(alternate, layers);
        }

        return label;
    }

    private static string Describe(KeyAction action, IReadOnlyList<Layer> layers)
    {
        if (action.Name.Length > 0)
        {
            return action.Name;
        }

        string value = action.Value.Trim();
        return action.Type switch
        {
            ActionType.Hotkey => DescribeHotkey(value),
            ActionType.Text => DescribeText(value),
            ActionType.Open => DescribeTarget(value.Trim('"')),
            ActionType.Layer => DescribeLayer(value, layers),
            ActionType.Microphone => "マイク",
            ActionType.AppVolume => DescribeVolume(value),
            ActionType.AudioOutput => "音の出力先",
            ActionType.Timer => DescribeTimer(value),
            _ => "マクロ",
        };
    }

    private static string DescribeHotkey(string value)
    {
        if (!KeyNames.TryParse(value, out Hotkey hotkey))
        {
            return "ショートカット";
        }

        IEnumerable<int> modifiers = hotkey.Modifiers.OrderBy(modifier => Array.IndexOf(s_modifierOrder, modifier));
        if (s_commonHotkeys.TryGetValue(KeyNames.Format(modifiers, hotkey.Key), out string? name))
        {
            return name;
        }

        return KeyNames.Display(value).Replace(" + ", "+");
    }

    private static string DescribeText(string value)
    {
        string firstLine = value.ReplaceLineEndings("\n").Split('\n')[0].Trim();
        if (firstLine.Length == 0)
        {
            return "文章";
        }

        return Shorten(firstLine);
    }

    private static string DescribeLayer(string layerId, IReadOnlyList<Layer> layers)
    {
        string name = layers.FirstOrDefault(layer => layer.Id == layerId)?.Name ?? "レイヤー";
        return $"→ {name}";
    }

    private static string DescribeVolume(string value)
    {
        return value switch
        {
            nameof(AppVolumeChange.Down) => "アプリの音量 －",
            nameof(AppVolumeChange.Mute) => "アプリのミュート",
            _ => "アプリの音量 ＋",
        };
    }

    private static string DescribeTimer(string value)
    {
        if (!TimerDuration.TryParse(value, out TimeSpan duration))
        {
            return "タイマー";
        }

        return $"タイマー {TimerDuration.Display(duration)}";
    }

    private static string DescribeTarget(string target)
    {
        if (target.Length == 0)
        {
            return "開く";
        }

        if (TryGetWebHost(target, out string host))
        {
            return Shorten(host);
        }

        string name = GetFileName(target);
        if (name.Length == 0)
        {
            return Shorten(target);
        }

        return Shorten(name);
    }

    private static bool TryGetWebHost(string target, out string host)
    {
        host = string.Empty;
        if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        host = uri.Host;
        if (host.StartsWith(WebPrefix, StringComparison.OrdinalIgnoreCase))
        {
            host = host[WebPrefix.Length..];
        }

        return true;
    }

    private static string GetFileName(string path)
    {
        string trimmed = path.TrimEnd('\\', '/');
        if (s_programExtensions.Contains(Path.GetExtension(trimmed), StringComparer.OrdinalIgnoreCase))
        {
            return Path.GetFileNameWithoutExtension(trimmed);
        }

        return Path.GetFileName(trimmed);
    }

    /// <summary>文字単位の短縮</summary>
    private static string Shorten(string text)
    {
        var info = new StringInfo(text);
        if (info.LengthInTextElements <= MaxLength)
        {
            return text;
        }

        return info.SubstringByTextElements(0, MaxLength - Ellipsis.Length) + Ellipsis;
    }
}
