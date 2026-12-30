using Packager.Core.Models;

namespace Packager.Builders.Android;

public sealed class AndroidProgressMapper
{
    private int _last;
    private readonly IProgress<BuildEvent>? _progress;

    public AndroidProgressMapper(IProgress<BuildEvent>? progress) { _progress = progress; }

    public void Report(string stage, string message, int progress, string? raw = null)
    {
        var next = Math.Max(_last, Math.Clamp(progress, 0, 100));
        _last = next;
        _progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, stage, "info", message, raw ?? message, next));
    }
}
