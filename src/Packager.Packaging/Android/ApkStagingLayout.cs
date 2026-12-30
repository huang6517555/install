using Packager.Core.Models;

namespace Packager.Packaging.Android;

public static class ApkStagingLayout
{
    public static string Recreate(string outputDirectory)
    {
        var path = StagingLayout.Recreate(outputDirectory, OutputKind.AndroidApk);
        Directory.CreateDirectory(Path.Combine(path, "capacitor"));
        return path;
    }
}
