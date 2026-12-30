using System.Diagnostics;
using System.Text.Json;
using Packager.Builders.Common;
using Packager.Core.Builders;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.JavaScript;

public sealed class JavaScriptBuilder : IBuilder
{
    private readonly NodeEnvironmentChecker _environment = new();
    private readonly JavaScriptRiskScanner _riskScanner = new();
    private readonly SeaCapabilityDetector _seaDetector = new();
    private readonly EsbuildBundler _bundler = new();
    private readonly SeaBuilder _seaBuilder = new();
    private readonly ExternalProcessRunner _runner = new();

    public string LanguageId => "js";

    public async Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken)
    {
        var node = await _environment.CheckAsync(Get(plan, "nodeExecutable", "node"), cancellationToken);
        if (!node.Check.IsReady) return node.Check;
        var npm = ResolveExecutable(Get(plan, "npmExecutable", "npm.cmd"));
        return npm is null
            ? new EnvironmentCheck(false, new[] { new EnvironmentIssue("NPM_NOT_FOUND", "未检测到 npm。", "请安装 Node.js 24+ 并确认 npm 在 PATH 中。") })
            : EnvironmentCheck.Ready();
    }

    public async Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var nodeExecutable = Get(plan, "nodeExecutable", "node");
        var environment = await _environment.CheckAsync(nodeExecutable, cancellationToken);
        if (!environment.Check.IsReady || environment.Version is null)
            throw new InvalidOperationException(string.Join(Environment.NewLine, environment.Check.Issues.Select(issue => issue.Message)));

        var risk = _riskScanner.Scan(plan.Project.ProjectRoot);
        var capability = _seaDetector.Detect(environment.Version, risk);
        var requested = plan.OutputKind;
        var effective = requested;
        var downgraded = false;
        if (requested == OutputKind.PortableExe && !capability.Supported)
        {
            effective = OutputKind.MultiFileZip;
            downgraded = true;
            BuildOutputForwarder.Emit(progress, "language-build", $"SEA 不可用，自动降级为 ZIP（多文件 EXE）：{capability.Reason}", 30);
        }

        var staging = StagingLayout.Recreate(plan.OutputDirectory, effective);
        await PrepareDependenciesAsync(plan, progress, cancellationToken);
        var bundle = Path.Combine(staging, "bundle.cjs");
        var entry = ResolveEntry(plan);
        var bundleCommand = _bundler.Create(plan.Project.ProjectRoot, entry, bundle, plan.Parameters);
        var bundleResult = await _runner.RunAsync(ResolveExecutable(bundleCommand.FileName) ?? bundleCommand.FileName, bundleCommand.Arguments, bundleCommand.WorkingDirectory, progress, "language-build", cancellationToken);
        if (bundleResult.ExitCode != 0) throw new BuildFailedException("esbuild 打包失败。", await DiagnoseAsync(string.Join(Environment.NewLine, bundleResult.Output), cancellationToken));

        var artifactName = Get(plan, "artifactName", Path.GetFileNameWithoutExtension(entry));
        var artifact = Path.Combine(staging, $"{artifactName}.exe");
        if (requested == OutputKind.PortableExe && capability.Supported)
        {
            SeaConfigWriter.Write(Path.Combine(staging, "sea-config.json"), bundle, artifact, Array.Empty<string>());
            var seaConfig = Path.Combine(staging, "sea-config.json");
            if (capability.UsesBuildSea)
            {
                var build = _seaBuilder.CreateBuildSea(nodeExecutable, seaConfig, staging);
                var result = await _runner.RunAsync(build.FileName, build.Arguments, build.WorkingDirectory, progress, "language-build", cancellationToken);
                if (result.ExitCode != 0 || !File.Exists(artifact))
                    return await FallbackAsync(plan, staging, artifactName, risk, "Node --build-sea 执行失败。", progress, cancellationToken);
            }
            else
            {
                var blob = Path.Combine(staging, "sea-prep.blob");
                SeaConfigWriter.Write(seaConfig, bundle, blob, Array.Empty<string>());
                var blobCommand = _seaBuilder.CreateLegacyBlob(nodeExecutable, seaConfig, staging);
                var blobResult = await _runner.RunAsync(blobCommand.FileName, blobCommand.Arguments, blobCommand.WorkingDirectory, progress, "language-build", cancellationToken);
                if (blobResult.ExitCode != 0 || !File.Exists(blob))
                    return await FallbackAsync(plan, staging, artifactName, risk, "旧版 SEA blob 生成失败。", progress, cancellationToken);
                var nodePath = ResolveExecutable(nodeExecutable);
                var postject = ResolveExecutable(Get(plan, "postjectExecutable", "postject.cmd"));
                if (nodePath is null || postject is null)
                    return await FallbackAsync(plan, staging, artifactName, risk, "postject 或 node.exe 未找到。", progress, cancellationToken);
                File.Copy(nodePath, artifact, true);
                var postjectCommand = _seaBuilder.CreatePostject(postject, artifact, blob, staging);
                var postjectResult = await _runner.RunAsync(postjectCommand.FileName, postjectCommand.Arguments, postjectCommand.WorkingDirectory, progress, "language-build", cancellationToken);
                if (postjectResult.ExitCode != 0)
                    return await FallbackAsync(plan, staging, artifactName, risk, "postject 注入失败。", progress, cancellationToken);
            }
            return new StagingResult(staging, OutputKind.PortableExe, new[] { artifact }, risk.Diagnostics, false, requested);
        }

        var nodePathForZip = ResolveExecutable(nodeExecutable);
        if (nodePathForZip is not null) File.Copy(nodePathForZip, artifact, true);
        else File.WriteAllText(Path.Combine(staging, "README.txt"), "未找到 node.exe；待 Windows 工具链验收。");
        return new StagingResult(staging, effective, new[] { artifact, bundle }, risk.Diagnostics, downgraded, requested);
    }

    public Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default)
    {
        var diagnostics = new List<Diagnostic>();
        if (rawLog.Contains(".node", StringComparison.OrdinalIgnoreCase)) diagnostics.Add(new Diagnostic("JS_NATIVE_ADDON", "SEA 不支持原生 addon。", "改用 ZIP/HTTP 服务。", rawLog));
        if (rawLog.Contains("postject", StringComparison.OrdinalIgnoreCase)) diagnostics.Add(new Diagnostic("JS_POSTJECT_FAILED", "postject 注入失败。", "检查 Node 版本、postject 和 SEA 配置。", rawLog));
        if (diagnostics.Count == 0) diagnostics.Add(new Diagnostic("JS_BUILD_FAILED", "JavaScript/TypeScript 构建失败。", "检查 npm 依赖和 Web/Node 入口。", rawLog));
        return Task.FromResult<IReadOnlyList<Diagnostic>>(diagnostics);
    }

    private async Task PrepareDependenciesAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var npm = ResolveExecutable(Get(plan, "npmExecutable", "npm.cmd")) ?? Get(plan, "npmExecutable", "npm.cmd");
        var packageLock = File.Exists(Path.Combine(plan.Project.ProjectRoot, "package-lock.json"));
        var command = packageLock ? "ci" : "install";
        BuildOutputForwarder.Emit(progress, "dependency-prepare", $"npm {command}", 15);
        var result = await _runner.RunAsync(npm, new[] { command }, plan.Project.ProjectRoot, progress, "dependency-prepare", cancellationToken);
        if (result.ExitCode != 0) throw new BuildFailedException("npm 依赖准备失败。", await DiagnoseAsync(string.Join(Environment.NewLine, result.Output), cancellationToken));
    }

    private async Task<StagingResult> FallbackAsync(BuildPlan plan, string staging, string artifactName, JavaScriptRiskReport risk, string reason, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        BuildOutputForwarder.Emit(progress, "language-build", $"自动降级为 ZIP（多文件 EXE）：{reason}", 30);
        var artifact = Path.Combine(staging, $"{artifactName}.exe");
        var node = ResolveExecutable(Get(plan, "nodeExecutable", "node"));
        if (node is not null) File.Copy(node, artifact, true);
        return await Task.FromResult(new StagingResult(staging, OutputKind.MultiFileZip, new[] { artifact, Path.Combine(staging, "bundle.cjs") }, risk.Diagnostics.Append(new Diagnostic("JS_SEA_DOWNGRADED", reason, "使用 ZIP（多文件 EXE）或 HTTP 服务。")).ToArray(), true, OutputKind.PortableExe));
    }

    private static string ResolveEntry(BuildPlan plan)
    {
        if (!plan.Project.EntryOrMainFile.Equals("package.json", StringComparison.OrdinalIgnoreCase)) return plan.Project.EntryOrMainFile;
        var package = Path.Combine(plan.Project.ProjectRoot, "package.json");
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(package));
            if (document.RootElement.TryGetProperty("main", out var main)) return main.GetString() ?? "index.js";
        }
        catch { }
        return "index.js";
    }

    private static string? ResolveExecutable(string executable)
    {
        if (Path.IsPathRooted(executable) && File.Exists(executable)) return executable;
        try
        {
            using var process = Process.Start(new ProcessStartInfo { FileName = "where.exe", ArgumentList = { executable }, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            if (process is null) return null;
            var path = process.StandardOutput.ReadLine();
            process.WaitForExit(2000);
            return path is not null && File.Exists(path.Trim()) ? path.Trim() : null;
        }
        catch { return null; }
    }

    private static string Get(BuildPlan plan, string key, string fallback) => plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
}
