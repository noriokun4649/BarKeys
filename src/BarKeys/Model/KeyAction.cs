using System.Text.Json.Serialization;

namespace BarKeys.Model;

/// <summary>キーに割り当てる動作</summary>
public sealed class KeyAction
{
    public const int MinRepeat = 1;
    public const int MaxRepeat = 1000;

    public ActionType Type { get; set; }

    /// <summary>種類ごとの内容(ショートカット、文章、開く対象、マクロ、レイヤーID、音量の操作、出力先のID、時間)</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>起動時の引数</summary>
    public string Arguments { get; set; } = string.Empty;

    /// <summary>文章入力後の Enter の有無</summary>
    public bool Enter { get; set; }

    /// <summary>マクロの実行回数</summary>
    public int Repeat { get; set; } = MinRepeat;

    /// <summary>マクロの停止操作までの繰り返し</summary>
    public bool Endless { get; set; }

    /// <summary>起動済みのアプリの前面表示</summary>
    public bool Activate { get; set; }

    /// <summary>レイヤーの1回だけの切替</summary>
    public bool Once { get; set; }

    /// <summary>交互に実行する2つ目の動作</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public KeyAction? Alternate { get; set; }

    /// <summary>プリセットや出力先に由来する名前</summary>
    public string Name { get; set; } = string.Empty;

    public bool IsSet => Type != ActionType.None;

    public KeyAction Clone()
    {
        var clone = (KeyAction)MemberwiseClone();
        clone.Alternate = Alternate?.Clone();
        return clone;
    }

    /// <summary>種類の変更と内容の初期化</summary>
    public void Reset(ActionType type)
    {
        Type = type;
        Value = GetDefaultValue(type);
        Arguments = string.Empty;
        Enter = false;
        Repeat = MinRepeat;
        Endless = false;
        Activate = false;
        Once = false;
        Name = string.Empty;
        if (type == ActionType.None)
        {
            Alternate = null;
        }
    }

    /// <summary>内容の変更と、変更時の名前の消去</summary>
    public void ChangeValue(string value)
    {
        if (value != Value)
        {
            Value = value;
            Name = string.Empty;
        }
    }

    /// <summary>欠損値の補完</summary>
    public void Normalize()
    {
        Value ??= string.Empty;
        Arguments ??= string.Empty;
        Name ??= string.Empty;
        if (Alternate is not null)
        {
            Alternate.Alternate = null;
            Alternate.Normalize();
        }
    }

    private static string GetDefaultValue(ActionType type)
    {
        return type switch
        {
            ActionType.AppVolume => nameof(AppVolumeChange.Up),
            ActionType.Timer => TimerDuration.Default,
            _ => string.Empty,
        };
    }
}
