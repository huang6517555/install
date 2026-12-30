using System.Text.Json;
using Packager.Core.Ipc;
using Packager.Core.Services;

namespace Packager.Agent;

public sealed class AgentRequestRouter
{
    private readonly PortProbeService _portProbe = new();
    private readonly ServiceController _serviceController = new();

    public async Task<object> RouteAsync(IpcRequest request, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return request.Method switch
        {
            "Heartbeat" => new { status = "ok", timestamp = DateTimeOffset.UtcNow },
            "GetAgentInfo" => new
            {
                processId = Environment.ProcessId,
                user = Environment.UserName,
                protocol = "Named Pipe + JSON Lines"
            },
            "SubscribeLogs" => new { subscribed = true },
            "ProbePort" => ProbePort(request.Params),
            "StartService" => StartService(request.Params),
            "StopService" => StopService(request.Params),
            "GetServiceState" => GetServiceState(request.Params),
            _ => throw new AgentRequestException("METHOD_NOT_FOUND", $"不支持的方法：{request.Method}")
        };
    }

    private object ProbePort(JsonElement? parameters)
    {
        var port = ReadPort(parameters) ?? throw new AgentRequestException("INVALID_PARAMS", "ProbePort 需要 port。");
        return _portProbe.Probe(port);
    }

    private object StartService(JsonElement? parameters)
    {
        var values = ReadServiceParams(parameters);
        return _serviceController.Start(values.LauncherPath, values.ConfigPath, values.Port);
    }

    private object StopService(JsonElement? parameters)
    {
        var values = ReadServiceParams(parameters, requirePort: false);
        return _serviceController.Stop(values.LauncherPath, values.ConfigPath);
    }

    private object GetServiceState(JsonElement? parameters)
    {
        var values = ReadServiceParams(parameters, requirePort: false);
        return _serviceController.GetState(values.ConfigPath);
    }

    private static int? ReadPort(JsonElement? parameters)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } value || !value.TryGetProperty("port", out var port))
            return null;
        return port.TryGetInt32(out var number) ? number : null;
    }

    private static (string LauncherPath, string ConfigPath, int? Port) ReadServiceParams(JsonElement? parameters, bool requirePort = true)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } value ||
            !value.TryGetProperty("launcherPath", out var launcher) ||
            !value.TryGetProperty("configPath", out var config))
            throw new AgentRequestException("INVALID_PARAMS", "服务请求需要 launcherPath 和 configPath。");
        var port = ReadPort(parameters);
        if (requirePort && port is null) throw new AgentRequestException("INVALID_PARAMS", "启动服务需要 port。");
        return (launcher.GetString() ?? string.Empty, config.GetString() ?? string.Empty, port);
    }
}

public sealed class AgentRequestException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
