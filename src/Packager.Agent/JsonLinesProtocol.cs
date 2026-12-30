using System.Text;
using System.Text.Json;
using Packager.Core.Ipc;

namespace Packager.Agent;

public static class JsonLinesProtocol
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static IpcRequest? DeserializeRequest(string line) =>
        JsonSerializer.Deserialize<IpcRequest>(line, Options);

    public static string Serialize(object message) =>
        JsonSerializer.Serialize(message, Options);

    public static StreamReader CreateReader(Stream stream) => new(stream, new UTF8Encoding(false), leaveOpen: true);

    public static StreamWriter CreateWriter(Stream stream) => new(stream, new UTF8Encoding(false), leaveOpen: true)
    {
        AutoFlush = true,
        NewLine = "\n"
    };
}
