using System.Text.Json;

namespace Packager.Builders.JavaScript;

public static class SeaConfigWriter
{
    public static void Write(string path, string main, string output, IReadOnlyList<string> assets, string? execArgv = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["main"] = main,
            ["output"] = output,
            ["disableExperimentalSEAWarning"] = true,
            ["useCodeCache"] = true,
            ["useSnapshot"] = false,
            ["assets"] = assets.ToDictionary(asset => Path.GetFileName(asset), asset => asset)
        };
        if (!string.IsNullOrWhiteSpace(execArgv)) payload["execArgv"] = new[] { execArgv };
        File.WriteAllText(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
    }
}
