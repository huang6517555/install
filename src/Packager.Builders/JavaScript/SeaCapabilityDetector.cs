using Packager.Core.Builders;

namespace Packager.Builders.JavaScript;

public sealed record SeaCapability(
    bool Supported,
    bool UsesBuildSea,
    string Reason,
    IReadOnlyList<Diagnostic> Diagnostics);

public sealed class SeaCapabilityDetector
{
    public SeaCapability Detect(NodeVersion? version, JavaScriptRiskReport risk)
    {
        if (version is null)
            return new SeaCapability(false, false, "Node 版本未知。", new[] { new Diagnostic("NODE_VERSION_UNKNOWN", "无法确定 Node 版本。", "安装 Node.js 24+。") });
        if (risk.HasNativeAddon || risk.HasDynamicRequire || risk.HasUnembeddableResource)
            return new SeaCapability(false, false, "项目包含 SEA 不可安全嵌入的内容。", risk.Diagnostics);
        if (version.AsVersion >= new Version(25, 5, 0))
            return new SeaCapability(true, true, "使用 Node 25.5+ 的 --build-sea 路径。", risk.Diagnostics);
        if (version.AsVersion >= new Version(20, 0, 0))
            return new SeaCapability(true, false, "使用兼容路径 --experimental-sea-config + postject。", risk.Diagnostics);
        return new SeaCapability(false, false, "Node 版本不满足 SEA 要求。", new[] { new Diagnostic("NODE_SEA_VERSION", $"Node {version} 不满足 SEA 要求。", "升级到 Node 20+，或降级 ZIP/HTTP。") });
    }
}
