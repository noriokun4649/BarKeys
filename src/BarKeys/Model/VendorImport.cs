using System.Text;
using BarKeys.Actions;
using BarKeys.Device;

namespace BarKeys.Model;

/// <summary>純正ソフトの設定ファイルの読み込み</summary>
/// <remarks>形式: 番号,種類,内容,数値,名前1,名前2</remarks>
public static class VendorImport
{
    /// <summary>純正ソフトの設定フォルダー</summary>
    public const string InstalledFolderPath = @"C:\SDKB";

    private const char FieldSeparator = ',';
    private const string EscapedSeparator = "{COMMA}";
    private const int MinFieldCount = 6;
    private const int NameFieldCount = 2;
    private const int IndexField = 0;
    private const int TypeField = 1;
    private const int ContentField = 2;
    private const int FirstNumberField = 3;
    private const int EnterEnabled = 1;
    private const int InstalledLayerCount = 4;

    private const string WebType = "W";
    private const string ApplicationType = "A";
    private const string TextType = "T";
    private const string HotkeyType = "H";
    private const string MacroType = "X";

    private const char WinMark = '#';
    private const char ControlMark = '^';
    private const char AltMark = '%';
    private const char ShiftMark = '+';

    private const char MacroSeparator = ';';
    private const string MacroDownSuffix = "{DN}";
    private const string MacroUpSuffix = "{UP}";
    private const string MacroWaitSuffix = "ms";
    private const string MacroLeftClick = "LMouse";
    private const string MacroRightClick = "RMouse";

    /// <summary>工場出荷時の内容</summary>
    private static readonly string s_factoryDefault = string.Join(
        '\n',
        "1,W,https://www.area-powers.jp,0,AREA, ",
        @"2,A,C:\Windows\write.exe,0,WordPad, ",
        "3,H,^c,67,Copy, ",
        "4,H,^v,86,Paste, ",
        "5,T,Password-abcdefg,0,Password,");

    private static readonly string[] s_colors =
    [
        LayerColors.Blue,
        LayerColors.Green,
        LayerColors.Purple,
        LayerColors.Teal,
        LayerColors.Pink,
        LayerColors.Gold,
    ];

    /// <exception cref="FormatException">純正形式以外のファイル</exception>
    public static Layer Load(string path, int colorIndex = 0)
    {
        Layer layer = Parse(File.ReadAllText(path, Encoding.UTF8));
        layer.Name = Path.GetFileNameWithoutExtension(path);
        layer.Color = s_colors[colorIndex % s_colors.Length];
        return layer;
    }

    /// <summary>純正ソフトの変更済みレイヤーの読み込み</summary>
    public static IReadOnlyList<Layer> LoadInstalled()
    {
        var layers = new List<Layer>();
        for (int number = 1; number <= InstalledLayerCount; number++)
        {
            if (TryLoadInstalled(number) is { } layer)
            {
                layers.Add(layer);
            }
        }

        return layers;
    }

    /// <exception cref="FormatException">純正形式以外の内容</exception>
    public static Layer Parse(string content)
    {
        var layer = new Layer();
        layer.Normalize();

        bool hasKeys = false;
        foreach (string line in content.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n'))
        {
            string[] fields = line.Split(FieldSeparator);
            if (fields.Length < MinFieldCount
                || !int.TryParse(fields[IndexField], out int number)
                || number is < 1 or > BarKeyMap.KeyCount)
            {
                continue;
            }

            layer.Keys[number - 1] = ParseKey(fields);
            hasKeys = true;
        }

        if (!hasKeys)
        {
            throw new FormatException("タッチバーの設定ファイルではありません。");
        }

        return layer;
    }

    private static Layer? TryLoadInstalled(int number)
    {
        string fileName = $"Keysconfig{number}.txt";
        if (number == 1)
        {
            fileName = "Keysconfig.txt";
        }

        string path = Path.Combine(InstalledFolderPath, fileName);
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            string keys = string.Join('\n', File.ReadAllLines(path).Skip(1)).TrimEnd();
            if (keys == s_factoryDefault)
            {
                return null;
            }

            Layer layer = Load(path, number - 1);
            layer.Name = $"純正 L{number}";
            return layer;
        }
        catch (Exception exception) when (exception is IOException or FormatException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static KeyBinding ParseKey(string[] fields)
    {
        int numberField = FindNumberField(fields);
        int number = int.Parse(fields[numberField]);
        string content = Decode(fields[ContentField..numberField]);
        string primaryName = Decode(fields[(numberField + 1)..(numberField + NameFieldCount)]).Trim();
        string secondaryName = Decode(fields[(numberField + NameFieldCount)..]).Trim();

        var key = new KeyBinding { Label = primaryName, Tap = ParseAction(fields[TypeField], content, number) };
        if (primaryName.Length == 0)
        {
            key.Label = secondaryName;
        }

        return key;
    }

    /// <summary>末尾側からの数値欄の検索</summary>
    /// <remarks>内容に未変換のカンマを含むファイルへの対応</remarks>
    private static int FindNumberField(string[] fields)
    {
        for (int index = fields.Length - NameFieldCount - 1; index >= FirstNumberField; index--)
        {
            if (int.TryParse(fields[index], out _))
            {
                return index;
            }
        }

        throw new FormatException($"数値欄が見つかりません: {string.Join(FieldSeparator, fields)}");
    }

    private static string Decode(string[] fields)
    {
        return string.Join(FieldSeparator, fields).Replace(EscapedSeparator, FieldSeparator.ToString());
    }

    private static KeyAction ParseAction(string type, string content, int number)
    {
        return type.Trim().ToUpperInvariant() switch
        {
            WebType or ApplicationType => new KeyAction { Type = ActionType.Open, Value = content },
            TextType => new KeyAction { Type = ActionType.Text, Value = content, Enter = number == EnterEnabled },
            HotkeyType => ParseHotkey(content, number),
            MacroType => ParseMacro(content, number),
            _ => new KeyAction(),
        };
    }

    private static KeyAction ParseHotkey(string content, int virtualKey)
    {
        List<int> keys = [.. ParseModifiers(content, virtualKey)];
        if (virtualKey != VirtualKeys.None)
        {
            keys.Add(virtualKey);
        }

        if (keys.Count == 0)
        {
            return new KeyAction();
        }

        return new KeyAction
        {
            Type = ActionType.Hotkey,
            Value = KeyNames.Format(keys.SkipLast(1), keys[^1]),
        };
    }

    private static IEnumerable<int> ParseModifiers(string content, int virtualKey)
    {
        // メディアキーに対する純正ソフトの修飾キー無視
        if (virtualKey is (>= VirtualKeys.VolumeMute and <= VirtualKeys.LaunchApp2) or VirtualKeys.Sleep)
        {
            yield break;
        }

        (char Mark, int VirtualKey)[] modifiers =
        [
            (WinMark, VirtualKeys.LeftWin),
            (ControlMark, VirtualKeys.Control),
            (AltMark, VirtualKeys.Alt),
            (ShiftMark, VirtualKeys.Shift),
        ];
        char[] marks = [.. content.TakeWhile(character => modifiers.Any(modifier => modifier.Mark == character))];
        foreach ((char mark, int modifierKey) in modifiers)
        {
            if (marks.Contains(mark))
            {
                yield return modifierKey;
            }
        }
    }

    private static KeyAction ParseMacro(string content, int extraRepeat)
    {
        IEnumerable<string> lines = content.Split(MacroSeparator).Skip(1).Select(ConvertMacroToken).OfType<string>();
        return new KeyAction
        {
            Type = ActionType.Macro,
            Value = string.Join(Environment.NewLine, lines),
            Repeat = Math.Max(extraRepeat, 0) + 1,
        };
    }

    private static string? ConvertMacroToken(string token)
    {
        if (token == MacroLeftClick)
        {
            return $"{MacroScript.ClickCommand} {MacroScript.LeftButton}";
        }

        if (token == MacroRightClick)
        {
            return $"{MacroScript.ClickCommand} {MacroScript.RightButton}";
        }

        if (token.EndsWith(MacroWaitSuffix, StringComparison.Ordinal)
            && int.TryParse(token[..^MacroWaitSuffix.Length], out int milliseconds))
        {
            return $"{MacroScript.WaitCommand} {Math.Max(milliseconds, 0)}";
        }

        return ConvertMacroKey(token, MacroDownSuffix, MacroScript.DownCommand)
            ?? ConvertMacroKey(token, MacroUpSuffix, MacroScript.UpCommand);
    }

    private static string? ConvertMacroKey(string token, string suffix, string command)
    {
        if (!token.EndsWith(suffix, StringComparison.Ordinal)
            || !VendorKeyNames.TryGetVirtualKey(token[..^suffix.Length], out int virtualKey))
        {
            return null;
        }

        return $"{command} {KeyNames.GetName(virtualKey)}";
    }
}
