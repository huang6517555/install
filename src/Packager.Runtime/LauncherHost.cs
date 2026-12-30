using System.Net;

namespace Packager.Runtime;

public sealed class LauncherHost
{
    public async Task<int> RunAsync(string configPath, int? portOverride, CancellationToken cancellationToken)
    {
        var config = RuntimeConfig.Load(configPath);
        if (string.Equals(config.Mode, "console", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("M1 Launcher 仅支持 HTML HTTP 服务静态托管模式。");

        var port = portOverride ?? config.Port;
        var staticDirectory = config.StaticDir is null
            ? throw new InvalidOperationException("runtime.json 缺少 staticDir。")
            : config.ResolvePath(config.StaticDir, configPath);
        if (!Directory.Exists(staticDirectory))
            throw new DirectoryNotFoundException($"静态目录不存在：{staticDirectory}");

        using var job = WindowsJobObject.CreateForCurrentProcess(Environment.ProcessId);
        var pidPath = config.ResolvePath(config.PidFile, configPath);
        ProcessSupervisor.WritePid(pidPath, Environment.ProcessPath ?? "", job?.Name ?? string.Empty);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            linked.Cancel();
        };

        void Log(string line)
        {
            Console.WriteLine(line);
            if (config.LogFile is null) return;
            var path = config.ResolvePath(config.LogFile, configPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {line}{Environment.NewLine}", new System.Text.UTF8Encoding(false));
        }

        try
        {
            Log($"服务启动：{config.AppName}，端口 {port}");
            var server = new StaticFileServer(config.Host, port, staticDirectory, config.SpaFallback, Log);
            await server.RunAsync(linked.Token);
            return 0;
        }
        catch (HttpListenerException ex)
        {
            Log($"服务启动失败：{ex.Message}");
            return 2;
        }
        finally
        {
            try { File.Delete(pidPath); } catch { }
        }
    }
}
