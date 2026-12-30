using Packager.Core.Models;

namespace Packager.Builders.Common;

public static class BuildOutputForwarder
{
    public static void Emit(IProgress<BuildEvent>? progress, string stage, string message, int percent, string? raw = null)
    {
        progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, stage, "info", message, raw ?? message, Math.Clamp(percent, 0, 100)));
    }
}
