using System.Diagnostics;
using Packager.Core.Builders;

namespace Packager.Packaging.Inno;

public sealed record InnoCompileResult(bool Succeeded, string? SetupPath, IReadOnlyList<string> Output);

public sealed class InnoCompiler
{
    public async Task<InnoCompileResult> CompileAsync(InnoSetupInfo info, string issPath, string outputDirectory, IProgress<Packager.Core.Models.BuildEvent>? progress, CancellationToken cancellationToken)
    {
        if (!info.IsInstalled || string.IsNullOrWhiteSpace(info.IsccPath))
            throw new InvalidOperationException("未检测到 ISCC.exe，无法生成安装包。");
        var start = new ProcessStartInfo
        {
            FileName = info.IsccPath,
            WorkingDirectory = Path.GetDirectoryName(issPath)!,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("/Qp");
        start.ArgumentList.Add($"/DOutputDir={outputDirectory}");
        start.ArgumentList.Add(issPath);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("无法启动 ISCC.exe。");
        var lines = new List<string>();
        async Task ReadAsync(StreamReader reader)
        {
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                lines.Add(line);
                progress?.Report(new Packager.Core.Models.BuildEvent(DateTimeOffset.UtcNow, "delivery-package", "info", line, line, 90));
            }
        }
        await Task.WhenAll(ReadAsync(process.StandardOutput), ReadAsync(process.StandardError), process.WaitForExitAsync(cancellationToken));
        var setup = Directory.Exists(outputDirectory) ? Directory.EnumerateFiles(outputDirectory, "*.exe", SearchOption.TopDirectoryOnly).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault() : null;
        return new InnoCompileResult(process.ExitCode == 0 && setup is not null, setup, lines);
    }
}
