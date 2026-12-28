using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Core;

/// <summary>Strict JSON for case files: missing, null and unknown fields are errors.</summary>
public static class CaseJson
{
    public const string TruthFileName = "truth.SPOILER.json";

    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        AllowDuplicateProperties = false,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static CaseFile Read(string json) =>
        JsonSerializer.Deserialize<CaseFile>(json, Options) ?? throw new JsonException("The case file is empty.");

    public static string Write(CaseFile file) => JsonSerializer.Serialize(file, Options);
}
