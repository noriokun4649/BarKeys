namespace BarKeys.Device;

/// <summary>本体LEDの光り方</summary>
public static class LedPattern
{
    private static readonly string[] s_names = ["触れたキーが緑", "白の全点灯", "青の全点灯", "レインボー"];

    public static string Name(int? value)
    {
        if (value is not { } index)
        {
            return "確認中";
        }

        if (index < 0 || index >= s_names.Length)
        {
            return $"不明({index})";
        }

        return s_names[index];
    }
}
