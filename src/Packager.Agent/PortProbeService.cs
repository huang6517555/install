using Packager.Core.Services;

namespace Packager.Agent;

public sealed class PortProbeService
{
    private readonly PortProbe _probe = new();

    public PortProbeResult Probe(int port) => _probe.Probe(port);
}
