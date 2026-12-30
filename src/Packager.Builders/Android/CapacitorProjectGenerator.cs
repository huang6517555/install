using System.Text.Json;

namespace Packager.Builders.Android;

public sealed record CapacitorProjectInfo(string WorkDirectory, string WebDirectory, string AppId, string AppName, string CapacitorVersion);

public sealed class CapacitorProjectGenerator
{
    public CapacitorProjectInfo Create(string workDirectory, string webDirectory, string appId, string appName, string capacitorVersion)
    {
        Directory.CreateDirectory(workDirectory);
        var www = Path.Combine(workDirectory, "www");
        CopyDirectory(webDirectory, www);
        var packageJson = Path.Combine(workDirectory, "package.json");
        if (!File.Exists(packageJson))
            File.WriteAllText(packageJson, JsonSerializer.Serialize(new { name = "packager-capacitor-app", version = "1.0.0", @private = true }, new JsonSerializerOptions { WriteIndented = true }));
        File.WriteAllText(Path.Combine(workDirectory, "capacitor.config.json"), JsonSerializer.Serialize(new { appId, appName, webDir = "www" }, new JsonSerializerOptions { WriteIndented = true }));
        return new CapacitorProjectInfo(workDirectory, www, appId, appName, capacitorVersion);
    }

    private static void CopyDirectory(string source, string target)
    {
        if (Directory.Exists(target)) Directory.Delete(target, true);
        Directory.CreateDirectory(target);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, true);
        }
    }
}
