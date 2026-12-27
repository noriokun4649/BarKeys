
namespace BarKeys;

/// <summary>動作の記録</summary>
/// <remarks>文章とマクロの内容は対象外</remarks>
public sealed class ActionLog(string folderPath)
{
    private const string FileName = "actions.log";
    private const string OldExtension = ".old";
    private const long MaxFileSize = 200_000;

    private readonly string _path = Path.Combine(folderPath, FileName);

    public void Write(string text)
    {
        try
        {
            Rotate();
            File.AppendAllText(_path, $"{DateTime.Now:MM-dd HH:mm:ss.fff}  {text}{Environment.NewLine}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void Rotate()
    {
        var file = new FileInfo(_path);
        if (file.Exists && file.Length > MaxFileSize)
        {
            file.MoveTo(_path + OldExtension, overwrite: true);
        }
    }
}
