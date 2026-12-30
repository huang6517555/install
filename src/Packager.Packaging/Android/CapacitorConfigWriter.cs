using System.Text.Json;

namespace Packager.Packaging.Android;

public static class CapacitorConfigWriter
{
    public static void Write(string path, string appId, string appName, string webDir = "www")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(new { appId, appName, webDir }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
