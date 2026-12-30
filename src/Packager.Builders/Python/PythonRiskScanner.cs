using System.Text.RegularExpressions;
using Packager.Builders.Common;
using Packager.Core.Builders;

namespace Packager.Builders.Python;

public sealed record PythonRiskReport(
    IReadOnlyList<Diagnostic> Diagnostics,
    IReadOnlyList<string> DataFiles,
    bool HasDynamicImport,
    bool HasMultiprocessingWithoutFreezeSupport);

public sealed class PythonRiskScanner
{
    public PythonRiskReport Scan(string projectRoot)
    {
        var diagnostics = new List<Diagnostic>();
        var dataFiles = new List<string>();
        var hasDynamicImport = false;
        var hasMultiprocessing = false;
        var hasFreezeSupport = false;

        foreach (var file in DependencyScanner.FindFiles(projectRoot, "*.py"))
        {
            var text = File.ReadAllText(file);
            if (Regex.IsMatch(text, @"\b(__import__|importlib\.import_module)\s*\(")) hasDynamicImport = true;
            if (Regex.IsMatch(text, @"\b(import|from)\s+multiprocessing\b")) hasMultiprocessing = true;
            if (text.Contains("freeze_support()", StringComparison.Ordinal)) hasFreezeSupport = true;
            foreach (Match match in Regex.Matches(text, @"(?i)(?:open|Path)\s*\(\s*[""']([^""']+\.(?:json|yaml|yml|txt|csv|html|png|jpg|ico))[""']"))
            {
                var path = Path.Combine(Path.GetDirectoryName(file)!, match.Groups[1].Value);
                if (File.Exists(path)) dataFiles.Add(path);
            }
        }

        if (hasDynamicImport)
            diagnostics.Add(new Diagnostic("PY_DYNAMIC_IMPORT", "检测到动态导入，PyInstaller 可能遗漏模块。", "请配置 hidden-import，或降级为 ZIP/HTTP 服务。"));
        if (dataFiles.Count > 0)
            diagnostics.Add(new Diagnostic("PY_DATA_FILES", $"检测到 {dataFiles.Count} 个代码引用的数据文件。", "请通过 add-data 显式加入数据文件。"));
        if (hasMultiprocessing && !hasFreezeSupport)
            diagnostics.Add(new Diagnostic("PY_FREEZE_SUPPORT", "检测到 multiprocessing 但未发现 freeze_support()。", "请在入口加入 multiprocessing.freeze_support()，或降级为 ZIP/HTTP 服务。"));

        return new PythonRiskReport(diagnostics, dataFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), hasDynamicImport, hasMultiprocessing && !hasFreezeSupport);
    }
}
