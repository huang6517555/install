namespace Packager.Detector;

public static class StaticDirectoryDetector
{
    public static string? Detect(string projectRoot)
    {
        foreach (var candidate in new[] { "dist", "build", "public", "." })
        {
            var directory = candidate == "." ? projectRoot : Path.Combine(projectRoot, candidate);
            if (File.Exists(Path.Combine(directory, "index.html")))
            {
                return candidate;
            }
        }

        return null;
    }
}
