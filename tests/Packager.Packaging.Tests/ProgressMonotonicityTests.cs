using Packager.Core.Models;
using Packager.Runtime;

namespace Packager.Packaging.Tests;

public sealed class ProgressMonotonicityTests
{
    [Fact]
    public void ProgressNeverFallsBack()
    {
        var values = new List<int>();
        var reporter = new RuntimeProgressReporter(new InlineProgress(item => values.Add(item.Progress)));
        reporter.Report("build", "first", 45);
        reporter.Report("build", "tool output", 30);
        reporter.Report("package", "done", 100);
        Assert.Equal(new[] { 45, 45, 100 }, values);
    }

    private sealed class InlineProgress(Action<BuildEvent> callback) : IProgress<BuildEvent>
    {
        public void Report(BuildEvent value) => callback(value);
    }
}
