using System.Text.Json;
using System.Text.Json.Serialization;

namespace Packager.Core.Parameters;

public static class ParameterControlTypes
{
    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
    {
        "text", "textarea", "select", "checkbox", "file", "number", "password", "readonlyPath"
    };
}

public sealed record ParameterMetadata(
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("outputKind")] string OutputKind,
    [property: JsonPropertyName("toolOrModule")] string ToolOrModule,
    [property: JsonPropertyName("parameterName")] string ParameterName,
    [property: JsonPropertyName("requiredLevel")] string RequiredLevel,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("controlType")] string ControlType,
    [property: JsonPropertyName("defaultValue")] JsonElement DefaultValue,
    [property: JsonPropertyName("validationRule")] string ValidationRule,
    [property: JsonPropertyName("commandMapping")] string CommandMapping)
{
    public object NormalizedDefaultValue => ControlType == "number"
        ? (DefaultValue.ValueKind == JsonValueKind.Number ? DefaultValue.GetDecimal() : 0m)
        : DefaultValue.ValueKind == JsonValueKind.String ? DefaultValue.GetString() ?? string.Empty : DefaultValue.ToString();

    public string NormalizedDefaultText => Convert.ToString(NormalizedDefaultValue, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

    public bool IsRequired => RequiredLevel is "必填" or "必填确认";
}
