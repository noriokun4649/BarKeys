using System.Reflection;

namespace BarKeys;

/// <summary>アプリの共通情報</summary>
public static class AppInfo
{
    public const string Name = "BarKeys";

    private const string LicenseFileName = "LICENSE.txt";
    private const int VersionFieldCount = 3;

    private static readonly Assembly s_assembly = typeof(AppInfo).Assembly;

    public static string Version { get; } = s_assembly.GetName().Version?.ToString(VersionFieldCount) ?? string.Empty;

    public static string Copyright { get; } =
        s_assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

    /// <summary>第三者表記を含むライセンス全文</summary>
    public static string LicensePath => Path.Combine(AppContext.BaseDirectory, LicenseFileName);
}
