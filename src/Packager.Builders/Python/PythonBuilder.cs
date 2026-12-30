using Packager.Builders.Common;
using Packager.Core.Builders;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.Python;

public sealed class PythonBuilder : IBuilder
{
    private readonly PythonEnvironmentChecker _environmentChecker = new();
    private readonly PythonRiskScanner _riskScanner = new();
    private readonly PyInstallerCommandBuilder _commandBuilder = new();
    private readonly ExternalProcessRunner _runner = new();

    public string LanguageId => "python";

    public async Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken)
    {
        var executable = Get(plan, "pythonExecutable", "python");
        var result = await _environmentChecker.CheckAsync(executable, cancellationToken);
        if (!result.IsReady) return result;
        try
        {
            var check = await _runner.RunAsync(executable, new[] { "-m", "PyInstaller", "--version" }, plan.Project.ProjectRoot, null, "environment", cancellationToken);
            return check.ExitCode == 0
                ? EnvironmentCheck.Ready()
                : new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYINSTALLER_NOT_FOUND", "未检测到 PyInstaller。", "请执行 python -m pip install pyinstaller。") });
        }
        catch
        {
            return new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYINSTALLER_NOT_FOUND", "未检测到 PyInstaller。", "请执行 python -m pip install pyinstaller。") });
        }
    }

    public async Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var environment = await CheckEnvironmentAsync(plan, cancellationToken);
        if (!environment.IsReady) throw new InvalidOperationException(string.Join(Environment.NewLine, environment.Issues.Select(issue => issue.Message)));
        var staging = StagingLayout.Recreate(plan.OutputDirectory, plan.OutputKind);
        var risk = _riskScanner.Scan(plan.Project.ProjectRoot);
        foreach (var diagnostic in risk.Diagnostics)
            BuildOutputForwarder.Emit(progress, "language-build", diagnostic.Message, 30);

        var command = _commandBuilder.Create(plan, staging);
        BuildOutputForwarder.Emit(progress, "language-build", $"执行：{command.FileName} -m PyInstaller", 30);
        var result = await _runner.RunAsync(command.FileName, command.Arguments, command.WorkingDirectory, progress, "language-build", cancellationToken);
        if (result.ExitCode != 0)
        {
            var diagnostics = await DiagnoseAsync(string.Join(Environment.NewLine, result.Output), cancellationToken);
            throw new BuildFailedException("PyInstaller 构建失败。", diagnostics);
        }

        var artifactName = Get(plan, "artifactName", Path.GetFileNameWithoutExtension(plan.Project.EntryOrMainFile));
        var exe = FindBuiltExecutable(staging, artifactName);
        if (exe is null) throw new InvalidOperationException("PyInstaller 未生成 EXE 产物。");
        if (!Path.GetFullPath(exe).Equals(Path.Combine(staging, $"{artifactName}.exe"), StringComparison.OrdinalIgnoreCase))
        {
            var target = Path.Combine(staging, $"{artifactName}.exe");
            File.Copy(exe, target, true);
            exe = target;
        }
        return new StagingResult(staging, plan.OutputKind, new[] { exe }, risk.Diagnostics);
    }

    public Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default)
    {
        var diagnostics = new List<Diagnostic>();
        if (rawLog.Contains("ModuleNotFoundError", StringComparison.OrdinalIgnoreCase))
            diagnostics.Add(new Diagnostic("PY_MODULE_NOT_FOUND", "PyInstaller 未包含动态导入模块。", "增加 --hidden-import 或降级 ZIP。", rawLog));
        if (rawLog.Contains("freeze_support", StringComparison.OrdinalIgnoreCase))
            diagnostics.Add(new Diagnostic("PY_FREEZE_SUPPORT", "multiprocessing 缺少 freeze_support()。", "在入口添加 multiprocessing.freeze_support()。", rawLog));
        if (diagnostics.Count == 0) diagnostics.Add(new Diagnostic("PY_BUILD_FAILED", "Python 构建失败。", "查看原始输出并检查依赖、入口和数据文件。", rawLog));
        return Task.FromResult<IReadOnlyList<Diagnostic>>(diagnostics);
    }

    private static string? FindBuiltExecutable(string staging, string artifactName)
    {
        var root = Path.Combine(staging, $"{artifactName}.exe");
        if (File.Exists(root)) return root;
        return Directory.EnumerateFiles(staging, $"{artifactName}.exe", SearchOption.AllDirectories).FirstOrDefault();
    }

    private static string Get(BuildPlan plan, string key, string fallback) =>
        plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
}

