using System.Diagnostics;
using Packager.Builders.Python;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.Tests;

public sealed class RealPythonToolchainSmokeTests
{
    [Fact]
    public async Task PythonPyInstaller_ProducesRealPortableExe_WhenToolchainIsAvailable()
    {
        if (!CanRun("python", "--version") || !CanRun("python", "-m", "PyInstaller", "--version"))
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), $"Packager M2 Python {Guid.NewGuid():N}");
        var project = Path.Combine(root, "project");
        var output = Path.Combine(root, "output");
        Directory.CreateDirectory(project);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(project, "app.py"), "print('packager-m2-python')");
        try
        {
            var plan = new BuildPlan(
                new ProjectSpec(project, LanguageId.Python, "app.py", null, null, null, 1.0m, Array.Empty<DetectionEvidence>()),
                OutputKind.PortableExe,
                new Dictionary<string, object?> { ["artifactName"] = "m2-python-smoke" },
                output);
            var result = await new PythonBuilder().BuildAsync(plan, null, CancellationToken.None);
            Assert.False(result.WasDowngraded);
            var exe = new PortableExePackager().Package(result, output, "m2-python-smoke");
            Assert.True(File.Exists(exe));
            Assert.True(new FileInfo(exe).Length > 100_000);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static bool CanRun(string fileName, params string[] arguments)
    {
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);
            using var process = Process.Start(info);
            if (process is null) return false;
            process.WaitForExit(5000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
