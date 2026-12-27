namespace BarKeys.Model;

/// <summary>全体の設定</summary>
public sealed class Settings
{
    public const int DefaultHoldMs = 450;
    public const int DefaultDoubleMs = 350;
    public const int DefaultOverlayMs = 1600;
    public const int DefaultOverlaySize = 100;

    /// <summary>操作中のウィンドウがあるディスプレイを表す値</summary>
    public const string ActiveDisplay = "Active";

    /// <summary>カーソルがあるディスプレイを表す値</summary>
    public const string CursorDisplay = "Cursor";

    private const int MinHoldMs = 200;
    private const int MaxHoldMs = 2000;
    private const int MinDoubleMs = 120;
    private const int MaxDoubleMs = 800;
    private const int MaxTransparency = 80;
    private const int MinOverlayMs = 500;
    private const int MaxOverlayMs = 10000;
    private const int MinOverlaySize = 50;
    private const int MaxOverlaySize = 200;

    public OverlayMode Overlay { get; set; } = OverlayMode.OnUse;

    public OverlayPosition Position { get; set; } = OverlayPosition.BottomRight;

    /// <summary>表示先のディスプレイの識別子。空はメインのディスプレイ</summary>
    public string Display { get; set; } = string.Empty;

    /// <summary>使ったときだけ表示する場合の、消えるまでの時間</summary>
    public int OverlayMs { get; set; } = DefaultOverlayMs;

    /// <summary>常に表示する場合の、全画面のアプリがある間の非表示</summary>
    public bool HideOnFullScreen { get; set; }

    /// <summary>画面表示の大きさ。単位は%</summary>
    public int OverlaySize { get; set; } = DefaultOverlaySize;

    /// <summary>画面表示の縦並び</summary>
    public bool Vertical { get; set; }

    /// <summary>画面表示の透明度。単位は%で、0 は透過なし</summary>
    public int Transparency { get; set; }

    /// <summary>本体の左右逆向きの設置</summary>
    public bool Reversed { get; set; }

    public bool AutoSwitch { get; set; } = true;

    /// <summary>設定画面を開かない起動</summary>
    public bool StartsInTray { get; set; }

    /// <summary>長押しの判定時間</summary>
    public int HoldMs { get; set; } = DefaultHoldMs;

    /// <summary>2回押しの判定間隔</summary>
    public int DoubleMs { get; set; } = DefaultDoubleMs;

    public void CopyFrom(Settings other)
    {
        Overlay = other.Overlay;
        Position = other.Position;
        Display = other.Display;
        OverlayMs = other.OverlayMs;
        HideOnFullScreen = other.HideOnFullScreen;
        OverlaySize = other.OverlaySize;
        Vertical = other.Vertical;
        Transparency = other.Transparency;
        Reversed = other.Reversed;
        AutoSwitch = other.AutoSwitch;
        StartsInTray = other.StartsInTray;
        HoldMs = other.HoldMs;
        DoubleMs = other.DoubleMs;
    }

    /// <summary>範囲外の値の補正</summary>
    public void Normalize()
    {
        Display ??= string.Empty;
        HoldMs = Math.Clamp(HoldMs, MinHoldMs, MaxHoldMs);
        DoubleMs = Math.Clamp(DoubleMs, MinDoubleMs, MaxDoubleMs);
        OverlayMs = Math.Clamp(OverlayMs, MinOverlayMs, MaxOverlayMs);
        OverlaySize = Math.Clamp(OverlaySize, MinOverlaySize, MaxOverlaySize);
        Transparency = Math.Clamp(Transparency, 0, MaxTransparency);
    }
}
