using System.Text.Encodings.Web;
using System.Text.Json;

namespace BarKeys.Model;

/// <summary>設定と JSON の相互変換</summary>
internal static class ConfigSerializer
{
    private static readonly ConfigJsonContext s_context = new(new JsonSerializerOptions(ConfigJsonContext.Default.Options)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    public static string Serialize(AppConfig config)
    {
        return JsonSerializer.Serialize(config, s_context.AppConfig);
    }

    public static AppConfig? Deserialize(string json)
    {
        return JsonSerializer.Deserialize(json, s_context.AppConfig);
    }
}
