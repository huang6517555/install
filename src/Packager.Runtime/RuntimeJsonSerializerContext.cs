using System.Text.Json.Serialization;

namespace Packager.Runtime;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(RuntimeConfig))]
[JsonSerializable(typeof(ServicePidRecord))]
internal partial class RuntimeJsonSerializerContext : JsonSerializerContext
{
}
