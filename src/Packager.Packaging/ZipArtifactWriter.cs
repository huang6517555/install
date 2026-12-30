using System.IO.Compression;

namespace Packager.Packaging;

public static class ZipArtifactWriter
{
    public static string Create(string stagingDirectory, string outputDirectory, string artifactName)
    {
        Directory.CreateDirectory(outputDirectory);
        var zipPath = Path.Combine(outputDirectory, $"{artifactName}.zip");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        ZipFile.CreateFromDirectory(stagingDirectory, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
        return zipPath;
    }
}
