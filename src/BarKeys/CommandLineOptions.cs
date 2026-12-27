using System.Globalization;
using BarKeys.Model;

namespace BarKeys;

/// <summary>起動時の引数</summary>
public sealed class CommandLineOptions
{
    /// <summary>トレイのみでの起動</summary>
    public const string TrayOption = "--tray";

    /// <summary>普段の権限で開く対象と、その引数</summary>
    public const string OpenOption = "--open";

    /// <summary>起動し直す前の BarKeys の番号</summary>
    public const string PreviousOption = "--previous";

    public const string ConfigOption = "--config";

    private const string ExitOption = "--exit";
    private const string AcceptInjectedOption = "--accept-injected";

    public bool StartsInTray { get; private init; }

    /// <summary>起動済みのアプリの終了</summary>
    public bool RequestsExit { get; private init; }

    /// <summary>合成キーの受け入れ(テスト用)</summary>
    public bool AcceptsInjected { get; private init; }

    /// <summary>既定以外の設定ファイル</summary>
    public string? ConfigPath { get; private init; }

    /// <summary>試験用の設定での起動。常用の BarKeys とは別に扱う</summary>
    public bool IsTest => ConfigPath is not null;

    /// <summary>普段の権限で開く対象</summary>
    public string? OpenTarget { get; private init; }

    public string OpenArguments { get; private init; } = string.Empty;

    /// <summary>終了を待つ、起動し直す前の BarKeys の番号</summary>
    public int? PreviousProcessId { get; private init; }

    /// <summary>設定の保存先のフォルダー</summary>
    public string FolderPath => Path.GetDirectoryName(Path.GetFullPath(ConfigPath ?? ConfigStore.DefaultPath))!;

    public static CommandLineOptions Parse(string[] args)
    {
        return new CommandLineOptions
        {
            StartsInTray = args.Contains(TrayOption),
            RequestsExit = args.Contains(ExitOption),
            AcceptsInjected = args.Contains(AcceptInjectedOption),
            ConfigPath = GetValues(args, ConfigOption).FirstOrDefault(),
            OpenTarget = GetValues(args, OpenOption).FirstOrDefault(),
            OpenArguments = GetValues(args, OpenOption).ElementAtOrDefault(1) ?? string.Empty,
            PreviousProcessId = GetProcessId(args),
        };
    }

    /// <summary>指定した引数より後ろの値</summary>
    private static IEnumerable<string> GetValues(string[] args, string option)
    {
        return args.SkipWhile(arg => arg != option).Skip(1);
    }

    private static int? GetProcessId(string[] args)
    {
        if (int.TryParse(GetValues(args, PreviousOption).FirstOrDefault(), CultureInfo.InvariantCulture, out int processId))
        {
            return processId;
        }

        return null;
    }
}
