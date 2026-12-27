namespace BarKeys.UI;

/// <summary>スイッチの左に置く状態の表示</summary>
public static class SwitchText
{
    public static string Get(bool isOn)
    {
        if (isOn)
        {
            return "オン";
        }

        return "オフ";
    }
}
