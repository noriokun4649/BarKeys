namespace BarKeys.Model;

/// <summary>レイヤーの色</summary>
public static class LayerColors
{
    public const string Blue = "#4C8DFF";
    public const string Green = "#3DAA6D";
    public const string Orange = "#F28C4B";
    public const string Purple = "#9B6BDF";
    public const string Teal = "#2AA7B8";
    public const string Pink = "#D9577E";
    public const string Gold = "#C79A2B";
    public const string Gray = "#7A8699";

    public static IReadOnlyList<string> All { get; } = [Blue, Green, Orange, Purple, Teal, Pink, Gold, Gray];

    /// <summary>番号に応じた循環選択</summary>
    public static string Pick(int index)
    {
        return All[index % All.Count];
    }
}
