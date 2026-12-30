using System.IO.Pipes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using Packager.Core.Ipc;
using Packager.Core.Models;

namespace Packager.Agent;

public sealed class NamedPipeAgent
{
    private readonly string _pipeName;
    private readonly AgentRequestRouter _router;
    private readonly EventBuffer _events;

    public NamedPipeAgent(string? pipeName = null, AgentRequestRouter? router = null, EventBuffer? events = null)
    {
        _pipeName = pipeName ?? BuildCurrentUserPipeName();
        _router = router ?? new AgentRequestRouter();
        _events = events ?? new EventBuffer();
    }

    public string PipeName => _pipeName;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await using var server = CreateServer(_pipeName);
            try
            {
                await server.WaitForConnectionAsync(cancellationToken);
                await HandleClientAsync(server, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (IOException)
            {
                if (cancellationToken.IsCancellationRequested) break;
            }
        }
    }

    public static string BuildCurrentUserPipeName()
    {
        var sid = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
        var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sid)))[..16];
        return IpcProtocol.BuildPipeName(hash);
    }

    private static NamedPipeServerStream CreateServer(string pipeName)
    {
        var security = NamedPipeSecurity.CreateCurrentUserSecurity();
        return NamedPipeServerStreamAcl.Create(
            pipeName,
            PipeDirection.InOut,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            0,
            0,
            security);
    }

    private async Task HandleClientAsync(NamedPipeServerStream server, CancellationToken cancellationToken)
    {
        using var reader = JsonLinesProtocol.CreateReader(server);
        using var writer = JsonLinesProtocol.CreateWriter(server);
        await SendAsync(writer, new IpcEvent("AgentReady", new
        {
            pipe = _pipeName,
            processId = Environment.ProcessId,
            user = Environment.UserName
        }));

        while (!cancellationToken.IsCancellationRequested && server.IsConnected)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var request = JsonLinesProtocol.DeserializeRequest(line)
                    ?? throw new AgentRequestException("INVALID_JSON", "请求不是有效的 JSON 对象。");
                var result = await _router.RouteAsync(request, cancellationToken);
                await SendAsync(writer, new IpcResponse(request.Id, result));
                _events.Add(new BuildEvent(DateTimeOffset.UtcNow, "ipc", "info", $"已处理 {request.Method}", line, 0));
                if (request.Method == "Heartbeat")
                {
                    await SendAsync(writer, new IpcEvent("Heartbeat", new { timestamp = DateTimeOffset.UtcNow }));
                }
            }
            catch (AgentRequestException ex)
            {
                await SendAsync(writer, new IpcResponse("unknown", null, new IpcError(ex.Code, ex.Message)));
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                await SendAsync(writer, new IpcResponse("unknown", null, new IpcError("INVALID_REQUEST", ex.Message)));
            }
        }
    }

    private static async Task SendAsync(StreamWriter writer, object message)
    {
        await writer.WriteLineAsync(JsonLinesProtocol.Serialize(message));
    }
}
