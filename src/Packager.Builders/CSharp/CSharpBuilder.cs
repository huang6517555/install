using Packager.Builders.Common;
using Packager.Core.Builders;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.CSharp;

public sealed class CSharpBuilder : IBuilder
{
    private readonly DotnetEnvironmentChecker _environment = new();
    private readonly CSharpProjectResolver _resolver = new();
    private readonly CSharpPublishCommandBuilder _commands = new();
    private readonly ExternalProcessRunner _runner = new();

    public string LanguageId => "csharp";

    public Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken) =>
        _environment.CheckAsync(Get(plan, "dotnetExecutable", "dotnet"), cancellationToken);

    public async Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var check = await CheckEnvironmentAsync(plan, cancellationToken);
        if (!check.IsReady) throw new InvalidOperationException(string.Join(Environment.NewLine, check.Issues.Select(issue => issue.Message)));
        var staging = StagingLayout.Recreate(plan.OutputDirectory, plan.OutputKind);
        var project = _resolver.Resolve(plan.Project.ProjectRoot, plan.Project.EntryOrMainFile);
        var command = _commands.Create(plan, project, staging);
        var result = await _runner.RunAsync(command.FileName, command.Arguments, command.WorkingDirectory, progress, "language-build", cancellationToken);
        if (result.ExitCode != 0) throw new BuildFailedException("C# 发布失败。", await DiagnoseAsync(string.Join(Environment.NewLine, result.Output), cancellationToken));
        var exe = Directory.EnumerateFiles(staging, "*.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (exe is null) throw new InvalidOperationException("C# 发布未生成 EXE。");
        var rootExe = Path.Combine(staging, Get(plan, "artifactName", Path.GetFileNameWithoutExtension(project)) + ".exe");
        if (!Path.GetFullPath(exe).Equals(Path.GetFullPath(rootExe), StringComparison.OrdinalIgnoreCase)) File.Copy(exe, rootExe, true);
        return new StagingResult(staging, plan.OutputKind, new[] { rootExe }, Array.Empty<Diagnostic>());
    }

    public Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default)
    {
        var list = new List<Diagnostic>();
        if (rawLog.Contains("NETSDK", StringComparison.OrdinalIgnoreCase)) list.Add(new Diagnostic("CSHARP_SDK", "C# SDK 或目标框架不匹配。", "安装目标 SDK 或检查 global.json。", rawLog));
        if (list.Count == 0) list.Add(new Diagnostic("CSHARP_BUILD_FAILED", "C# 发布失败。", "检查 dotnet publish 原始输出。", rawLog));
        return Task.FromResult<IReadOnlyList<Diagnostic>>(list);
    }

    private static string Get(BuildPlan plan, string key, string fallback) => plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
}
