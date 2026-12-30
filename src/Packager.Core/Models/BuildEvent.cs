namespace Packager.Core.Models;

public sealed record BuildEvent(
    DateTimeOffset Timestamp,
    string Stage,
    string Level,
    string Message,
    string? Raw,
    int Progress);
