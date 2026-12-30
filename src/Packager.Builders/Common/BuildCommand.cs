using Packager.Core.Builders;

namespace Packager.Builders.Common;

public static class BuildCommandFormatter
{
    public static string ToDisplayText(BuildCommand command)
    {
        var arguments = string.Join(" ", command.Arguments.Select(Quote));
        return $"{command.FileName} {arguments}".Trim();
    }

    private static string Quote(string value) => value.Contains(' ') || value.Contains('"') ? $"\"{value.Replace("\"", "\\\"", StringComparison.Ordinal)}\"" : value;
}
