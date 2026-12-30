using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Packager.Agent;

namespace Packager.Agent.Tests;

public sealed class NamedPipeIntegrationTests
{
    [Fact]
    public async Task NamedPipe_SendsReadyEvent_AndHeartbeatResponse()
    {
        var pipeName = $"Packager.Agent.Test.{Guid.NewGuid():N}";
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var agent = new NamedPipeAgent(pipeName);
        var serverTask = agent.RunAsync(cancellation.Token);

        await using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await client.ConnectAsync(cancellation.Token);
        using var reader = new StreamReader(client, new UTF8Encoding(false), leaveOpen: true);
        using var writer = new StreamWriter(client, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true, NewLine = "\n" };

        using var ready = JsonDocument.Parse(await reader.ReadLineAsync(cancellation.Token) ?? throw new InvalidOperationException());
        Assert.Equal("AgentReady", ready.RootElement.GetProperty("event").GetString());

        await writer.WriteLineAsync("{\"id\":\"req-1\",\"method\":\"Heartbeat\",\"params\":{}}");
        using var response = JsonDocument.Parse(await reader.ReadLineAsync(cancellation.Token) ?? throw new InvalidOperationException());
        Assert.Equal("req-1", response.RootElement.GetProperty("id").GetString());
        Assert.Equal("ok", response.RootElement.GetProperty("result").GetProperty("status").GetString());

        using var heartbeatEvent = JsonDocument.Parse(await reader.ReadLineAsync(cancellation.Token) ?? throw new InvalidOperationException());
        Assert.Equal("Heartbeat", heartbeatEvent.RootElement.GetProperty("event").GetString());

        cancellation.Cancel();
        await serverTask;
    }
}
