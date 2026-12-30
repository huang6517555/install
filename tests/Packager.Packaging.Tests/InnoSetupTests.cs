using Packager.Core.Builders;
using Packager.Packaging.Inno;

namespace Packager.Packaging.Tests;

public sealed class InnoSetupTests
{
    [Fact]
    public void IsccDetection_ReturnsEitherInstalledInfoOrInstallGuide()
    {
        var info = new InnoSetupDetector().Detect();
        if (info.IsInstalled)
        {
            Assert.NotNull(info.IsccPath);
            Assert.True(File.Exists(info.IsccPath));
        }
        else
        {
            Assert.Contains("Inno Setup", info.InstallGuide);
        }
    }

    [Fact]
    public void InnoSourceKind_RejectsApk()
    {
        Assert.True(Packager.Core.Validation.InnoSourceValidator.IsValid("HTTP 服务 staging"));
        Assert.True(Packager.Core.Validation.InnoSourceValidator.IsValid("普通 EXE staging"));
        Assert.False(Packager.Core.Validation.InnoSourceValidator.IsValid("APK staging"));
        Assert.Throws<InvalidOperationException>(() => Packager.Core.Validation.InnoSourceValidator.ValidateOrThrow("APK staging"));
    }

    [Fact]
    public void StagingAssembler_CopiesSourceIntoDedicatedInnoDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), $"Packager M3 Inno {Guid.NewGuid():N}");
        var source = Path.Combine(root, "staging-httpservice");
        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "启动.bat"), "start");
        File.WriteAllText(Path.Combine(source, "runtime.json"), "{}");
        try
        {
            var assembled = new InnoStagingAssembler().Assemble(source, root);
            Assert.EndsWith("staging-innosetup", assembled, StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(Path.Combine(assembled, "启动.bat")));
            Assert.True(File.Exists(Path.Combine(assembled, "runtime.json")));
            Assert.NotEqual(Path.GetFullPath(source), Path.GetFullPath(assembled));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void ScriptGenerator_UsesSingleFilesSourceAndHttpShortcut()
    {
        var root = Path.Combine(Path.GetTempPath(), $"Packager M3 iss {Guid.NewGuid():N}");
        var staging = Path.Combine(root, "staging-innosetup");
        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "launcher.exe"), "exe");
        File.WriteAllText(Path.Combine(staging, "启动.bat"), "bat");
        try
        {
            var plan = new InnoBuildPlan(staging, root, "demo", "HTTP 服务 staging", new Dictionary<string, object?> { ["appName"] = "Demo", ["desktopIcon"] = true });
            var iss = new InnoScriptGenerator().Generate(plan, staging);
            var text = File.ReadAllText(iss);
            Assert.Contains("[Files]", text);
            Assert.Contains("StagingDir", text);
            Assert.Contains("启动.bat", text);
            Assert.Contains("{autodesktop}", text);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void InnoProgress_IsMappedToSingleMonotonicSequence()
    {
        var values = new List<int>();
        var progress = new InlineProgress(item => values.Add(item.Progress));
        progress.Report(new Packager.Core.Models.BuildEvent(DateTimeOffset.UtcNow, "language-build", "info", "source", null, 70));
        progress.Report(new Packager.Core.Models.BuildEvent(DateTimeOffset.UtcNow, "delivery-package", "info", "iss", null, 95));
        progress.Report(new Packager.Core.Models.BuildEvent(DateTimeOffset.UtcNow, "artifact-validation", "info", "done", null, 100));
        Assert.Equal(new[] { 70, 95, 100 }, values);
    }

    private sealed class InlineProgress(Action<Packager.Core.Models.BuildEvent> callback) : IProgress<Packager.Core.Models.BuildEvent>
    {
        public void Report(Packager.Core.Models.BuildEvent value) => callback(value);
    }
}
