using System.Diagnostics;
using Packager.Builders.JavaScript;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class RealJavaScriptBuilderSmokeTests
{
    [Fact]
    public async Task JavaScriptBuilder_UsesNpmEsbuildAndSea_WhenToolchainIsAvailable()
    {
        var node = Resolve("node.exe");
        var npm = Resolve("npm.cmd");
        var npx = Resolve("npx.cmd");
        if (node is null || npm is null || npx is null) return;

        var root = Path.Combine(Path.GetTempPath(), $"Packager M2 JS Builder {Guid.NewGuid():N}");
        var project = Path.Combine(root, "project");
        var output = Path.Combine(root, "output");
        Directory.CreateDirectory(project);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(project, "package.json"), "{\"name\":\"m2-js-smoke\",\"version\":\"1.0.0\",\"main\":\"index.js\"}");
        File.WriteAllText(Path.Combine(project, "index.js"), "console.log('packager-m2-js');");
        try
        {
            var plan = new BuildPlan(
                new ProjectSpec(project, LanguageId.JavaScriptTypeScript, "package.json", null, null, null, 1.0m, Array.Empty<DetectionEvidence>()),
                OutputKind.PortableExe,
                new Dictionary<string, object?>
                {
                    ["artifactName"] = "m2-js-smoke",
                    ["nodeExecutable"] = node,
                    ["npmExecutable"] = npm,
                    ["npxExecutable"] = npx
                },
                output);
            var result = await new JavaScriptBuilder().BuildAsync(plan, null, CancellationToken.None);
            Assert.Equal(OutputKind.PortableExe, result.EffectiveOutputKind);
            Assert.False(result.WasDowngraded);
            Assert.Contains(result.Artifacts, path => File.Exists(path) && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static string? Resolve(string executable)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo { FileName = "where.exe", ArgumentList = { executable }, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            if (process is null) return null;
            var path = process.StandardOutput.ReadLine();
            process.WaitForExit(2000);
            return path?.Trim();
        }
        catch { return null; }
    }
}
