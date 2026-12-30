using System.Net;
using System.Net.Sockets;
using Packager.Core.Runtime;

namespace Packager.Runtime;

public sealed class PortInjector
{
    public PortInjectionResult Inject(string command, IReadOnlyList<string> arguments, int externalPort, string host = "127.0.0.1")
    {
        var hasToken = command.Contains("${PORT}", StringComparison.Ordinal) || command.Contains("${HOST}", StringComparison.Ordinal) || arguments.Any(argument => argument.Contains("${PORT}", StringComparison.Ordinal) || argument.Contains("${HOST}", StringComparison.Ordinal));
        if (hasToken)
        {
            return new PortInjectionResult(
                true,
                command.Replace("${PORT}", externalPort.ToString(), StringComparison.Ordinal).Replace("${HOST}", host, StringComparison.Ordinal),
                arguments.Select(argument => argument.Replace("${PORT}", externalPort.ToString(), StringComparison.Ordinal).Replace("${HOST}", host, StringComparison.Ordinal)).ToArray(),
                host,
                externalPort,
                false,
                null);
        }

        var upstreamPort = GetEphemeralPort();
        return new PortInjectionResult(false, command, arguments, "127.0.0.1", upstreamPort, true, "启动命令不包含 ${HOST}/${PORT}，降级为回环端口反代。");
    }

    private static int GetEphemeralPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
