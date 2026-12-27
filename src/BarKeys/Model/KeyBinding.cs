using BarKeys.Device;

namespace BarKeys.Model;

/// <summary>1つのキーへの割り当て</summary>
public sealed class KeyBinding
{
    /// <summary>表示名。空の場合は自動命名</summary>
    public string Label { get; set; } = string.Empty;

    public KeyAction Tap { get; set; } = new();

    public KeyAction DoubleTap { get; set; } = new();

    public KeyAction Hold { get; set; } = new();

    public KeyAction GetAction(Gesture gesture)
    {
        return gesture switch
        {
            Gesture.DoubleTap => DoubleTap,
            Gesture.Hold => Hold,
            _ => Tap,
        };
    }

    /// <summary>短押し、2回押し、長押しの順で最初の設定済みの動作</summary>
    public KeyAction? GetPrimaryAction()
    {
        return new[] { Tap, DoubleTap, Hold }.FirstOrDefault(action => action.IsSet);
    }

    public KeyBinding Clone()
    {
        return new KeyBinding
        {
            Label = Label,
            Tap = Tap.Clone(),
            DoubleTap = DoubleTap.Clone(),
            Hold = Hold.Clone(),
        };
    }

    /// <summary>欠損値の補完</summary>
    public void Normalize()
    {
        Label ??= string.Empty;
        Tap ??= new KeyAction();
        DoubleTap ??= new KeyAction();
        Hold ??= new KeyAction();
        Tap.Normalize();
        DoubleTap.Normalize();
        Hold.Normalize();
    }
}
