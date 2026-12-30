namespace Packager.Core.Models;

public sealed record DetectionEvidence(
    string Signal,
    decimal Weight,
    bool IsHighWeight,
    string SourcePath,
    string Detail);
