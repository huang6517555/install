using System.Text.Json;
using System.Text.Json.Serialization;

namespace Packager.Runtime;

public sealed record RuntimeConfig(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("appName")] string AppName,
    [property: JsonPropertyName("mode")] string Mode,
    [property: JsonPropertyName("port")] int Port,
    [property: JsonPropertyName("host")] string Host,
    [property: JsonPropertyName("staticDir")] string? StaticDir,
    [property: JsonPropertyName("logFile")] string? LogFile,
    [property: JsonPropertyName("pidFile")] string PidFile,
    [property: JsonPropertyName("spaFallback")] bool SpaFallback = true)
{
    public static RuntimeConfig Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize(json, RuntimeJsonSerializerContext.Default.RuntimeConfig)
            ?? throw new InvalidDataException("runtime.json 为空或格式不正确。");
    }

    public string ResolvePath(string value, string configPath)
    {
        var expanded = Environment.ExpandEnvironmentVariables(value);
        return Path.IsPathRooted(expanded)
            ? expanded
            : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(configPath)!, expanded));
    }
}
