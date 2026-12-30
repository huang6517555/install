using Packager.Core.Models;

namespace Packager.Core.Configuration;

public sealed record SavedBuildConfig(
    int SchemaVersion,
    string ProjectRoot,
    LanguageId Language,
    string EntryOrMainFile,
    OutputKind OutputKind,
    string OutputDirectory,
    IReadOnlyDictionary<string, object?> Parameters,
    DateTimeOffset SavedAt);
