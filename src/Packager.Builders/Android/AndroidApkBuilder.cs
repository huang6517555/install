using Packager.Builders.Common;
using Packager.Core.Android;
using Packager.Core.Builders;
using Packager.Core.Models;
using Packager.Packaging;

namespace Packager.Builders.Android;

public sealed class AndroidApkBuilder : IBuilder
{
    private readonly CapacitorEnvironmentChecker _environment = new();
    private readonly WebBuildRunner _webBuild = new();
    private readonly CapacitorProjectGenerator _generator = new();
    private readonly ExternalProcessRunner _runner = new();
    private readonly AndroidSigningRunner _signing = new();
    private readonly ApkArtifactValidator _validator = new();

    public string LanguageId => "android";

    public async Task<EnvironmentCheck> CheckEnvironmentAsync(BuildPlan plan, CancellationToken cancellationToken)
    {
        if (!AndroidCapabilityValidator.IsSupported(plan.Project.Language))
            return new EnvironmentCheck(false, new[] { new EnvironmentIssue("APK_LANGUAGE_UNSUPPORTED", AndroidCapabilityValidator.GetReason(plan.Project.Language)!) });
        return (await _environment.CheckAsync(cancellationToken)).Check;
    }

    public async Task<StagingResult> BuildAsync(BuildPlan plan, IProgress<BuildEvent>? progress, CancellationToken cancellationToken)
    {
        var environment = await _environment.CheckAsync(cancellationToken);
        if (!environment.Check.IsReady) throw new InvalidOperationException(string.Join(Environment.NewLine, environment.Check.Issues.Select(issue => issue.Message)));
        if (!AndroidCapabilityValidator.IsSupported(plan.Project.Language)) throw new InvalidOperationException(AndroidCapabilityValidator.GetReason(plan.Project.Language));
        var mapper = new AndroidProgressMapper(progress);
        var staging = StagingLayout.Recreate(plan.OutputDirectory, OutputKind.AndroidApk);
        mapper.Report("environment-check", "Android 环境检查通过。", 10);
        await _webBuild.RunAsync(plan, progress, cancellationToken);
        mapper.Report("dependency-prepare", "准备 Capacitor 依赖。", 25);
        var work = Path.Combine(staging, "capacitor");
        var webDir = ResolveWebDirectory(plan);
        var version = Get(plan, "capacitorVersion", "8.x");
        var appId = Get(plan, "apkAppId", "com.example.app");
        var appName = Get(plan, "apkAppName", Get(plan, "artifactName", "app"));
        _generator.Create(work, webDir, appId, appName, version);
        var npm = ResolveExecutable("npm.cmd") ?? "npm.cmd";
        await RunAsync(npm, new[] { "install", "@capacitor/core", "@capacitor/android", "@capacitor/cli" }, work, progress, "dependency-prepare", cancellationToken);
        mapper.Report("runtime-package", "生成 Capacitor Android 壳并同步 Web 资源。", 40);
        var npx = ResolveExecutable("npx.cmd") ?? "npx.cmd";
        await RunAsync(npx, new[] { "cap", "add", "android" }, work, progress, "runtime-package", cancellationToken);
        await RunAsync(npx, new[] { "cap", "sync", "android" }, work, progress, "runtime-package", cancellationToken);
        var gradle = Path.Combine(work, "android", "gradlew.bat");
        if (!File.Exists(gradle)) throw new FileNotFoundException("未生成 gradlew.bat。", gradle);
        UseLocalGradleDistribution(Path.Combine(work, "android"));
        var buildType = Get(plan, "buildType", "debug");
        mapper.Report("language-build", buildType == "release" ? "开始 Gradle release 构建。" : "开始 Gradle debug 构建。", 40);
        await RunAsync(gradle, new[] { buildType.Equals("release", StringComparison.OrdinalIgnoreCase) ? "assembleRelease" : "assembleDebug" }, Path.GetDirectoryName(gradle)!, progress, "language-build", cancellationToken);
        var apk = Directory.EnumerateFiles(Path.Combine(work, "android"), "*.apk", SearchOption.AllDirectories).FirstOrDefault() ?? throw new FileNotFoundException("Gradle 未生成 APK。", work);
        mapper.Report("delivery-package", "APK 产物已生成，准备校验/签名。", 85);
        if (buildType.Equals("release", StringComparison.OrdinalIgnoreCase))
        {
            var keystore = Get(plan, "keystorePath", string.Empty);
            var alias = Get(plan, "keystoreAlias", string.Empty);
            var password = Get(plan, "keystorePassword", string.Empty);
            if (string.IsNullOrWhiteSpace(keystore) || string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("release APK 缺少本地 keystore、alias 或口令。");
            var apksigner = environment.Info.AndroidSdkDir is null ? "apksigner" : FindSdkTool(environment.Info.AndroidSdkDir, "apksigner");
            var zipalign = environment.Info.AndroidSdkDir is null ? "zipalign" : FindSdkTool(environment.Info.AndroidSdkDir, "zipalign");
            await RunAsync(zipalign, new[] { "-P", "16", apk, apk + ".aligned" }, Path.GetDirectoryName(apk)!, progress, "delivery-package", cancellationToken);
            if (File.Exists(apk + ".aligned")) File.Move(apk + ".aligned", apk, true);
            if (await _signing.SignAsync(apksigner, apk, keystore, alias, password, staging, cancellationToken) != 0) throw new InvalidOperationException("apksigner 签名失败。");
            await RunAsync(apksigner, new[] { "verify", apk }, Path.GetDirectoryName(apk)!, progress, "delivery-package", cancellationToken);
        }
        var outputName = Get(plan, "apkOutputName", Get(plan, "artifactName", "app") + ".apk");
        var output = Path.Combine(plan.OutputDirectory, outputName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) ? outputName : outputName + ".apk");
        File.Copy(apk, output, true);
        var validation = _validator.Validate(output);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(Environment.NewLine, validation.Errors));
        mapper.Report("artifact-validation", "APK 结构校验通过。", 100);
        return new StagingResult(staging, OutputKind.AndroidApk, new[] { output }, Array.Empty<Diagnostic>());
    }

    public Task<IReadOnlyList<Diagnostic>> DiagnoseAsync(string rawLog, CancellationToken cancellationToken = default)
    {
        var list = new List<Diagnostic>();
        if (rawLog.Contains("Could not resolve", StringComparison.OrdinalIgnoreCase)) list.Add(new Diagnostic("ANDROID_GRADLE_DEPENDENCY", "Gradle 依赖解析失败。", "检查网络、Gradle 缓存和 Android SDK 组件。", rawLog));
        if (rawLog.Contains("apksigner", StringComparison.OrdinalIgnoreCase)) list.Add(new Diagnostic("ANDROID_SIGNING", "APK 签名失败。", "检查 keystore、alias、口令和 build-tools。", rawLog));
        if (list.Count == 0) list.Add(new Diagnostic("ANDROID_BUILD_FAILED", "Android APK 构建失败。", "检查 Node、JDK、Android SDK 和 Gradle 原始输出。", rawLog));
        return Task.FromResult<IReadOnlyList<Diagnostic>>(list);
    }

    private async Task RunAsync(string file, IReadOnlyList<string> args, string cwd, IProgress<BuildEvent>? progress, string stage, CancellationToken cancellationToken)
    {
        var result = await _runner.RunAsync(file, args, cwd, progress, stage, cancellationToken);
        if (result.ExitCode != 0) throw new BuildFailedException($"Android 工具执行失败：{file}", await DiagnoseAsync(string.Join(Environment.NewLine, result.Output), cancellationToken));
    }

    private static string ResolveWebDirectory(BuildPlan plan)
    {
        var selection = Get(plan, "webAssetDir", Get(plan, "staticDir", "dist"));
        var path = selection == "." ? plan.Project.ProjectRoot : Path.Combine(plan.Project.ProjectRoot, selection);
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException($"Web 资源目录不存在：{path}");
        return path;
    }

    private static string FindSdkTool(string sdk, string name)
    {
        var found = Directory.EnumerateFiles(Path.Combine(sdk, "build-tools"), name + ".*", SearchOption.AllDirectories).FirstOrDefault();
        return found ?? name;
    }

    private static string Get(BuildPlan plan, string key, string fallback) => plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;

    private static void UseLocalGradleDistribution(string androidDirectory)
    {
        var properties = Path.Combine(androidDirectory, "gradle", "wrapper", "gradle-wrapper.properties");
        if (!File.Exists(properties)) return;
        var text = File.ReadAllText(properties);
        var match = System.Text.RegularExpressions.Regex.Match(text, @"distributionUrl=.*?/([^/]+\.zip)");
        if (!match.Success) return;
        var fileName = match.Groups[1].Value;
        var gradleHome = Environment.GetEnvironmentVariable("GRADLE_USER_HOME");
        var local = Environment.GetEnvironmentVariable("PACKAGER_GRADLE_DISTRIBUTION");
        if (string.IsNullOrWhiteSpace(local) && !string.IsNullOrWhiteSpace(gradleHome)) local = Path.Combine(gradleHome, "distributions", fileName);
        if (string.IsNullOrWhiteSpace(local) || !File.Exists(local)) return;
        var uri = new Uri(Path.GetFullPath(local)).AbsoluteUri;
        text = System.Text.RegularExpressions.Regex.Replace(text, @"distributionUrl=.*", "distributionUrl=" + uri);
        File.WriteAllText(properties, text);
    }

    private static string? ResolveExecutable(string executable)
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = "where.exe", ArgumentList = { executable }, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            if (process is null) return null;
            var path = process.StandardOutput.ReadLine();
            process.WaitForExit(2000);
            return path?.Trim();
        }
        catch { return null; }
    }
}
