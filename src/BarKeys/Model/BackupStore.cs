using System.Text.Json;
using System.Text.RegularExpressions;

namespace BarKeys.Model;

/// <summary>設定のバックアップ</summary>
public sealed partial class BackupStore(string configFolderPath)
{
    private const int MaxSnapshots = 3;
    private const string FolderName = "backups";
    private const string SearchPattern = "config-*.json";
    private const string InvalidFileMessage = "BarKeys の設定ファイルではありません。";

    public string FolderPath { get; } = Path.Combine(configFolderPath, FolderName);

    public static void Export(AppConfig config, string path)
    {
        ConfigStore.Write(config, path);
    }

    /// <exception cref="FormatException">設定ファイル以外、または新しい版の設定ファイル</exception>
    public static AppConfig Import(string path)
    {
        AppConfig config = Read(File.ReadAllText(path));
        if (config.Version > AppConfig.CurrentVersion)
        {
            throw new FormatException("新しい版の BarKeys で保存されたファイルのため読み込めません。");
        }

        config.Normalize();
        return config;
    }

    /// <summary>控えの作成と古い控えの削除</summary>
    /// <returns>作成した控えの場所</returns>
    public string CreateSnapshot(AppConfig config, BackupReason reason)
    {
        string name = $"config-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{reason.ToString().ToLowerInvariant()}.json";
        string path = Path.Combine(FolderPath, name);
        ConfigStore.Write(config, path);
        foreach (string oldPath in GetSnapshots().Skip(MaxSnapshots))
        {
            File.Delete(oldPath);
        }

        return path;
    }

    /// <summary>1日1回の、変更時のみの控えの作成</summary>
    public void CreateDailySnapshot(AppConfig config)
    {
        if (GetSnapshots().FirstOrDefault() is { } latest)
        {
            bool isCreatedToday = File.GetLastWriteTime(latest).Date == DateTime.Today;
            if (isCreatedToday || File.ReadAllText(latest) == ConfigSerializer.Serialize(config))
            {
                return;
            }
        }

        CreateSnapshot(config, BackupReason.Auto);
    }

    private static AppConfig Read(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (!HasLayers(document.RootElement))
            {
                throw new FormatException(InvalidFileMessage);
            }

            return ConfigSerializer.Deserialize(json) ?? throw new FormatException(InvalidFileMessage);
        }
        catch (JsonException exception)
        {
            throw new FormatException("ファイルが壊れているか、BarKeys の設定ファイルではありません。", exception);
        }
    }

    private static bool HasLayers(JsonElement root)
    {
        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty(nameof(AppConfig.Layers), out JsonElement layers)
            && layers.ValueKind == JsonValueKind.Array
            && layers.GetArrayLength() > 0;
    }

    [GeneratedRegex(@"^config-\d{8}-\d{6}-\d{3}-(auto|restore)\.json$")]
    private static partial Regex SnapshotNamePattern();

    /// <summary>作成済みの控え(新しい順)</summary>
    private IReadOnlyList<string> GetSnapshots()
    {
        if (!Directory.Exists(FolderPath))
        {
            return [];
        }

        return
        [
            .. Directory.GetFiles(FolderPath, SearchPattern)
                .Where(path => SnapshotNamePattern().IsMatch(Path.GetFileName(path)))
                .OrderByDescending(Path.GetFileName, StringComparer.Ordinal),
        ];
    }
}
