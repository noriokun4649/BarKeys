namespace BarKeys.Model;

/// <summary>プリセットの一覧</summary>
public static class Presets
{
    public static IReadOnlyList<Preset> All { get; } =
    [
        new(
            "文章の編集",
            "どのアプリでも使える編集の基本",
            LayerColors.Blue,
            [],
            [
                CreateHotkey("元に戻す", "Ctrl+Z"),
                CreateHotkey("やり直し", "Ctrl+Y"),
                CreateHotkey("切り取り", "Ctrl+X"),
                CreateHotkey("コピー", "Ctrl+C"),
                CreateHotkey("貼り付け", "Ctrl+V"),
            ]),
        new(
            "音楽と音量",
            "再生アプリを開かずに操作",
            LayerColors.Orange,
            [],
            [
                CreateHotkey("前の曲", "MediaPrev"),
                CreateHotkey("再生/停止", "MediaPlay"),
                CreateHotkey("次の曲", "MediaNext"),
                CreateHotkey("音量を下げる", "VolumeDown"),
                CreateHotkey("音量を上げる", "VolumeUp"),
            ]),
        new(
            "音とマイク",
            "使用中のアプリの音量、出力先、マイク",
            LayerColors.Orange,
            [],
            [
                Create(ActionType.AppVolume, nameof(AppVolumeChange.Down)),
                Create(ActionType.AppVolume, nameof(AppVolumeChange.Up)),
                Create(ActionType.AppVolume, nameof(AppVolumeChange.Mute)),
                Create(ActionType.AudioOutput, string.Empty),
                Create(ActionType.Microphone, string.Empty),
            ]),
        new(
            "Windows の便利機能",
            "撮影、履歴、絵文字など",
            LayerColors.Teal,
            [],
            [
                CreateHotkey("画面切り取り", "Win+Shift+S"),
                CreateHotkey("クリップボード履歴", "Win+V"),
                CreateHotkey("絵文字", "Win+."),
                CreateHotkey("エクスプローラー", "Win+E"),
                CreateHotkey("タスクマネージャー", "Ctrl+Shift+Esc"),
            ]),
        new(
            "ウィンドウの整理",
            "左右に並べる、切り替える",
            LayerColors.Purple,
            [],
            [
                CreateHotkey("左半分", "Win+Left"),
                CreateHotkey("最大化", "Win+Up"),
                CreateHotkey("右半分", "Win+Right"),
                CreateHotkey("前のウィンドウ", "Alt+Tab"),
                CreateHotkey("デスクトップ", "Win+D"),
            ]),
        new(
            "仮想デスクトップ",
            "作業ごとに画面を分けて移動",
            LayerColors.Gray,
            [],
            [
                CreateHotkey("左のデスクトップ", "Win+Ctrl+Left"),
                CreateHotkey("右のデスクトップ", "Win+Ctrl+Right"),
                CreateHotkey("一覧", "Win+Tab"),
                CreateHotkey("追加", "Win+Ctrl+D"),
                CreateHotkey("今のものを閉じる", "Win+Ctrl+F4"),
            ]),
        new(
            "ブラウザ",
            "Chrome、Edge、Firefox、Vivaldi、Brave で自動切替",
            LayerColors.Green,
            ["chrome", "msedge", "firefox", "vivaldi", "brave"],
            [
                CreateHotkey("戻る", "Alt+Left"),
                CreateHotkey("進む", "Alt+Right"),
                CreateHotkey("再読み込み", "F5"),
                CreateHotkey("新しいタブ", "Ctrl+T"),
                CreateHotkey("タブを復元", "Ctrl+Shift+T"),
            ]),
        new(
            "YouTube",
            "再生画面をクリックしてから使用",
            LayerColors.Pink,
            [],
            [
                CreateHotkey("10秒戻る", "J"),
                CreateHotkey("再生/停止", "K"),
                CreateHotkey("10秒進む", "L"),
                CreateHotkey("字幕", "C"),
                CreateHotkey("全画面", "F"),
            ]),
        new(
            "Teams 会議",
            "Teams を使っている間は自動切替",
            LayerColors.Purple,
            ["ms-teams"],
            [
                CreateHotkey("マイク", "Ctrl+Shift+M"),
                CreateHotkey("カメラ", "Ctrl+Shift+O"),
                CreateHotkey("手を挙げる", "Ctrl+Shift+K"),
                CreateHotkey("共有メニュー", "Ctrl+Shift+E"),
                CreateDoubleTapHotkey("退出", "Ctrl+Shift+H"),
            ]),
        new(
            "Zoom 会議",
            "Zoom を使っている間は自動切替",
            LayerColors.Blue,
            ["Zoom"],
            [
                CreateHotkey("マイク", "Alt+A"),
                CreateHotkey("カメラ", "Alt+V"),
                CreateHotkey("手を挙げる", "Alt+Y"),
                CreateHotkey("画面共有", "Alt+Shift+S"),
                CreateDoubleTapHotkey("退出", "Alt+Q"),
            ]),
        new(
            "Excel",
            "Excel を使っている間は自動切替",
            LayerColors.Green,
            ["EXCEL"],
            [
                CreateHotkey("セルを編集", "F2"),
                CreateHotkey("繰り返し/絶対参照", "F4"),
                CreateHotkey("フィルター", "Ctrl+Shift+L"),
                CreateHotkey("今日の日付", "Ctrl+;"),
                CreateHotkey("書式設定", "Ctrl+1"),
            ]),
        new(
            "スライド発表",
            "PowerPoint の発表用",
            LayerColors.Gold,
            [],
            [
                CreateHotkey("前へ", "Left"),
                CreateHotkey("次へ", "Right"),
                CreateHotkey("黒い画面", "B"),
                CreateHotkey("最初から開始", "F5"),
                CreateHotkey("このページから", "Shift+F5"),
            ]),
        new(
            "VS Code",
            "VS Code を使っている間は自動切替",
            LayerColors.Teal,
            ["Code"],
            [
                CreateHotkey("ファイルを開く", "Ctrl+P"),
                CreateHotkey("コマンド", "Ctrl+Shift+P"),
                CreateHotkey("全体を検索", "Ctrl+Shift+F"),
                CreateHotkey("整形", "Alt+Shift+F"),
                CreateHotkey("定義へ移動", "F12"),
            ]),
        new(
            "ビジネス定型文",
            "メールやチャットの決まり文句",
            LayerColors.Gold,
            [],
            [
                CreateText("お世話になっております。"),
                CreateText("承知いたしました。"),
                CreateText("ありがとうございます。"),
                CreateText("ご確認をお願いいたします。"),
                CreateText("よろしくお願いいたします。"),
            ]),
        new(
            "よく使うサイト",
            "既定のブラウザーで開く",
            LayerColors.Pink,
            [],
            [
                CreateSite("Google", "https://www.google.com/"),
                CreateSite("YouTube", "https://www.youtube.com/"),
                CreateSite("Gmail", "https://mail.google.com/"),
                CreateSite("地図", "https://www.google.com/maps"),
                CreateSite("翻訳", "https://translate.google.com/"),
            ]),
    ];

    private static KeyBinding CreateHotkey(string name, string hotkey)
    {
        return new KeyBinding
        {
            Tap = new KeyAction { Type = ActionType.Hotkey, Value = hotkey, Name = name },
        };
    }

    /// <summary>誤操作防止用の2回押しの割り当て</summary>
    private static KeyBinding CreateDoubleTapHotkey(string name, string hotkey)
    {
        return new KeyBinding
        {
            DoubleTap = new KeyAction { Type = ActionType.Hotkey, Value = hotkey, Name = $"{name}(2回押し)" },
        };
    }

    private static KeyBinding Create(ActionType type, string value)
    {
        return new KeyBinding { Tap = new KeyAction { Type = type, Value = value } };
    }

    private static KeyBinding CreateText(string text)
    {
        return new KeyBinding
        {
            Tap = new KeyAction { Type = ActionType.Text, Value = text },
        };
    }

    private static KeyBinding CreateSite(string name, string url)
    {
        return new KeyBinding
        {
            Tap = new KeyAction { Type = ActionType.Open, Value = url, Name = name },
        };
    }
}
