using BarKeys.Device;
using BarKeys.Interop;

namespace BarKeys.Actions;

/// <summary>キー名と仮想キーコードの相互変換</summary>
public static class KeyNames
{
    private const string Separator = "+";
    private const string DisplaySeparator = " + ";
    private const string CodePrefix = "VK";
    private const int NumPadKeyCount = 10;
    private const int FunctionKeyCount = 24;
    private const int CharacterMask = 0xFFFF;
    private const int VirtualKeyMask = 0xFF;
    private const int UnmappedCharacter = -1;

    private static readonly KeyDefinition[] s_definitions =
    [
        new(VirtualKeys.Control, "Ctrl", "Ctrl"),
        new(VirtualKeys.Shift, "Shift", "Shift"),
        new(VirtualKeys.Alt, "Alt", "Alt"),
        new(VirtualKeys.LeftWin, "Win", "Win"),
        new(VirtualKeys.Backspace, "Backspace", "BackSpace"),
        new(VirtualKeys.Tab, "Tab", "Tab"),
        new(VirtualKeys.Enter, "Enter", "Enter"),
        new(VirtualKeys.Escape, "Esc", "Esc"),
        new(VirtualKeys.Space, "Space", "Space"),
        new(VirtualKeys.Left, "Left", "←"),
        new(VirtualKeys.Up, "Up", "↑"),
        new(VirtualKeys.Right, "Right", "→"),
        new(VirtualKeys.Down, "Down", "↓"),
        new(VirtualKeys.Home, "Home", "Home"),
        new(VirtualKeys.End, "End", "End"),
        new(VirtualKeys.PageUp, "PageUp", "PageUp"),
        new(VirtualKeys.PageDown, "PageDown", "PageDown"),
        new(VirtualKeys.Insert, "Insert", "Insert"),
        new(VirtualKeys.Delete, "Delete", "Delete"),
        new(VirtualKeys.PrintScreen, "PrintScreen", "PrintScreen"),
        new(VirtualKeys.Pause, "Pause", "Pause"),
        new(VirtualKeys.CapsLock, "CapsLock", "CapsLock"),
        new(VirtualKeys.NumLock, "NumLock", "NumLock"),
        new(VirtualKeys.ScrollLock, "ScrollLock", "ScrollLock"),
        new(VirtualKeys.Menu, "Menu", "メニュー"),
        new(VirtualKeys.Sleep, "Sleep", "スリープ"),
        new(VirtualKeys.Convert, "Convert", "変換"),
        new(VirtualKeys.NonConvert, "NonConvert", "無変換"),
        new(VirtualKeys.Kanji, "Kanji", "半角/全角"),
        new(VirtualKeys.VolumeMute, "VolumeMute", "ミュート"),
        new(VirtualKeys.VolumeDown, "VolumeDown", "音量を下げる"),
        new(VirtualKeys.VolumeUp, "VolumeUp", "音量を上げる"),
        new(VirtualKeys.MediaNext, "MediaNext", "次の曲"),
        new(VirtualKeys.MediaPrevious, "MediaPrev", "前の曲"),
        new(VirtualKeys.MediaStop, "MediaStop", "停止"),
        new(VirtualKeys.MediaPlayPause, "MediaPlay", "再生/一時停止"),
        new(VirtualKeys.BrowserBack, "BrowserBack", "ブラウザー: 戻る"),
        new(VirtualKeys.BrowserForward, "BrowserForward", "ブラウザー: 進む"),
        new(VirtualKeys.BrowserRefresh, "BrowserRefresh", "ブラウザー: 更新"),
        new(VirtualKeys.BrowserHome, "BrowserHome", "ブラウザー: ホーム"),
        new(VirtualKeys.LaunchMail, "LaunchMail", "メール"),
        new(VirtualKeys.LaunchMedia, "LaunchMedia", "メディアプレーヤー"),
        new(VirtualKeys.LaunchApp1, "LaunchApp1", "PC"),
        new(VirtualKeys.LaunchApp2, "Calculator", "電卓"),
        new(VirtualKeys.Multiply, "NumMultiply", "テンキー *"),
        new(VirtualKeys.Add, "NumAdd", "テンキー +"),
        new(VirtualKeys.Subtract, "NumSubtract", "テンキー -"),
        new(VirtualKeys.Decimal, "NumDecimal", "テンキー ."),
        new(VirtualKeys.Divide, "NumDivide", "テンキー /"),
        new(VirtualKeys.LeftShift, "LShift", "左Shift"),
        new(VirtualKeys.RightShift, "RShift", "右Shift"),
        new(VirtualKeys.LeftControl, "LCtrl", "左Ctrl"),
        new(VirtualKeys.RightControl, "RCtrl", "右Ctrl"),
        new(VirtualKeys.LeftAlt, "LAlt", "左Alt"),
        new(VirtualKeys.RightAlt, "RAlt", "右Alt"),
        new(VirtualKeys.RightWin, "RWin", "右Win"),
        .. Enumerable.Range(0, NumPadKeyCount).Select(i => new KeyDefinition(VirtualKeys.NumPad0 + i, $"Num{i}", $"テンキー {i}")),
        .. Enumerable.Range(0, FunctionKeyCount).Select(i => new KeyDefinition(VirtualKeys.F1 + i, $"F{i + 1}", $"F{i + 1}")),
    ];

    private static readonly Dictionary<string, KeyDefinition> s_byName =
        s_definitions.ToDictionary(definition => definition.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<int, KeyDefinition> s_byVirtualKey =
        s_definitions.ToDictionary(definition => definition.VirtualKey);

    /// <summary>キーボードでの直接入力が難しいキー</summary>
    public static IEnumerable<KeyDefinition> SpecialKeys => s_definitions
        .Where(definition => IsSpecial(definition.VirtualKey))
        .OrderByDescending(definition => IsMediaOrLauncher(definition.VirtualKey))
        .ThenBy(definition => definition.VirtualKey);

    public static bool IsWin(int virtualKey)
    {
        return virtualKey is VirtualKeys.LeftWin or VirtualKeys.RightWin;
    }

    public static bool IsModifier(int virtualKey)
    {
        return IsWin(virtualKey)
            || virtualKey
                is VirtualKeys.Shift
                or VirtualKeys.Control
                or VirtualKeys.Alt
                or (>= VirtualKeys.LeftShift and <= VirtualKeys.RightAlt);
    }

    /// <summary>保存用のキー名</summary>
    /// <remarks>配列依存の記号キーは番号での表現</remarks>
    public static string GetName(int virtualKey)
    {
        if (s_byVirtualKey.TryGetValue(virtualKey, out KeyDefinition? definition))
        {
            return definition.Name;
        }

        if (IsLetterOrDigit(virtualKey))
        {
            return ((char)virtualKey).ToString();
        }

        return $"{CodePrefix}{virtualKey}";
    }

    public static string Format(IEnumerable<int> modifiers, int key)
    {
        return string.Join(Separator, modifiers.Append(key).Select(GetName));
    }

    /// <summary>画面表示用の文字列</summary>
    public static string Display(string text)
    {
        if (!TryParse(text, out Hotkey hotkey))
        {
            return text;
        }

        return string.Join(DisplaySeparator, hotkey.AllKeys.Select(GetDisplayName));
    }

    public static bool TryParseKey(string text, out int virtualKey)
    {
        string name = text.Trim();
        if (s_byName.TryGetValue(name, out KeyDefinition? definition))
        {
            virtualKey = definition.VirtualKey;
            return true;
        }

        if (name.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase)
            && int.TryParse(name.AsSpan(CodePrefix.Length), out virtualKey))
        {
            return virtualKey is > VirtualKeys.None and <= VirtualKeys.MaxValue;
        }

        virtualKey = VirtualKeys.None;
        return name.Length == 1 && TryParseCharacter(name[0], out virtualKey);
    }

    public static bool TryParse(string text, out Hotkey hotkey)
    {
        hotkey = new Hotkey([], VirtualKeys.None);

        var keys = new List<int>();
        foreach (string name in SplitNames(text.Trim()))
        {
            if (!TryParseKey(name, out int virtualKey))
            {
                return false;
            }

            keys.Add(virtualKey);
        }

        if (keys.Count == 0 || !keys.SkipLast(1).All(IsModifier))
        {
            return false;
        }

        hotkey = new Hotkey([.. keys.SkipLast(1).Distinct()], keys[^1]);
        return true;
    }

    private static IEnumerable<string> SplitNames(string text)
    {
        if (text == Separator)
        {
            return [Separator];
        }

        // "Ctrl++" 形式での + キーの指定
        if (text.EndsWith(Separator + Separator, StringComparison.Ordinal))
        {
            string modifiers = text[..^(Separator.Length + Separator.Length)];
            return modifiers.Split(Separator).Append(Separator);
        }

        return text.Split(Separator);
    }

    private static bool TryParseCharacter(char character, out int virtualKey)
    {
        char upper = char.ToUpperInvariant(character);
        if (IsLetterOrDigit(upper))
        {
            virtualKey = upper;
            return true;
        }

        short scanResult = NativeMethods.VkKeyScan(character);
        if (!char.IsAscii(character) || char.IsControl(character) || character == ' ' || scanResult == UnmappedCharacter)
        {
            virtualKey = VirtualKeys.None;
            return false;
        }

        virtualKey = scanResult & VirtualKeyMask;
        return true;
    }

    private static string GetDisplayName(int virtualKey)
    {
        if (s_byVirtualKey.TryGetValue(virtualKey, out KeyDefinition? definition))
        {
            return definition.DisplayName;
        }

        char character = (char)(NativeMethods.MapVirtualKey((uint)virtualKey, NativeMethods.MapVirtualKeyToChar) & CharacterMask);
        if (character > ' ')
        {
            return character.ToString();
        }

        return GetName(virtualKey);
    }

    private static bool IsLetterOrDigit(int virtualKey)
    {
        return virtualKey is (>= '0' and <= '9') or (>= 'A' and <= 'Z');
    }

    private static bool IsMediaOrLauncher(int virtualKey)
    {
        return virtualKey is >= VirtualKeys.BrowserBack and <= VirtualKeys.LaunchApp2;
    }

    private static bool IsSpecial(int virtualKey)
    {
        if (BarKeyMap.TryGet(virtualKey, out _))
        {
            return false;
        }

        return IsMediaOrLauncher(virtualKey)
            || virtualKey
                is VirtualKeys.PrintScreen
                or VirtualKeys.Menu
                or VirtualKeys.Sleep
                or VirtualKeys.Tab
                or VirtualKeys.Escape
                or VirtualKeys.Enter
                or (>= VirtualKeys.F13 and <= VirtualKeys.F24);
    }
}
