using System.Text.RegularExpressions;

namespace Packager.Core.Parameters;

public sealed record TokenContext(
    string ProjectDirectory,
    string ProjectDirectoryName,
    string ArtifactName,
    string VersionInfo,
    string AppName,
    string? AutoDetectedPath = null);

public static partial class TokenResolver
{
    public static string Resolve(string value, TokenContext context)
    {
        var result = value
            .Replace("<项目目录>", context.ProjectDirectory, StringComparison.Ordinal)
            .Replace("<项目目录名>", context.ProjectDirectoryName, StringComparison.Ordinal)
            .Replace("<artifactName>", context.ArtifactName, StringComparison.Ordinal)
            .Replace("<versionInfo>", context.VersionInfo, StringComparison.Ordinal)
            .Replace("<appName>", context.AppName, StringComparison.Ordinal);
        return AutoDetectedTokenRegex().Replace(result, _ => context.AutoDetectedPath ?? string.Empty);
    }

    [GeneratedRegex("<自动检测[:：][^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex AutoDetectedTokenRegex();
}
