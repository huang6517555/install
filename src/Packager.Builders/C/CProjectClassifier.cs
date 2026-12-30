using Packager.Core.Builders;

namespace Packager.Builders.C;

public sealed class CProjectClassifier
{
    public CProjectKind Classify(string projectRoot, string entry)
    {
        var fullEntry = Path.Combine(projectRoot, entry);
        if (fullEntry.EndsWith("CMakeLists.txt", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(projectRoot, "CMakeLists.txt"))) return CProjectKind.CMake;
        if (fullEntry.EndsWith("Makefile", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(projectRoot, "Makefile"))) return CProjectKind.Make;
        if (fullEntry.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase) || Directory.EnumerateFiles(projectRoot, "*.vcxproj", SearchOption.AllDirectories).Any()) return CProjectKind.MsBuild;
        return CProjectKind.SingleFile;
    }
}
