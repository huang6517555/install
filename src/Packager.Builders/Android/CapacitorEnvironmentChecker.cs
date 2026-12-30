using System.Diagnostics;
using Packager.Core.Android;
using Packager.Core.Builders;

namespace Packager.Builders.Android;

public sealed class CapacitorEnvironmentChecker
{
    public async Task<(EnvironmentCheck Check, AndroidEnvironmentInfo Info)> CheckAsync(CancellationToken cancellationToken = default)
    {
        var missing = new List<string>();
        var node = await RunVersionAsync("node", "--version", cancellationToken);
        if (!TryParseVersion(node, out var nodeVersion) || nodeVersion < new Version(24, 0)) missing.Add("未检测到 Node 24+。");
        var java = await RunVersionAsync("java", "-version", cancellationToken);
        if (!TryParseJavaVersion(java, out var javaVersion) || javaVersion < 21) missing.Add("未检测到 JDK 21。");
        var sdk = Environment.GetEnvironmentVariable("ANDROID_HOME") ?? Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT");
        if (string.IsNullOrWhiteSpace(sdk) || !Directory.Exists(sdk))
            missing.Add("未检测到 Android SDK，ANDROID_HOME 未指向 SDK 根目录。");
        var hasAdb = Resolve("adb.exe") is not null || (sdk is not null && File.Exists(Path.Combine(sdk, "platform-tools", "adb.exe")));
        var hasSdk = Resolve("sdkmanager.bat") is not null || Resolve("sdkmanager.exe") is not null || (sdk is not null && Directory.Exists(Path.Combine(sdk, "cmdline-tools")));
        var hasZipalign = Resolve("zipalign.exe") is not null || (sdk is not null && Directory.Exists(Path.Combine(sdk, "build-tools")) && Directory.EnumerateFiles(Path.Combine(sdk, "build-tools"), "zipalign.exe", SearchOption.AllDirectories).Any());
        var hasApkSigner = Resolve("apksigner.bat") is not null || Resolve("apksigner.exe") is not null || (sdk is not null && Directory.Exists(Path.Combine(sdk, "build-tools")) && Directory.EnumerateFiles(Path.Combine(sdk, "build-tools"), "apksigner.*", SearchOption.AllDirectories).Any());
        if (!hasAdb) missing.Add("未检测到 Android platform-tools/adb.exe。");
        if (!hasZipalign) missing.Add("未检测到 Android build-tools/zipalign。");
        if (!hasApkSigner) missing.Add("未检测到 Android build-tools/apksigner。");
        var info = new AndroidEnvironmentInfo(node, java, sdk, hasAdb, hasSdk, hasZipalign, hasApkSigner, missing);
        return (missing.Count == 0 ? EnvironmentCheck.Ready() : new EnvironmentCheck(false, missing.Select(item => new EnvironmentIssue("ANDROID_ENVIRONMENT", item, "请安装并配置 Android Studio、SDK、platform-tools 和 build-tools。")).ToArray()), info);
    }

    private static async Task<string> RunVersionAsync(string fileName, string argument, CancellationToken cancellationToken)
    {
        try
        {
            var info = new ProcessStartInfo { FileName = fileName, ArgumentList = { argument }, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            using var process = Process.Start(info);
            if (process is null) return string.Empty;
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            output += await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return output;
        }
        catch { return string.Empty; }
    }

    private static bool TryParseVersion(string value, out Version version)
    {
        var match = System.Text.RegularExpressions.Regex.Match(value, @"v?(\d+)\.(\d+)(?:\.(\d+))?");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var major) && int.TryParse(match.Groups[2].Value, out var minor))
        {
            version = new Version(major, minor, int.TryParse(match.Groups[3].Value, out var patch) ? patch : 0);
            return true;
        }
        version = new Version();
        return false;
    }

    private static bool TryParseJavaVersion(string value, out int major)
    {
        var match = System.Text.RegularExpressions.Regex.Match(value, @"version\s+[""'](\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out major)) return true;
        major = 0;
        return false;
    }

    private static string? Resolve(string executable)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo { FileName = "where.exe", ArgumentList = { executable }, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            if (process is null) return null;
            var path = process.StandardOutput.ReadLine();
            process.WaitForExit(2000);
            return path?.Trim();
        }
        catch { return null; }
    }
}
