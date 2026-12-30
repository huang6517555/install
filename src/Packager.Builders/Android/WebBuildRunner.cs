using Packager.Builders.Common;
using Packager.Core.Builders;
using Packager.Core.Models;

namespace Packager.Builders.Android;

public sealed class WebBuildRunner
{
    private readonly ExternalProcessRunner _runner = new();

    public async Task RunAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        if (plan.Project.Language != LanguageId.JavaScriptTypeScript) return;
        var command = plan.Parameters.TryGetValue("webBuildCommand", out var value) ? value?.ToString() : "npm run build";
        var parts = command?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? new[] { "npm", "run", "build" };
        var file = parts[0].Equals("npm", StringComparison.OrdinalIgnoreCase) ? "npm.cmd" : parts[0];
        var result = await _runner.RunAsync(file, parts.Skip(1).ToArray(), plan.Project.ProjectRoot, progress, "web-build", cancellationToken);
        if (result.ExitCode != 0) throw new BuildFailedException("JS/TS Web 构建失败。", new[] { new Diagnostic("WEB_BUILD_FAILED", "Web 产物构建失败。", "检查 webBuildCommand 和 npm 原始输出。", string.Join(Environment.NewLine, result.Output)) });
    }
}
