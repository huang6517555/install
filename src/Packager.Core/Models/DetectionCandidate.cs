namespace Packager.Core.Models;

public sealed record DetectionCandidate(
    LanguageId Language,
    decimal Score,
    IReadOnlyList<DetectionEvidence> Evidence,
    IReadOnlyList<EntryCandidate> EntryCandidates,
    string? SelectedEntry,
    int? SuggestedPort,
    string? StaticDirectory,
    bool RequiresManualConfirmation);
