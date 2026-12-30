namespace Packager.Core.Ipc;

public static class IpcProtocol
{
    public const string PipePrefix = "Packager.Agent.";

    public static string BuildPipeName(string instanceId) => $"{PipePrefix}{instanceId}";
}
