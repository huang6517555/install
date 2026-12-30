using System.Diagnostics;
using System.ComponentModel;
using System.Text.RegularExpressions;
using Packager.Core.Builders;

namespace Packager.Builders.Python;

public sealed class PythonEnvironmentChecker
{
    public async Task<EnvironmentCheck> CheckAsync(string executable = "python", CancellationToken cancellationToken = default)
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
            if (process is null) return new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYTHON_NOT_FOUND", "未检测到 Python。", "请安装 Python 3.8–3.15。") });
            var output = (await process.StandardOutput.ReadToEndAsync(cancellationToken) + await process.StandardError.ReadToEndAsync(cancellationToken)).Trim();
            await process.WaitForExitAsync(cancellationToken);
            var match = Regex.Match(output, @"Python\s+(\d+)\.(\d+)");
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out var major) || !int.TryParse(match.Groups[2].Value, out var minor))
                return new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYTHON_VERSION_UNKNOWN", $"无法解析 Python 版本：{output}") });
            if (major != 3 || minor < 8 || minor > 15)
                return new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYTHON_VERSION_UNSUPPORTED", $"Python 版本 {major}.{minor} 不在 3.8–3.15 范围内。") });
            return EnvironmentCheck.Ready();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new EnvironmentCheck(false, new[] { new EnvironmentIssue("PYTHON_NOT_FOUND", "未检测到 Python。", "请安装 Python 3.8–3.15。") });
        }
    }
}
