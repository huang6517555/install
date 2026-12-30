namespace Packager.Core.Builders;

public enum CProjectKind
{
    SingleFile,
    CMake,
    Make,
    MsBuild
}

public sealed record CDependency(string Name, bool IsSystem, string? ResolvedPath, string? Source);

public sealed record InnoBuildPlan(
    string SourceStagingDirectory,
    string OutputDirectory,
    string ArtifactName,
    string SourceKind,
    IReadOnlyDictionary<string, object?> Parameters);
