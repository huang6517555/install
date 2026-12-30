using System.Text.Json;

namespace Packager.Core.Ipc;

public sealed record IpcRequest(string Id, string Method, JsonElement? Params);

public sealed record IpcResponse(string Id, object? Result = null, IpcError? Error = null);

public sealed record IpcEvent(string Event, object? Params);
