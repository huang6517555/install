namespace Packager.Core.Models;

public sealed record EntryCandidate(
    string Path,
    string Kind,
    bool IsPreferred = false);
