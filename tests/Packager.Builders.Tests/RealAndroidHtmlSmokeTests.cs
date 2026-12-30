using Packager.Builders.Android;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class RealAndroidHtmlSmokeTests
{
    [Fact]
    public async Task HtmlDebugApk_BuildsWithDDriveAndroidSdk_WhenToolchainIsInstalled()
    {
        var sdk = "D:\\Android";
        if (!Directory.Exists(Path.Combine(sdk, "platforms", "android-36")) || !File.Exists(Path.Combine(sdk, "platform-tools", "adb.exe"))) return;
        var root = Path.Combine(Path.GetTempPath(), $"Packager M5 HTML APK {Guid.NewGuid():N}");
        var project = Path.Combine(root, "project");
        var output = Path.Combine(root, "output");
        Directory.CreateDirectory(project);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(project, "index.html"), "<!doctype html><html><body><h1>m5</h1></body></html>");
        var messages = new List<string>();
        try
        {
            var plan = new BuildPlan(
                new ProjectSpec(project, LanguageId.Html, "index.html", 8080, ".", "Static HTML", 1.0m, Array.Empty<DetectionEvidence>()),
                OutputKind.AndroidApk,
                new Dictionary<string, object?>
                {
                    ["capacitorVersion"] = "8.x",
                    ["apkAppId"] = "com.example.m5html",
                    ["apkAppName"] = "M5 HTML",
                    ["webAssetDir"] = ".",
                    ["buildType"] = "debug",
                    ["apkOutputName"] = "m5-html-debug.apk",
                    ["artifactName"] = "m5-html"
                },
                output);
            var result = await new AndroidApkBuilder().BuildAsync(plan, new Progress<BuildEvent>(item => messages.Add($"[{item.Stage}] {item.Message}")), new CancellationTokenSource(TimeSpan.FromMinutes(10)).Token);
            Assert.Contains(result.Artifacts, path => File.Exists(path) && path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase));
            if (Environment.GetEnvironmentVariable("PACKAGER_KEEP_M5_APK") == "1")
            {
                var keepDirectory = Path.Combine(FindRepositoryRoot(), "artifacts");
                Directory.CreateDirectory(keepDirectory);
                File.Copy(result.Artifacts.Single(path => path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)), Path.Combine(keepDirectory, "m5-html-debug.apk"), true);
            }
        }
        catch (Exception ex)
        {
            throw new Xunit.Sdk.XunitException($"Android smoke failed: {ex.Message}\n{string.Join(Environment.NewLine, messages)}");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
