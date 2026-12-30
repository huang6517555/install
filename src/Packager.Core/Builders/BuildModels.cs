using Packager.Core.Models;

namespace Packager.Core.Builders;

public sealed record EnvironmentIssue(string Code, string Message, string? InstallGuide = null);

public sealed record EnvironmentCheck(bool IsReady, IReadOnlyList<EnvironmentIssue> Issues)
{
    public static EnvironmentCheck Ready() => new(true, Array.Empty<EnvironmentIssue>());
}

public sealed record Diagnostic(string Code, string Message, string Suggestion, string? Raw = null);

public sealed record StagingResult(
    string StagingDirectory,
    OutputKind EffectiveOutputKind,
    IReadOnlyList<string> Artifacts,
    IReadOnlyList<Diagnostic> Diagnostics,
    bool WasDowngraded = false,
    OutputKind? RequestedOutputKind = null);

public interface IBuilder
{
    string LanguageId { get; }
    Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken);
    Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken);
    Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default);
}

public sealed record BuildCommand(string FileName, IReadOnlyList<string> Arguments, string WorkingDirectory);

public sealed class BuildFailedException(string message, IReadOnlyList<Diagnostic> diagnostics) : Exception(message)
{
    public IReadOnlyList<Diagnostic> Diagnostics { get; } = diagnostics;
}
