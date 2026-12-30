namespace Packager.Builders.Common;

public static class DependencyScanner
{
    public static IReadOnlyList<string> FindFiles(string root, params string[] patterns)
    {
        if (!Directory.Exists(root)) return Array.Empty<string>();
        return patterns
            .SelectMany(pattern => Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories))
            .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase) &&
                           !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase) &&
                           !path.Contains("\\node_modules\\", StringComparison.OrdinalIgnoreCase) &&
                           !path.Contains("\\__pycache__\\", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
