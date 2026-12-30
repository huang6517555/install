using Packager.Builders.JavaScript;

namespace Packager.Builders.Tests;

public sealed class JavaScriptRiskScannerTests
{
    [Fact]
    public void NativeAddonAndDynamicRequire_AreDetected()
    {
        var root = FindRepositoryRoot();
        var scanner = new JavaScriptRiskScanner();
        var addon = scanner.Scan(Path.Combine(root, "tests", "samples", "sample-js-native-addon"));
        var dynamicRequire = scanner.Scan(Path.Combine(root, "tests", "samples", "sample-js-dynamic-require"));
        Assert.True(addon.HasNativeAddon);
        Assert.Contains(addon.Diagnostics, item => item.Code == "JS_NATIVE_ADDON");
        Assert.True(dynamicRequire.HasDynamicRequire);
        Assert.Contains(dynamicRequire.Diagnostics, item => item.Code == "JS_DYNAMIC_REQUIRE");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
