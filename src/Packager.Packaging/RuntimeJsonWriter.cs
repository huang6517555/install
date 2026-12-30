using System.Text.Json;
using System.Text.Json.Serialization;

namespace Packager.Packaging;

public sealed record HtmlRuntimeJson(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("appName")] string AppName,
    [property: JsonPropertyName("mode")] string Mode,
    [property: JsonPropertyName("port")] int Port,
    [property: JsonPropertyName("host")] string Host,
    [property: JsonPropertyName("staticDir")] string StaticDir,
    [property: JsonPropertyName("spaFallback")] bool SpaFallback,
    [property: JsonPropertyName("logFile")] string LogFile,
    [property: JsonPropertyName("pidFile")] string PidFile);

public static class RuntimeJsonWriter
{
    public static void Write(string path, HtmlRuntimeJson config)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };
        File.WriteAllText(path, JsonSerializer.Serialize(config, options));
    }
}
