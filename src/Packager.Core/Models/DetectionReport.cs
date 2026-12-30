namespace Packager.Core.Models;

public sealed record DetectionReport(
    string ProjectRoot,
    DetectionCandidate? Selected,
    IReadOnlyList<DetectionCandidate> Candidates,
    decimal OverallScore,
    bool RequiresManualConfirmation,
    string? ConfirmationReason);
