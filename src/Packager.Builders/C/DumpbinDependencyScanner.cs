using System.Diagnostics;
using System.Text.RegularExpressions;
using Packager.Core.Builders;

namespace Packager.Builders.C;

public sealed record CDependencyReport(IReadOnlyList<CDependency> Dependencies, IReadOnlyList<string> MissingDlls);

public sealed class DumpbinDependencyScanner
{
    private static readonly HashSet<string> SystemLibraries = new(StringComparer.OrdinalIgnoreCase)
    {
        "kernel32.dll", "user32.dll", "advapi32.dll", "shell32.dll", "ole32.dll", "oleaut32.dll", "ws2_32.dll", "ucrtbase.dll", "vcruntime140.dll"
    };

    public async Task<CDependencyReport> ScanAsync(string executable, string? workingDirectory = null, CancellationToken cancellationToken = default)
    {
        var dumpbin = CEnvironmentChecker.Resolve("dumpbin.exe");
        if (dumpbin is null) return new CDependencyReport(Array.Empty<CDependency>(), new[] { "未检测到 dumpbin.exe，无法扫描 DLL 依赖。" });
        var info = new ProcessStartInfo { FileName = dumpbin, ArgumentList = { "/dependents", executable }, WorkingDirectory = workingDirectory ?? Path.GetDirectoryName(executable)!, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        using var process = Process.Start(info);
        if (process is null) return new CDependencyReport(Array.Empty<CDependency>(), new[] { "无法启动 dumpbin.exe。" });
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var names = Regex.Matches(output, @"(?im)^\s*([A-Za-z0-9_.-]+\.dll)\s*$").Select(match => match.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var dependencies = names.Select(name => new CDependency(name, SystemLibraries.Contains(name), ResolveNear(executable, name), output)).ToArray();
        var missing = dependencies.Where(item => !item.IsSystem && item.ResolvedPath is null).Select(item => item.Name).ToArray();
        return new CDependencyReport(dependencies, missing);
    }

    private static string? ResolveNear(string executable, string name)
    {
        var near = Path.Combine(Path.GetDirectoryName(executable)!, name);
        return File.Exists(near) ? near : null;
    }
}
