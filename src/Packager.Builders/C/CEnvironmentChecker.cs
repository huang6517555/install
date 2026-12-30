using System.Diagnostics;
using Packager.Core.Builders;

namespace Packager.Builders.C;

public sealed class CEnvironmentChecker
{
    public async Task<EnvironmentCheck> CheckAsync(CancellationToken cancellationToken = default)
    {
        var tools = new[] { "cl.exe", "gcc.exe", "cmake.exe", "make.exe" };
        var found = new List<string>();
        foreach (var tool in tools)
        {
            if (Resolve(tool) is not null) found.Add(tool);
        }
        if (found.Count == 0) return new EnvironmentCheck(false, new[] { new EnvironmentIssue("C_TOOLCHAIN_NOT_FOUND", "未检测到 MSVC、MinGW、CMake 或 make 工具链。", "请安装 Visual Studio C++ 工具或 MinGW/CMake。") });
        await Task.CompletedTask;
        return EnvironmentCheck.Ready();
    }

    public static string? Resolve(string executable)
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
