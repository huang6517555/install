using System.Text.RegularExpressions;

namespace Packager.Core.Diagnostics;

public static partial class SensitiveDataRedactor
{
    public static string Redact(string value)
    {
        var result = KsPassRegex().Replace(value, "--ks-pass file:***");
        result = PasswordFieldRegex().Replace(result, "$1***");
        return result;
    }

    [GeneratedRegex(@"--ks-pass\s+file:\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex KsPassRegex();

    [GeneratedRegex(@"((?:password|passwd|keystorePassword)\s*[=:]\s*)[^\s,;]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PasswordFieldRegex();
}
