using Packager.Core.Models;

namespace Packager.Packaging;

public static class StagingLayout
{
    public static string GetDirectory(string outputDirectory, OutputKind kind) =>
        Path.Combine(outputDirectory, $"staging-{kind.ToString().ToLowerInvariant()}");

    public static string Recreate(string outputDirectory, OutputKind kind)
    {
        var directory = GetDirectory(outputDirectory, kind);
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        Directory.CreateDirectory(directory);
        return directory;
    }
}
