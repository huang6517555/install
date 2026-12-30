namespace Packager.Core.Runtime;

public sealed record PortInjectionResult(
    bool Injected,
    string? Command,
    IReadOnlyList<string> Arguments,
    string? UpstreamHost,
    int? UpstreamPort,
    bool RequiresReverseProxy,
    string? Reason);

public sealed record HealthCheckResult(bool Healthy, int? StatusCode, string? Error, TimeSpan Elapsed);
