namespace Packager.Core.Diagnostics;

public sealed class DiagnosticMapper
{
    private static readonly DiagnosticRule[] Rules =
    {
        new(DiagnosticCode.PythonModuleNotFound, "ModuleNotFoundError", "Python 缺少动态导入模块", "增加 --hidden-import，或改用 ZIP/HTTP 服务。"),
        new(DiagnosticCode.PythonFreezeSupportMissing, "freeze_support", "multiprocessing 缺少 freeze_support()", "在入口加入 multiprocessing.freeze_support()。"),
        new(DiagnosticCode.NodeNativeAddon, ".node", "Node SEA 不支持原生 addon", "改用 ZIP（多文件 EXE）或 HTTP 服务。"),
        new(DiagnosticCode.NodeSeaUnsupported, "SEA", "Node SEA 构建不可用", "检查 Node 版本、sea-config.json 和 postject。"),
        new(DiagnosticCode.CSharpSdkMismatch, "NETSDK", "C# SDK 或目标框架不匹配", "安装目标 SDK 或检查 global.json。"),
        new(DiagnosticCode.CLinkerFileMissing, "cannot open file", "C 链接阶段缺少文件或库", "检查第三方库、头文件和库搜索路径。"),
        new(DiagnosticCode.InnoMissing, "ISCC.exe", "未检测到 Inno Setup 编译器", "安装 Inno Setup 6 后重试。"),
        new(DiagnosticCode.PortInUse, "端口已被占用", "端口已被其他进程占用", "更换端口或由用户手动结束占用进程。工具不会自动强杀。"),
        new(DiagnosticCode.LauncherResidualProcess, "残留进程", "Launcher 异常退出后检测到残留进程", "确认 PID 与路径后再清理，工具不会自动强杀未知进程。")
    };

    public IReadOnlyList<DiagnosticResult> Map(string rawLog)
    {
        var lines = rawLog.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var results = new List<DiagnosticResult>();
        for (var index = 0; index < lines.Length; index++)
        {
            foreach (var rule in Rules.Where(rule => lines[index].Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase)))
                results.Add(new DiagnosticResult(rule.Code, rule.Title, rule.Suggestion, lines[index], index + 1));
        }
        return results.Count == 0
            ? new[] { new DiagnosticResult(DiagnosticCode.Unknown, "构建失败", "查看原始输出并检查工具链、入口和依赖。", rawLog) }
            : results.DistinctBy(result => (result.Code, result.LineNumber)).ToArray();
    }
}
