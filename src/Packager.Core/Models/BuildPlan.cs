namespace Packager.Core.Models;

public sealed record BuildPlan(
    ProjectSpec Project,
    OutputKind OutputKind,
    IReadOnlyDictionary<string, object?> Parameters,
    string OutputDirectory);
