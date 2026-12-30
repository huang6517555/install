using System.Diagnostics;
using System.Text.Json;
using Packager.Runtime;

namespace Packager.Agent;

public sealed class ServiceController
{
    public object Start(string launcherPath, string configPath, int? port)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = launcherPath,
            WorkingDirectory = Path.GetDirectoryName(launcherPath)!,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("--config");
        startInfo.ArgumentList.Add(configPath);
        if (port is not null)
        {
            startInfo.ArgumentList.Add("--port");
            startInfo.ArgumentList.Add(port.Value.ToString());
        }
        var process = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动 Launcher。");
        return new { started = true, processId = process.Id };
    }

    public object Stop(string launcherPath, string configPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = launcherPath,
            WorkingDirectory = Path.GetDirectoryName(launcherPath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("--stop");
        startInfo.ArgumentList.Add("--config");
        startInfo.ArgumentList.Add(configPath);
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动停止命令。");
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(5000);
        return new { stopped = process.ExitCode == 0, processId = process.Id, message = output.Trim() };
    }

    public object GetState(string configPath)
    {
        var config = RuntimeConfig.Load(configPath);
        var pidPath = config.ResolvePath(config.PidFile, configPath);
        if (!File.Exists(pidPath)) return new { status = "Stopped", processId = (int?)null, port = config.Port };
        try
        {
            var record = JsonSerializer.Deserialize<ServicePidRecord>(File.ReadAllText(pidPath));
            if (record is null) return new { status = "Stopped", processId = (int?)null, port = config.Port };
            using var process = Process.GetProcessById(record.Pid);
            return new { status = process.HasExited ? "Stopped" : "Running", processId = record.Pid, port = config.Port };
        }
        catch
        {
            return new { status = "Stopped", processId = (int?)null, port = config.Port };
        }
    }
}
