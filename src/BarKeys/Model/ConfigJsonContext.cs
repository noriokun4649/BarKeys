using System.Text.Json.Serialization;

namespace BarKeys.Model;

/// <summary>設定の JSON の変換処理の自動生成</summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppConfig))]
internal sealed partial class ConfigJsonContext : JsonSerializerContext;
