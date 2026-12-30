namespace Packager.Core.Logging;

public sealed record BuildLogEntry(DateTimeOffset Timestamp, string Stage, string Level, string Message, string? Raw, int Progress);
