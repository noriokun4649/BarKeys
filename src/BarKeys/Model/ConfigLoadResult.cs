namespace BarKeys.Model;

/// <summary>設定の読み込み結果</summary>
/// <param name="Config">読み込んだ設定</param>
/// <param name="IsFirstRun">設定ファイルの不在</param>
/// <param name="BrokenFilePath">破損ファイルの退避先</param>
public sealed record ConfigLoadResult(AppConfig Config, bool IsFirstRun, string? BrokenFilePath);
