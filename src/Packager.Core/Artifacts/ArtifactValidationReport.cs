namespace Packager.Core.Artifacts;

public sealed record ArtifactValidationReport(bool IsValid, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, ArtifactInspection? Inspection = null);
