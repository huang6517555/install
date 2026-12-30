using System.Text.Json;

namespace Packager.Core.Parameters;

public sealed class ParameterMetadataLoader
{
    public static readonly string[] RequiredFields =
    {
        "language", "outputKind", "toolOrModule", "parameterName", "requiredLevel",
        "description", "controlType", "defaultValue", "validationRule", "commandMapping"
    };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ParameterDocument Load(string path)
    {
        if (!File.Exists(path))
            throw new ParameterValidationException($"参数文件不存在：{path}");

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("schemaVersion", out _) ||
            !root.TryGetProperty("fields", out _) ||
            !root.TryGetProperty("items", out _))
        {
            throw new ParameterValidationException("参数文件必须包含 schemaVersion、fields、items。");
        }

        var fields = root.GetProperty("fields").EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToArray();
        ValidateFields(fields);

        var items = new List<ParameterMetadata>();
        var itemIndex = 0;
        foreach (var item in root.GetProperty("items").EnumerateArray())
        {
            ValidateItemShape(item, itemIndex);
            var metadata = JsonSerializer.Deserialize<ParameterMetadata>(item.GetRawText(), JsonOptions)
                ?? throw new ParameterValidationException($"第 {itemIndex} 项无法解析。");
            ValidateItem(metadata, itemIndex);
            items.Add(metadata);
            itemIndex++;
        }

        var schemaVersion = root.GetProperty("schemaVersion").GetInt32();
        return new ParameterDocument(schemaVersion, fields, items);
    }

    private static void ValidateFields(IReadOnlyList<string> fields)
    {
        if (fields.Count != RequiredFields.Length || !fields.SequenceEqual(RequiredFields, StringComparer.Ordinal))
            throw new ParameterValidationException($"fields 必须严格包含固定 10 字段：{string.Join(", ", RequiredFields)}。");
    }

    private static void ValidateItemShape(JsonElement item, int index)
    {
        if (item.ValueKind != JsonValueKind.Object)
            throw new ParameterValidationException($"第 {index} 项不是 JSON 对象。");

        var names = item.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        var expected = RequiredFields.OrderBy(name => name, StringComparer.Ordinal).ToArray();
        if (!names.SequenceEqual(expected, StringComparer.Ordinal))
        {
            var missing = RequiredFields.Where(field => !names.Contains(field, StringComparer.Ordinal));
            var extra = names.Where(field => !RequiredFields.Contains(field, StringComparer.Ordinal));
            throw new ParameterValidationException($"第 {index} 项字段错误；缺少：{string.Join(", ", missing)}；多余：{string.Join(", ", extra)}。");
        }
    }

    private static void ValidateItem(ParameterMetadata item, int index)
    {
        if (string.IsNullOrWhiteSpace(item.ParameterName))
            throw new ParameterValidationException($"第 {index} 项 parameterName 不能为空。");
        if (!ParameterControlTypes.Allowed.Contains(item.ControlType))
            throw new ParameterValidationException($"第 {index} 项 {item.ParameterName} 的 controlType 非法：{item.ControlType}。");
        if (item.ControlType == "select" && !item.ValidationRule.Contains("枚举:", StringComparison.Ordinal))
            throw new ParameterValidationException($"第 {index} 项 {item.ParameterName} 的 select 缺少“枚举:”定义。");
    }
}
