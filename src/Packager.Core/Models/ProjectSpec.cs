namespace Packager.Core.Models;

public sealed record ProjectSpec(
    string ProjectRoot,
    LanguageId Language,
    string EntryOrMainFile,
    int? SuggestedPort,
    string? StaticDirectory,
    string? Framework,
    decimal Confidence,
    IReadOnlyList<DetectionEvidence> Evidence);
