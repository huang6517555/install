namespace Packager.Core.Android;

public sealed record AndroidEnvironmentInfo(
    string? NodeVersion,
    string? JavaVersion,
    string? AndroidSdkDir,
    bool HasAdb,
    bool HasSdkManager,
    bool HasZipalign,
    bool HasApkSigner,
    IReadOnlyList<string> MissingItems);
