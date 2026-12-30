using Packager.Runtime;

var argsMap = args.ToList();
var configIndex = argsMap.FindIndex(value => value.Equals("--config", StringComparison.OrdinalIgnoreCase));
var configPath = configIndex >= 0 && configIndex + 1 < argsMap.Count
    ? argsMap[configIndex + 1]
    : Path.Combine(AppContext.BaseDirectory, "runtime.json");

if (argsMap.Contains("--stop", StringComparer.OrdinalIgnoreCase))
{
    var config = RuntimeConfig.Load(configPath);
    var stopped = ProcessSupervisor.StopFromConfig(config, configPath, out var message);
    Console.WriteLine(message);
    return stopped ? 0 : 1;
}

int? port = null;
var portIndex = argsMap.FindIndex(value => value.Equals("--port", StringComparison.OrdinalIgnoreCase));
if (portIndex >= 0 && portIndex + 1 < argsMap.Count && int.TryParse(argsMap[portIndex + 1], out var parsedPort))
    port = parsedPort;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

try
{
    return await new LauncherHost().RunAsync(configPath, port, cancellation.Token);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[Packager] {ex.Message}");
    return 1;
}
