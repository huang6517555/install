using Packager.Builders.Common;
using Packager.Core.Builders;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.C;

public sealed class CBuilder : IBuilder
{
    private readonly CEnvironmentChecker _environment = new();
    private readonly CProjectClassifier _classifier = new();
    private readonly DumpbinDependencyScanner _dependencies = new();
    private readonly ExternalProcessRunner _runner = new();

    public string LanguageId => "c";

    public Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken) => _environment.CheckAsync(cancellationToken);

    public async Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var check = await CheckEnvironmentAsync(plan, cancellationToken);
        if (!check.IsReady) throw new InvalidOperationException(string.Join(Environment.NewLine, check.Issues.Select(issue => issue.Message)));
        var staging = StagingLayout.Recreate(plan.OutputDirectory, plan.OutputKind);
        var kind = _classifier.Classify(plan.Project.ProjectRoot, plan.Project.EntryOrMainFile);
        var command = CreateCommand(plan, kind, staging);
        var result = await _runner.RunAsync(command.FileName, command.Arguments, command.WorkingDirectory, progress, "language-build", cancellationToken);
        if (result.ExitCode != 0) throw new BuildFailedException("C 构建失败。", await DiagnoseAsync(string.Join(Environment.NewLine, result.Output), cancellationToken));
        var exe = Directory.EnumerateFiles(staging, "*.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (exe is null) throw new InvalidOperationException("C 构建未生成 EXE。");
        var report = await _dependencies.ScanAsync(exe, staging, cancellationToken);
        var diagnostics = report.MissingDlls.Select(dll => new Diagnostic("C_MISSING_DLL", $"缺少外部 DLL：{dll}", "将 DLL 放入 staging/runtime 或改用 ZIP。" )).ToArray();
        return new StagingResult(staging, plan.OutputKind, new[] { exe }, diagnostics);
    }

    public Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default)
    {
        var list = new List<Diagnostic>();
        if (rawLog.Contains("cannot open file", StringComparison.OrdinalIgnoreCase) || rawLog.Contains("找不到", StringComparison.OrdinalIgnoreCase)) list.Add(new Diagnostic("C_LINKER_FILE", "C 链接阶段缺少文件或库。", "检查第三方库、头文件和库搜索路径。", rawLog));
        if (list.Count == 0) list.Add(new Diagnostic("C_BUILD_FAILED", "C 构建失败。", "检查 MSVC/CMake/Make 原始输出。", rawLog));
        return Task.FromResult<IReadOnlyList<Diagnostic>>(list);
    }

    private static BuildCommand CreateCommand(BuildPlan plan, CProjectKind kind, string staging)
    {
        var root = plan.Project.ProjectRoot;
        var entry = Path.Combine(root, plan.Project.EntryOrMainFile);
        return kind switch
        {
            CProjectKind.CMake => new BuildCommand("cmake", new[] { "--build", "build", "--config", "Release" }, root),
            CProjectKind.Make => new BuildCommand("make", Array.Empty<string>(), root),
            CProjectKind.MsBuild => new BuildCommand("msbuild", new[] { plan.Project.EntryOrMainFile, "/p:Configuration=Release", "/p:Platform=x64" }, root),
            _ => new BuildCommand(CEnvironmentChecker.Resolve("cl.exe") ?? "cl.exe", new[] { "/O2", "/MT", $"/Fe:{Path.Combine(staging, "app.exe")}", entry }, root)
        };
    }
}
