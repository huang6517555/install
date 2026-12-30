using Packager.Core.Builders;
using Packager.Packaging.Inno;

namespace Packager.Packaging.Tests;

public sealed class RealInnoToolchainSmokeTests
{
    [Fact]
    public async Task InnoSetup_CompilesRealSetup_WhenIsccIsInstalled()
    {
        var info = new InnoSetupDetector().Detect();
        if (!info.IsInstalled) return;

        var root = Path.Combine(Path.GetTempPath(), $"Packager M3 Inno smoke {Guid.NewGuid():N}");
        var source = Path.Combine(root, "staging-normal");
        var output = Path.Combine(root, "output");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(output);
        File.WriteAllBytes(Path.Combine(source, "m3-inno.exe"), new byte[] { 0x4D, 0x5A, 0x90, 0x00 });
        try
        {
            var plan = new InnoBuildPlan(source, output, "m3-inno", "普通 EXE staging", new Dictionary<string, object?>
            {
                ["appName"] = "M3 Inno Smoke",
                ["appVersion"] = "1.0.0",
                ["desktopIcon"] = false,
                ["startMenuIcon"] = false
            });
            var result = await new InnoSetupPackager().BuildAsync(plan, null, CancellationToken.None);
            Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
            Assert.NotNull(result.SetupPath);
            Assert.True(File.Exists(result.SetupPath));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
