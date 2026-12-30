using Packager.Builders.Common;
using Packager.Core.Builders;

namespace Packager.Builders.JavaScript;

public sealed record JavaScriptRiskReport(
    IReadOnlyList<Diagnostic> Diagnostics,
    bool HasNativeAddon,
    bool HasDynamicRequire,
    bool HasUnembeddableResource);

public sealed class JavaScriptRiskScanner
{
    public JavaScriptRiskReport Scan(string projectRoot)
    {
        var diagnostics = new List<Diagnostic>();
        var hasNativeAddon = DependencyScanner.FindFiles(projectRoot, "*.node").Count > 0;
        var hasDynamicRequire = false;
        var hasUnembeddableResource = false;
        foreach (var file in DependencyScanner.FindFiles(projectRoot, "*.js", "*.ts", "*.mjs", "*.cjs"))
        {
            var text = File.ReadAllText(file);
            if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\brequire\s*\(\s*[^""']")) hasDynamicRequire = true;
            if (text.Contains("fs.readFile", StringComparison.Ordinal) || text.Contains("__dirname", StringComparison.Ordinal)) hasUnembeddableResource = true;
        }
        if (hasNativeAddon) diagnostics.Add(new Diagnostic("JS_NATIVE_ADDON", "检测到 .node 原生 addon，不能进入真单文件 SEA。", "自动降级为 ZIP（多文件 EXE）或 HTTP 服务。"));
        if (hasDynamicRequire) diagnostics.Add(new Diagnostic("JS_DYNAMIC_REQUIRE", "检测到动态 require，SEA 无法可靠静态嵌入。", "自动降级为 ZIP（多文件 EXE）或 HTTP 服务。"));
        if (hasUnembeddableResource) diagnostics.Add(new Diagnostic("JS_RESOURCE_EMBED", "检测到可能无法嵌入 SEA 的动态资源访问。", "请显式加入 sea-config assets，或降级为 ZIP/HTTP。"));
        return new JavaScriptRiskReport(diagnostics, hasNativeAddon, hasDynamicRequire, hasUnembeddableResource);
    }
}
