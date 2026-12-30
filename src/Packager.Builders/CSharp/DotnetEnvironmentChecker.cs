using System.Diagnostics;
using System.Text.RegularExpressions;
using Packager.Core.Builders;

namespace Packager.Builders.CSharp;

public sealed class DotnetEnvironmentChecker
{
    public async Task<EnvironmentCheck> CheckAsync(string dotnet = "dotnet", CancellationToken cancellationToken = default)
    {
        try
        {
            var info = new ProcessStartInfo { FileName = dotnet, ArgumentList = { "--list-sdks" }, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            using var process = Process.Start(info);
            if (process is null) return Missing();
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return process.ExitCode == 0 && Regex.IsMatch(output, @"\d+\.\d+\.\d+") ? EnvironmentCheck.Ready() : Missing();
        }
        catch { return Missing(); }
    }

    private static EnvironmentCheck Missing() => new(false, new[] { new EnvironmentIssue("DOTNET_NOT_FOUND", "未检测到 .NET SDK。", "请安装目标 .NET SDK。") });
}
