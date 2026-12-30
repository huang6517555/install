using System.Text;

namespace Packager.Packaging;

public static class BatchScriptWriter
{
    public static void WriteStart(string path)
    {
        File.WriteAllText(path, """
@echo off
chcp 65001 >nul
setlocal
set "PORT=%~1"
if "%PORT%"=="" set "PORT=8080"
"%~dp0launcher.exe" --config "%~dp0runtime.json" --port %PORT%
if errorlevel 1 (
  echo [Packager] 服务启动失败，端口 %PORT% 可能被占用或配置有误，请查看日志。
  pause
)
""".Replace("\n", "\r\n"), new UTF8Encoding(false));
    }

    public static void WriteStop(string path)
    {
        File.WriteAllText(path, """
@echo off
chcp 65001 >nul
setlocal
"%~dp0launcher.exe" --stop --config "%~dp0runtime.json"
if errorlevel 1 (
  echo [Packager] 停止失败：请检查 service.pid、进程路径和日志。
  pause
)
""".Replace("\n", "\r\n"), new UTF8Encoding(false));
    }
}
