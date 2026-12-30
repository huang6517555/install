using Packager.Core.Models;
using Packager.Core.Services;

namespace Packager.Packaging;

public sealed record HtmlHttpServiceBuildResult(string StagingDirectory, string ZipPath, int Port);

public sealed class HtmlHttpServicePackager
{
    private readonly PortProbe _portProbe;

    public HtmlHttpServicePackager(PortProbe? portProbe = null)
    {
        _portProbe = portProbe ?? new PortProbe();
    }

    public Task<HtmlHttpServiceBuildResult> BuildAsync(
        string projectRoot,
        string outputDirectory,
        IReadOnlyDictionary<string, object?> parameters,
        string? launcherSourcePath = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var port = GetInt(parameters, "port", 8080);
        var probe = _portProbe.Probe(port);
        if (!probe.IsAvailable)
            throw new PortInUseException(port, probe.OccupyingProcessId, probe.Message ?? "端口已被占用。");

        var staging = StagingLayout.Recreate(outputDirectory, OutputKind.HttpService);
        var staticSelection = GetString(parameters, "staticDir", DetectStaticDirectory(projectRoot));
        var sourceStatic = staticSelection == "." ? projectRoot : Path.Combine(projectRoot, staticSelection);
        if (!Directory.Exists(sourceStatic))
            throw new DirectoryNotFoundException($"静态目录不存在：{sourceStatic}");

        var www = Path.Combine(staging, "assets", "www");
        CopyDirectory(sourceStatic, www);
        var artifactName = GetString(parameters, "artifactName", new DirectoryInfo(projectRoot).Name);
        var appName = GetString(parameters, "appName", artifactName);
        var host = GetString(parameters, "host", "127.0.0.1");
        var spaFallback = GetBool(parameters, "spaFallback", true);
        RuntimeJsonWriter.Write(Path.Combine(staging, "runtime.json"), new HtmlRuntimeJson(
            1, appName, "static_only", port, host, "assets/www", spaFallback,
            $"%LOCALAPPDATA%\\Packager\\logs\\{artifactName}.log", "service.pid"));
        BatchScriptWriter.WriteStart(Path.Combine(staging, "启动.bat"));
        BatchScriptWriter.WriteStop(Path.Combine(staging, "停止.bat"));
        CopyLauncherFiles(launcherSourcePath, staging);
        var zip = ZipArtifactWriter.Create(staging, outputDirectory, artifactName);
        return Task.FromResult(new HtmlHttpServiceBuildResult(staging, zip, port));
    }

    private static string DetectStaticDirectory(string root)
    {
        foreach (var candidate in new[] { "dist", "build", "public", "." })
        {
            var directory = candidate == "." ? root : Path.Combine(root, candidate);
            if (File.Exists(Path.Combine(directory, "index.html"))) return candidate;
        }
        throw new FileNotFoundException("未找到 index.html 或 dist/build/public 静态目录。");
    }

    private static void CopyLauncherFiles(string? sourcePath, string staging)
    {
        var source = sourcePath ?? FindLauncher();
        if (source is null || !File.Exists(source))
            throw new FileNotFoundException("未找到已编译的 launcher.exe；请先构建 Packager.Runtime。", source);

        var sourceDirectory = Path.GetDirectoryName(source)!;
        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "launcher.*"))
            File.Copy(file, Path.Combine(staging, Path.GetFileName(file)), overwrite: true);
    }

    private static string? FindLauncher()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            foreach (var configuration in new[] { "Release", "Debug" })
            {
                var candidate = Path.Combine(current.FullName, "src", "Packager.Runtime", "bin", configuration, "net8.0-windows", "win-x64", "publish", "launcher.exe");
                if (File.Exists(candidate)) return candidate;
                candidate = Path.Combine(current.FullName, "src", "Packager.Runtime", "bin", configuration, "net8.0-windows", "launcher.exe");
                if (File.Exists(candidate)) return candidate;
            }
            current = current.Parent;
        }
        return null;
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static string GetString(IReadOnlyDictionary<string, object?> values, string key, string fallback) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;

    private static int GetInt(IReadOnlyDictionary<string, object?> values, string key, int fallback) =>
        values.TryGetValue(key, out var value) && int.TryParse(value?.ToString(), out var parsed) ? parsed : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object?> values, string key, bool fallback) =>
        values.TryGetValue(key, out var value) && bool.TryParse(value?.ToString(), out var parsed) ? parsed : fallback;
}

public sealed class PortInUseException(int port, int? processId, string message) : Exception(message)
{
    public int Port { get; } = port;
    public int? ProcessId { get; } = processId;
}
