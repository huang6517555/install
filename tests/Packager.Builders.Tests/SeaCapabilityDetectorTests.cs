using Packager.Builders.JavaScript;

namespace Packager.Builders.Tests;

public sealed class SeaCapabilityDetectorTests
{
    [Fact]
    public void Node255OrNewer_UsesBuildSea()
    {
        var result = new SeaCapabilityDetector().Detect(new NodeVersion(26, 13, 1), EmptyRisk());
        Assert.True(result.Supported);
        Assert.True(result.UsesBuildSea);
    }

    [Fact]
    public void OlderSupportedNode_UsesPostjectPath()
    {
        var result = new SeaCapabilityDetector().Detect(new NodeVersion(20, 18, 0), EmptyRisk());
        Assert.True(result.Supported);
        Assert.False(result.UsesBuildSea);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void UnsafeProject_IsRejectedForSea(bool addon, bool dynamicRequire, bool resource)
    {
        var risk = new JavaScriptRiskReport(Array.Empty<Packager.Core.Builders.Diagnostic>(), addon, dynamicRequire, resource);
        var result = new SeaCapabilityDetector().Detect(new NodeVersion(26, 13, 1), risk);
        Assert.False(result.Supported);
    }

    private static JavaScriptRiskReport EmptyRisk() => new(Array.Empty<Packager.Core.Builders.Diagnostic>(), false, false, false);
}
