using System.IO.Compression;
using Packager.Packaging;

namespace Packager.Packaging.Tests;

public sealed class HtmlHttpServicePackagerTests
{
    [Fact]
    public async Task HtmlHttpPackage_ContainsLauncherRuntimeAndChineseBatchFiles()
    {
        var root = FindRepositoryRoot();
        var project = Path.Combine(root, "tests", "samples", "sample-html-vite");
        var output = Path.Combine(Path.GetTempPath(), $"Packager M1 中文 {Guid.NewGuid():N}");
        Directory.CreateDirectory(output);
        try
        {
            var result = await new HtmlHttpServicePackager().BuildAsync(
                project,
                output,
                new Dictionary<string, object?>
                {
                    ["staticDir"] = "dist",
                    ["artifactName"] = "html-m1",
                    ["appName"] = "M1 HTML",
                    ["port"] = FindFreePort(),
                    ["host"] = "127.0.0.1",
                    ["spaFallback"] = true
                },
                Path.Combine(root, "src", "Packager.Runtime", "bin", "Debug", "net8.0-windows", "launcher.exe"));

            Assert.True(File.Exists(result.ZipPath));
            Assert.True(File.Exists(Path.Combine(result.StagingDirectory, "启动.bat")));
            Assert.True(File.Exists(Path.Combine(result.StagingDirectory, "停止.bat")));
            Assert.True(File.Exists(Path.Combine(result.StagingDirectory, "launcher.exe")));
            Assert.True(File.Exists(Path.Combine(result.StagingDirectory, "runtime.json")));
            Assert.True(File.Exists(Path.Combine(result.StagingDirectory, "assets", "www", "index.html")));
            using var archive = ZipFile.OpenRead(result.ZipPath);
            Assert.Contains(archive.Entries, entry => entry.FullName == "启动.bat");
            Assert.Contains(archive.Entries, entry => entry.FullName == "停止.bat");
            Assert.Contains(archive.Entries, entry => entry.FullName == "assets/www/index.html");
        }
        finally
        {
            if (Directory.Exists(output)) Directory.Delete(output, true);
        }
    }

    [Fact]
    public async Task OccupiedPort_IsRejectedWithoutKillingOccupier()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, FindFreePort());
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var output = Path.Combine(Path.GetTempPath(), $"Packager M1 port {Guid.NewGuid():N}");
        Directory.CreateDirectory(output);
        try
        {
            var exception = await Assert.ThrowsAsync<PortInUseException>(() => new HtmlHttpServicePackager().BuildAsync(
                Path.Combine(FindRepositoryRoot(), "tests", "samples", "sample-html-vite"),
                output,
                new Dictionary<string, object?> { ["port"] = port, ["staticDir"] = "dist" },
                Path.Combine(FindRepositoryRoot(), "src", "Packager.Runtime", "bin", "Debug", "net8.0-windows", "launcher.exe")));
            Assert.Equal(port, exception.Port);
            Assert.NotNull(exception.ProcessId);
            Assert.True(listener.Server.IsBound);
        }
        finally
        {
            listener.Stop();
            if (Directory.Exists(output)) Directory.Delete(output, true);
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
