namespace Packager.Core.Android;

public static class ApkSecretPolicy
{
    public static bool IsPersistable(string parameterName) => !parameterName.Equals("keystorePassword", StringComparison.OrdinalIgnoreCase);

    public static string RedactedKsPassMapping() => "apksigner sign --ks-pass file:***";
}
