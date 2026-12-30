namespace Packager.Core.Services;

public sealed record PortProbeResult(int Port, bool IsAvailable, int? OccupyingProcessId, string? Message);
