using System.Text.Json;

namespace Packager.Core.Artifacts;

public sealed class RuntimeJsonValidator
{
    public ArtifactValidationReport Validate(string path)
    {
        var errors = new List<string>();
        if (!File.Exists(path)) return new ArtifactValidationReport(false, new[] { "runtime.json 不存在。" }, Array.Empty<string>());
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            foreach (var required in new[] { "schemaVersion", "appName", "mode", "port", "host", "pidFile" })
                if (!root.TryGetProperty(required, out _)) errors.Add($"runtime.json 缺少字段：{required}。");
            if (root.TryGetProperty("port", out var port) && (!port.TryGetInt32(out var number) || number is < 1 or > 65535)) errors.Add("runtime.json 的 port 无效。");
        }
        catch (JsonException) { errors.Add("runtime.json 不是有效 JSON。"); }
        return new ArtifactValidationReport(errors.Count == 0, errors, Array.Empty<string>());
    }
}
