using Packager.Core.Models;
using Packager.Detector;

namespace Packager.Core.Tests;

public sealed class ConfidenceAggregatorTests
{
    [Fact]
    public void RawScore_IsCappedAtOneBeforeEntryAdjustment()
    {
        var result = ConfidenceAggregator.Calculate(
            new[]
            {
                Evidence("a", 0.5m, true),
                Evidence("b", 0.5m, true),
                Evidence("c", 0.3m, false)
            },
            EntryResolution.Unique);

        Assert.Equal(1.0m, result.Raw);
        Assert.Equal(1.1m, result.Adjusted);
        Assert.Equal(1.0m, result.Score);
    }

    [Fact]
    public void UniqueEntry_AddsPointOne()
    {
        var result = ConfidenceAggregator.Calculate(new[] { Evidence("signal", 0.5m, true) }, EntryResolution.Unique);
        Assert.Equal(0.6m, result.Score);
    }

    [Fact]
    public void MultipleEntries_SubtractPointOne()
    {
        var result = ConfidenceAggregator.Calculate(new[] { Evidence("signal", 0.5m, true) }, EntryResolution.Multiple);
        Assert.Equal(0.4m, result.Score);
    }

    [Fact]
    public void WeakSignalCap_IsAppliedAfterEntryAdjustment()
    {
        var result = ConfidenceAggregator.Calculate(
            new[] { Evidence("app.py", 0.2m, false), Evidence("index.js", 0.2m, false), Evidence("main.c", 0.2m, false) },
            EntryResolution.Multiple);

        Assert.Equal(0.6m, result.Raw);
        Assert.Equal(0.5m, result.Adjusted);
        Assert.Equal(0.5m, result.Score);
        Assert.True(result.WeakSignalsOnly);
    }

    private static DetectionEvidence Evidence(string name, decimal weight, bool high) =>
        new(name, weight, high, name, "test");
}
