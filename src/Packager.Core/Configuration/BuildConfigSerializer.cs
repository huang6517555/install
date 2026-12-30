using System.Text.Json;
using System.Text.Json.Serialization;
using Packager.Core.Diagnostics;
using Packager.Core.Models;

namespace Packager.Core.Configuration;

public sealed class BuildConfigSerializer
{
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public void Save(BuildPlan plan, string path)
    {
        var parameters = plan.Parameters
            .Where(pair => !pair.Key.Contains("password", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(pair => pair.Key, pair => (object?)SensitiveDataRedactor.Redact(pair.Value?.ToString() ?? string.Empty), StringComparer.Ordinal);
        var config = new SavedBuildConfig(1, plan.Project.ProjectRoot, plan.Project.Language, plan.Project.EntryOrMainFile, plan.OutputKind, plan.OutputDirectory, parameters, DateTimeOffset.UtcNow);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(config, _options));
    }

    public SavedBuildConfig Load(string path) => JsonSerializer.Deserialize<SavedBuildConfig>(File.ReadAllText(path), _options) ?? throw new InvalidDataException("保存的构建配置为空。");
}
