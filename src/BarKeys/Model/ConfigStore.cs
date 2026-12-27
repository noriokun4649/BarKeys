using System.Text.Json;

namespace BarKeys.Model;

/// <summary>設定ファイルの読み書き</summary>
public sealed class ConfigStore(string filePath)
{
    private const string FileName = "config.json";
    private const string TemporaryExtension = ".tmp";

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppInfo.Name,
        FileName);

    public string FilePath { get; } = Path.GetFullPath(filePath);

    public string FolderPath => Path.GetDirectoryName(FilePath)!;

    /// <summary>設定の読み込み。破損時は退避と初期設定での続行</summary>
    public ConfigLoadResult Load()
    {
        bool isFirstRun = !File.Exists(FilePath);
        AppConfig? config = null;
        string? brokenFilePath = null;
        if (!isFirstRun)
        {
            config = TryRead();
            if (config is null)
            {
                brokenFilePath = $"{FilePath}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Copy(FilePath, brokenFilePath, overwrite: true);
            }
        }

        config ??= new AppConfig();
        config.Normalize();
        return new ConfigLoadResult(config, isFirstRun, brokenFilePath);
    }

    public void Save(AppConfig config)
    {
        Write(config, FilePath);
    }

    /// <summary>一時ファイル経由の書き込み</summary>
    internal static void Write(AppConfig config, string path)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        string temporaryPath = fullPath + TemporaryExtension;
        File.WriteAllText(temporaryPath, ConfigSerializer.Serialize(config));
        File.Move(temporaryPath, fullPath, overwrite: true);
    }

    private AppConfig? TryRead()
    {
        try
        {
            return ConfigSerializer.Deserialize(File.ReadAllText(FilePath));
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
