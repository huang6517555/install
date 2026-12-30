using Packager.Agent;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

var agent = new NamedPipeAgent();
Console.WriteLine($"Packager.Agent listening on \\.\\pipe\\{agent.PipeName}");
await agent.RunAsync(cancellation.Token);
