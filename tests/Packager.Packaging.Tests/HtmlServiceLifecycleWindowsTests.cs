using System.Diagnostics;
using System.Net.Http;
using Packager.Packaging;

namespace Packager.Packaging.Tests;

public sealed class HtmlServiceLifecycleWindowsTests
{
    [Fact]
    public async Task StartBatWorksFromDifferentWorkingDirectory_AndStopBatReleasesPort()
    {
        var root = FindRepositoryRoot();
        var output = Path.Combine(Path.GetTempPath(), $"Packager M1 中文 空格 {Guid.NewGuid():N}");
        var otherWorkingDirectory = Path.Combine(Path.GetTempPath(), $"Packager M1 cwd {Guid.NewGuid():N}");
        Directory.CreateDirectory(output);
        Directory.CreateDirectory(otherWorkingDirectory);
        Process? startProcess = null;
        try
        {
            var port = FindFreePort();
            var result = await new HtmlHttpServicePackager().BuildAsync(
                Path.Combine(root, "tests", "samples", "sample-html-vite"),
                output,
                new Dictionary<string, object?>
                {
                    ["staticDir"] = "dist",
                    ["artifactName"] = "html-lifecycle",
                    ["port"] = port,
                    ["host"] = "127.0.0.1"
                },
                Path.Combine(root, "src", "Packager.Runtime", "bin", "Debug", "net8.0-windows", "launcher.exe"));

            var startBat = Path.Combine(result.StagingDirectory, "启动.bat");
            var stopBat = Path.Combine(result.StagingDirectory, "停止.bat");
            startProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/d /s /c \"\"{startBat}\" {port}\"",
                WorkingDirectory = otherWorkingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            Assert.NotNull(startProcess);

            using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(500) };
            var loaded = false;
            for (var attempt = 0; attempt < 40; attempt++)
            {
                try
                {
                    var body = await http.GetStringAsync($"http://127.0.0.1:{port}/");
                    if (body.Contains("built", StringComparison.Ordinal))
                    {
                        loaded = true;
                        break;
                    }
                }
                catch (HttpRequestException) { }
                catch (TaskCanceledException) { }
                await Task.Delay(100);
            }
            Assert.True(loaded, "启动.bat 未在预期时间内提供页面。");

            var stopProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/d /s /c \"\"{stopBat}\"\"",
                WorkingDirectory = otherWorkingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            Assert.NotNull(stopProcess);
            await stopProcess!.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            await startProcess.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(File.Exists(Path.Combine(result.StagingDirectory, "service.pid")));

            var probe = new Packager.Core.Services.PortProbe().Probe(port);
            Assert.True(probe.IsAvailable, probe.Message);
        }
        finally
        {
            if (startProcess is { HasExited: false })
            {
                var stop = Path.Combine(output, "staging-httpservice", "停止.bat");
                if (File.Exists(stop))
                {
                    using var cleanup = Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/d /s /c \"\"{stop}\"\"",
                        WorkingDirectory = otherWorkingDirectory,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    if (cleanup is not null) await cleanup.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                }
            }
            startProcess?.Dispose();
            if (Directory.Exists(output)) Directory.Delete(output, true);
            if (Directory.Exists(otherWorkingDirectory)) Directory.Delete(otherWorkingDirectory, true);
        }
    }

    private static int FindFreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
