namespace BarKeys.Actions;

/// <summary>キーボードとマウスの入力の送信</summary>
public interface IInputSender
{
    void Key(int virtualKey, bool isDown);

    /// <summary>同時押しの一括送信</summary>
    void Chord(IReadOnlyList<int> virtualKeys);

    void Text(string text);

    void Click(bool isRight);
}
