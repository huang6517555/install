namespace Packager.Core.Artifacts;

public sealed record ArtifactInspection(string Path, string Kind, long Size, bool Exists, IReadOnlyList<string> Entries);
