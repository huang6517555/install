using Packager.Core.Models;

namespace Packager.Detector;

public enum EntryResolution
{
    Unknown,
    Unique,
    Multiple
}

public sealed record ConfidenceResult(
    decimal Raw,
    decimal Adjusted,
    decimal Score,
    bool WeakSignalsOnly,
    decimal EntryAdjust);

public static class ConfidenceAggregator
{
    public static ConfidenceResult Calculate(
        IEnumerable<DetectionEvidence> evidence,
        EntryResolution entryResolution)
    {
        var evidenceList = evidence.ToArray();
        var raw = Math.Min(1.0m, evidenceList.Sum(item => item.Weight));
        var entryAdjust = entryResolution switch
        {
            EntryResolution.Unique => 0.1m,
            EntryResolution.Multiple => -0.1m,
            _ => 0.0m
        };
        var adjusted = raw + entryAdjust;
        var score = Math.Clamp(adjusted, 0.0m, 1.0m);
        var weakSignalsOnly = evidenceList.Length > 0 && evidenceList.All(item => !item.IsHighWeight);
        if (weakSignalsOnly)
        {
            score = Math.Min(score, 0.55m);
        }

        return new ConfidenceResult(raw, adjusted, score, weakSignalsOnly, entryAdjust);
    }
}
