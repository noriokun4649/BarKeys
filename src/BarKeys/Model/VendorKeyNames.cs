using BarKeys.Actions;

namespace BarKeys.Model;

/// <summary>純正ソフトのマクロ用キー名</summary>
internal static class VendorKeyNames
{
    private const string Prefix = "KC_";
    private const int NumPadKeyCount = 10;
    private const int FunctionKeyCount = 12;

    private static readonly Dictionary<string, int> s_virtualKeys = CreateVirtualKeys();

    public static bool TryGetVirtualKey(string name, out int virtualKey)
    {
        return s_virtualKeys.TryGetValue(name, out virtualKey);
    }

    private static Dictionary<string, int> CreateVirtualKeys()
    {
        var keys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [Prefix + "BACKSPACE"] = VirtualKeys.Backspace,
            [Prefix + "TAB"] = VirtualKeys.Tab,
            [Prefix + "ENTER"] = VirtualKeys.Enter,
            [Prefix + "SHIFT"] = VirtualKeys.Shift,
            [Prefix + "CTRL"] = VirtualKeys.Control,
            [Prefix + "ALT"] = VirtualKeys.Alt,
            [Prefix + "PAUSE"] = VirtualKeys.Pause,
            [Prefix + "CAPS_LOCK"] = VirtualKeys.CapsLock,
            [Prefix + "ESCAPE"] = VirtualKeys.Escape,
            [Prefix + "SPACE"] = VirtualKeys.Space,
            [Prefix + "PAGE_UP"] = VirtualKeys.PageUp,
            [Prefix + "PAGE_DOWN"] = VirtualKeys.PageDown,
            [Prefix + "END"] = VirtualKeys.End,
            [Prefix + "HOME"] = VirtualKeys.Home,
            [Prefix + "LEFT"] = VirtualKeys.Left,
            [Prefix + "UP"] = VirtualKeys.Up,
            [Prefix + "RIGHT"] = VirtualKeys.Right,
            [Prefix + "DOWN"] = VirtualKeys.Down,
            [Prefix + "SELECT"] = VirtualKeys.Select,
            [Prefix + "PRINT"] = VirtualKeys.Print,
            [Prefix + "EXECUTE"] = VirtualKeys.Execute,
            [Prefix + "PRINT_SCREEN"] = VirtualKeys.PrintScreen,
            [Prefix + "INSERT"] = VirtualKeys.Insert,
            [Prefix + "DELETE"] = VirtualKeys.Delete,
            [Prefix + "HELP"] = VirtualKeys.Help,
            [Prefix + "LEFT_GUI"] = VirtualKeys.LeftWin,
            [Prefix + "RIGHT_GUI"] = VirtualKeys.RightWin,
            [Prefix + "APPLICATION"] = VirtualKeys.Menu,
            [Prefix + "SYSTEM_SLEEP"] = VirtualKeys.Sleep,
            [Prefix + "KP_ASTERISK"] = VirtualKeys.Multiply,
            [Prefix + "KP_PLUS"] = VirtualKeys.Add,
            [Prefix + "KP_MINUS"] = VirtualKeys.Subtract,
            [Prefix + "KP_DOT"] = VirtualKeys.Decimal,
            [Prefix + "KP_SLASH"] = VirtualKeys.Divide,
            [Prefix + "NUM_LOCK"] = VirtualKeys.NumLock,
            [Prefix + "SCROLL_LOCK"] = VirtualKeys.ScrollLock,
            [Prefix + "LEFT_SHIFT"] = VirtualKeys.LeftShift,
            [Prefix + "RIGHT_SHIFT"] = VirtualKeys.RightShift,
            [Prefix + "LEFT_CTRL"] = VirtualKeys.LeftControl,
            [Prefix + "RIGHT_CTRL"] = VirtualKeys.RightControl,
            [Prefix + "LEFT_ALT"] = VirtualKeys.LeftAlt,
            [Prefix + "RIGHT_ALT"] = VirtualKeys.RightAlt,
            [Prefix + "MUTE"] = VirtualKeys.VolumeMute,
            [Prefix + "VOLD"] = VirtualKeys.VolumeDown,
            [Prefix + "VOLU"] = VirtualKeys.VolumeUp,
            [Prefix + "MNXT"] = VirtualKeys.MediaNext,
            [Prefix + "MPRV"] = VirtualKeys.MediaPrevious,
            [Prefix + "MSTP"] = VirtualKeys.MediaStop,
            [Prefix + "MPLY"] = VirtualKeys.MediaPlayPause,
            [Prefix + "SEMICOLON"] = VirtualKeys.OemSemicolon,
            [Prefix + "EQUAL"] = VirtualKeys.OemPlus,
            [Prefix + "COMMA"] = VirtualKeys.OemComma,
            [Prefix + "MINUS"] = VirtualKeys.OemMinus,
            [Prefix + "DOT"] = VirtualKeys.OemPeriod,
            [Prefix + "SLASH"] = VirtualKeys.OemSlash,
            [Prefix + "GRAVE"] = VirtualKeys.OemBackquote,
            [Prefix + "LEFT_BRACKET"] = VirtualKeys.OemOpenBracket,
            [Prefix + "BACKSLASH"] = VirtualKeys.OemBackslash,
            [Prefix + "RIGHT_BRACKET"] = VirtualKeys.OemCloseBracket,
            [Prefix + "QUOTE"] = VirtualKeys.OemQuote,
        };

        for (char digit = '0'; digit <= '9'; digit++)
        {
            keys[$"{Prefix}{digit}"] = digit;
        }

        for (char letter = 'A'; letter <= 'Z'; letter++)
        {
            keys[$"{Prefix}{letter}"] = letter;
        }

        for (int index = 0; index < NumPadKeyCount; index++)
        {
            keys[$"{Prefix}KP_{index}"] = VirtualKeys.NumPad0 + index;
        }

        for (int index = 0; index < FunctionKeyCount; index++)
        {
            keys[$"{Prefix}F{index + 1}"] = VirtualKeys.F1 + index;
        }

        return keys;
    }
}
