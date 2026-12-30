using System.Diagnostics;
using System.Text.Json;

namespace Packager.Runtime;

public sealed record ServicePidRecord(int Pid, string LauncherPath, string JobName, DateTimeOffset StartedAt);

public static class ProcessSupervisor
{
    public static string WritePid(string pidFile, string launcherPath, string jobName)
    {
        var record = new ServicePidRecord(Environment.ProcessId, launcherPath, jobName, DateTimeOffset.UtcNow);
        Directory.CreateDirectory(Path.GetDirectoryName(pidFile)!);
        File.WriteAllText(pidFile, JsonSerializer.Serialize(record, RuntimeJsonSerializerContext.Default.ServicePidRecord));
        return pidFile;
    }

    public static bool StopFromConfig(RuntimeConfig config, string configPath, out string message)
    {
        var pidPath = config.ResolvePath(config.PidFile, configPath);
        if (!File.Exists(pidPath))
        {
            message = "未找到 service.pid，未执行强制清理。";
            return false;
        }

        ServicePidRecord? record;
        try
        {
            record = JsonSerializer.Deserialize(File.ReadAllText(pidPath), RuntimeJsonSerializerContext.Default.ServicePidRecord);
        }
        catch
        {
            message = "service.pid 格式无效，未执行清理。";
            return false;
        }

        if (record is null || record.Pid <= 0 || string.IsNullOrWhiteSpace(record.JobName))
        {
            message = "service.pid 缺少受管进程信息，未执行清理。";
            return false;
        }

        try
        {
            using var process = Process.GetProcessById(record.Pid);
            var path = process.MainModule?.FileName;
            if (path is null || !Path.GetFullPath(path).Equals(Path.GetFullPath(record.LauncherPath), StringComparison.OrdinalIgnoreCase))
            {
                message = $"PID {record.Pid} 的路径不属于本工具，未执行强制清理。";
                return false;
            }
        }
        catch
        {
            message = $"受管 PID {record.Pid} 已不存在。";
            TryDelete(pidPath);
            return true;
        }

        if (!WindowsJobObject.TerminateNamed(record.JobName))
        {
            message = $"无法回收受管 Job Object（PID {record.Pid}），未强杀未知进程。";
            return false;
        }

        TryDelete(pidPath);
        message = $"已通过 Job Object 停止 PID {record.Pid} 及其子进程。";
        return true;
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { }
    }
}
