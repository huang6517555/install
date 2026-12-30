namespace Packager.Core.Models;

public enum ServiceStatus
{
    Stopped,
    Starting,
    Running,
    Unhealthy
}

public sealed record ServiceState(
    ServiceStatus Status,
    int? ProcessId,
    int? Port,
    string? LogPath);
