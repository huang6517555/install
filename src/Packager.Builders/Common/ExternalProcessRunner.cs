using System.Diagnostics;
using Packager.Core.Models;

namespace Packager.Builders.Common;

public sealed record ExternalProcessResult(int ExitCode, IReadOnlyList<string> Output, TimeSpan Duration);

public sealed class ExternalProcessRunner
{
    public async Task<ExternalProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IProgress<BuildEvent>? progress,
        string stage,
        CancellationToken cancellationToken)
    {
        var output = new List<string>();
        var start = Stopwatch.StartNew();
        var info = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = info, EnableRaisingEvents = true };
        if (!process.Start()) throw new InvalidOperationException($"无法启动工具：{fileName}");

        async Task ReadAsync(StreamReader reader)
        {
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                lock (output) output.Add(line);
                progress?.Report(new BuildEvent(DateTimeOffset.UtcNow, stage, "info", line, line, 0));
            }
        }

        var stdout = ReadAsync(process.StandardOutput);
        var stderr = ReadAsync(process.StandardError);
        await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(cancellationToken));
        start.Stop();
        return new ExternalProcessResult(process.ExitCode, output.ToArray(), start.Elapsed);
    }
}
