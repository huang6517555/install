using Packager.Builders.Android;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class M5AndroidBuilderTests
{
    [Fact]
    public void AndroidProgress_UsesDedicatedMonotonicRanges()
    {
        var values = new List<(string Stage, int Progress)>();
        var mapper = new AndroidProgressMapper(new InlineProgress(item => values.Add((item.Stage, item.Progress))));
        mapper.Report("runtime-package", "cap sync", 40);
        mapper.Report("language-build", "gradle", 85);
        mapper.Report("delivery-package", "sign", 95);
        mapper.Report("artifact-validation", "done", 100);
        Assert.Equal(new[] { 40, 85, 95, 100 }, values.Select(item => item.Progress));
        Assert.Equal("runtime-package", values[0].Stage);
    }

    [Fact]
    public void SigningDisplayCommandIsRedacted()
    {
        var command = AndroidSigningRunner.RedactedCommand("app.apk", "release.jks", "alias");
        Assert.Contains("--ks-pass file:***", command);
        Assert.DoesNotContain("secret", command);
    }

    private sealed class InlineProgress(Action<BuildEvent> callback) : IProgress<BuildEvent>
    {
        public void Report(BuildEvent value) => callback(value);
    }
}
