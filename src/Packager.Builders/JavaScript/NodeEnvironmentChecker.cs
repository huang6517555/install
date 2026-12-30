using System.Diagnostics;
using System.ComponentModel;
using System.Text.RegularExpressions;
using Packager.Core.Builders;

namespace Packager.Builders.JavaScript;

public sealed record NodeVersion(int Major, int Minor, int Patch)
{
    public Version AsVersion => new(Major, Minor, Patch);
    public override string ToString() => $"{Major}.{Minor}.{Patch}";
}

public sealed class NodeEnvironmentChecker
{
    public async Task<(EnvironmentCheck Check, NodeVersion? Version)> CheckAsync(string executable = "node", CancellationToken cancellationToken = default)
    {
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = executable,
                ArgumentList = { "--version" },
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var process = Process.Start(info);
            if (process is null) return (Missing(), null);
            var output = (await process.StandardOutput.ReadToEndAsync(cancellationToken) + await process.StandardError.ReadToEndAsync(cancellationToken)).Trim();
            await process.WaitForExitAsync(cancellationToken);
            var match = Regex.Match(output, @"v?(\d+)\.(\d+)\.(\d+)");
            if (!match.Success) return (new EnvironmentCheck(false, new[] { new EnvironmentIssue("NODE_VERSION_UNKNOWN", $"无法解析 Node 版本：{output}") }), null);
            var version = new NodeVersion(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value));
            return (EnvironmentCheck.Ready(), version);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return (Missing(), null);
        }
    }

    private static EnvironmentCheck Missing() => new(false, new[] { new EnvironmentIssue("NODE_NOT_FOUND", "未检测到 Node.js。", "请安装 Node.js 24+。") });
}
