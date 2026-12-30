namespace Packager.Core.Android;

public sealed record ApkSigningPlan(string BuildType, string? KeystorePath, string? Alias, bool RequiresLocalKeystore)
{
    public static ApkSigningPlan FromBuildType(string buildType, string? keystorePath, string? alias) =>
        buildType.Equals("release", StringComparison.OrdinalIgnoreCase)
            ? new ApkSigningPlan("release", keystorePath, alias, true)
            : new ApkSigningPlan("debug", null, null, false);
}
