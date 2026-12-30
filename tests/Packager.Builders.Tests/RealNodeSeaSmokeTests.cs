using System.Diagnostics;
using System.Text.Json;

namespace Packager.Builders.Tests;

public sealed class RealNodeSeaSmokeTests
{
    [Fact]
    public async Task Node255BuildSea_ProducesRealExecutable_WhenNodeToolchainIsAvailable()
    {
        var node = Resolve("node.exe");
        if (node is null) return;
        var version = await RunAsync(node, "--version");
        if (!Version.TryParse(version.Output.Trim().TrimStart('v'), out var parsed) || parsed < new Version(25, 5, 0)) return;

        var root = Path.Combine(Path.GetTempPath(), $"Packager M2 Node SEA {Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var main = Path.Combine(root, "app.js");
            var output = Path.Combine(root, "app.exe");
            var config = Path.Combine(root, "sea-config.json");
            File.WriteAllText(main, "console.log('packager-m2-sea');");
            File.WriteAllText(config, JsonSerializer.Serialize(new
            {
                main,
                output,
                disableExperimentalSEAWarning = true,
                useCodeCache = true,
                useSnapshot = false,
                assets = new Dictionary<string, string>()
            }));
            var result = await RunAsync(node, "--build-sea", config);
            Assert.True(result.ExitCode == 0, result.Output);
            Assert.True(File.Exists(output), result.Output);
            Assert.True(new FileInfo(output).Length > 100_000);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(string fileName, params string[] arguments)
    {
        var info = new ProcessStartInfo { FileName = fileName, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("无法启动 Node。");
        var output = await process.StandardOutput.ReadToEndAsync() + await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, output);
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
