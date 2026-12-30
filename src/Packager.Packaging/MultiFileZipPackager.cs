using System.IO.Compression;
using Packager.Core.Builders;

namespace Packager.Packaging;

public sealed class MultiFileZipPackager
{
    public string Package(StagingResult staging, string outputDirectory, string artifactName)
    {
        Directory.CreateDirectory(outputDirectory);
        var zipPath = Path.Combine(outputDirectory, $"{artifactName}.zip");
        if (File.Exists(zipPath)) File.Delete(zipPath);
        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var file in Directory.EnumerateFiles(staging.StagingDirectory, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFullPath(file).Equals(Path.GetFullPath(zipPath), StringComparison.OrdinalIgnoreCase)) continue;
            var relative = Path.GetRelativePath(staging.StagingDirectory, file).Replace('\\', '/');
            if (relative.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)) continue;
            if (relative.Contains(".pyinstaller-work/", StringComparison.OrdinalIgnoreCase) ||
                relative.Contains(".pyinstaller-spec/", StringComparison.OrdinalIgnoreCase) ||
                relative.Contains("__pycache__", StringComparison.OrdinalIgnoreCase) ||
                relative.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)) continue;
            archive.CreateEntryFromFile(file, relative, CompressionLevel.Optimal);
        }
        return zipPath;
    }
}
