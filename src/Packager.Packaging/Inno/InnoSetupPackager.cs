using Packager.Core.Builders;
using Packager.Core.Validation;
using Packager.Core.Models;
using System.Runtime.Versioning;

namespace Packager.Packaging.Inno;

public sealed record InnoSetupBuildResult(
    bool Succeeded,
    string? IssPath,
    string? SetupPath,
    string? StagingDirectory,
    IReadOnlyList<string> Diagnostics);

[SupportedOSPlatform("windows")]
public sealed class InnoSetupPackager
{
    private readonly InnoSetupDetector _detector = new();
    private readonly InnoStagingAssembler _assembler = new();
    private readonly InnoScriptGenerator _scriptGenerator = new();
    private readonly InnoCompiler _compiler = new();

    public async Task<InnoSetupBuildResult> BuildAsync(InnoBuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var sourceKind = InnoSourceValidator.ValidateOrThrow(plan.SourceKind);
        var info = _detector.Detect();
        if (!info.IsInstalled)
            return new InnoSetupBuildResult(false, null, null, null, new[] { info.InstallGuide ?? "未检测到 ISCC.exe。" });

        progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, "environment-check", "info", "已检测到 ISCC.exe。", info.IsccPath, 10));
        var assembled = _assembler.Assemble(plan.SourceStagingDirectory, plan.OutputDirectory);
        progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, "runtime-package", "info", "已复制来源 staging 到 staging-innosetup。", assembled, 85));
        var iss = _scriptGenerator.Generate(plan with { SourceKind = sourceKind }, assembled);
        progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, "delivery-package", "info", "已生成 Inno Setup .iss。", iss, 90));
        var compiled = await _compiler.CompileAsync(info, iss, plan.OutputDirectory, progress, cancellationToken);
        progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, "artifact-validation", compiled.Succeeded ? "info" : "error", compiled.Succeeded ? "setup.exe 已生成。" : "ISCC.exe 编译失败。", null, 100));
        return new InnoSetupBuildResult(compiled.Succeeded, iss, compiled.SetupPath, assembled, compiled.Succeeded ? Array.Empty<string>() : compiled.Output);
    }
}
