using System.Text.Json.Serialization;

namespace Packager.Core.Parameters;

public sealed record ParameterDocument(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("fields")] IReadOnlyList<string> Fields,
    [property: JsonPropertyName("items")] IReadOnlyList<ParameterMetadata> Items);
