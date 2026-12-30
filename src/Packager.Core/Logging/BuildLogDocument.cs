namespace Packager.Core.Logging;

public sealed record BuildLogDocument(string BuildId, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, IReadOnlyList<BuildLogEntry> Entries);
