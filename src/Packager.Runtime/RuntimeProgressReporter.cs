using Packager.Core.Models;

namespace Packager.Runtime;

public sealed class RuntimeProgressReporter
{
    private int _lastProgress;
    private readonly IProgress<BuildEvent>? _progress;

    public RuntimeProgressReporter(IProgress<BuildEvent>? progress)
    {
        _progress = progress;
    }

    public void Report(string stage, string message, int progress, string? raw = null)
    {
        var next = Math.Max(_lastProgress, Math.Clamp(progress, 0, 100));
        _lastProgress = next;
        _progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, stage, "info", message, raw ?? message, next));
    }
}
