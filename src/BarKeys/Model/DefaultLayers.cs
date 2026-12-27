namespace BarKeys.Model;

/// <summary>初回起動時のレイヤー</summary>
public static class DefaultLayers
{
    public static IReadOnlyList<Layer> Create()
    {
        return
        [
            Create("基本", LayerColors.Blue, [], "Ctrl+C", "Ctrl+V", "Ctrl+Z", "Ctrl+Y", "Ctrl+A"),
            Create("ブラウザ", LayerColors.Green, ["chrome", "msedge", "firefox"], "Alt+Left", "Alt+Right", "F5", "Ctrl+T", "Ctrl+Shift+T"),
            Create("メディア", LayerColors.Orange, [], "MediaStop", "MediaPrev", "MediaPlay", "MediaNext", "VolumeMute"),
        ];
    }

    private static Layer Create(string name, string color, List<string> apps, params string[] hotkeys)
    {
        return new Layer
        {
            Name = name,
            Color = color,
            Apps = apps,
            Keys = [.. hotkeys.Select(CreateKey)],
        };
    }

    private static KeyBinding CreateKey(string hotkey)
    {
        return new KeyBinding
        {
            Tap = new KeyAction { Type = ActionType.Hotkey, Value = hotkey },
        };
    }
}
