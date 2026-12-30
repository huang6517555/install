using System.Text;
using Packager.Core.Builders;

namespace Packager.Packaging.Inno;

public sealed class InnoScriptGenerator
{
    public string Generate(InnoBuildPlan plan, string assembledStagingDirectory)
    {
        var appName = Get(plan, "appName", plan.ArtifactName);
        var appVersion = Get(plan, "appVersion", "1.0.0");
        var appId = Get(plan, "appId", "{" + Guid.NewGuid() + "}");
        var defaultDir = Get(plan, "defaultDirName", "{autopf}\\" + appName);
        var privileges = Get(plan, "privilegesRequired", "lowest");
        var compression = Get(plan, "compression", "lzma2/ultra64");
        var source = assembledStagingDirectory.Replace("\\", "\\\\", StringComparison.Ordinal);
        var sourceKind = plan.SourceKind;
        var executable = sourceKind == "HTTP 服务 staging" ? "启动.bat" : FindMainExe(assembledStagingDirectory, plan.ArtifactName);
        var builder = new StringBuilder();
        builder.AppendLine($"#define StagingDir \"{source}\"");
        builder.AppendLine($"#define OutputDir \"{Path.GetFullPath(plan.OutputDirectory).Replace("\\", "\\\\", StringComparison.Ordinal)}\"");
        builder.AppendLine("[Setup]");
        builder.AppendLine($"AppId={appId.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal)}");
        builder.AppendLine($"AppName={appName}");
        builder.AppendLine($"AppVersion={appVersion}");
        builder.AppendLine($"DefaultDirName={defaultDir}");
        builder.AppendLine($"PrivilegesRequired={privileges}");
        builder.AppendLine($"Compression={compression}");
        builder.AppendLine("SolidCompression=yes");
        builder.AppendLine("ArchitecturesInstallIn64BitMode=x64");
        builder.AppendLine("OutputBaseFilename=" + plan.ArtifactName);
        builder.AppendLine("OutputDir={#OutputDir}");
        AppendOptionalSetup(builder, plan);
        builder.AppendLine();
        builder.AppendLine("[Files]");
        builder.AppendLine("Source: \"{#StagingDir}\\*\"; DestDir: \"{app}\"; Flags: ignoreversion recursesubdirs createallsubdirs");
        builder.AppendLine();
        builder.AppendLine("[Icons]");
        if (GetBool(plan, "desktopIcon", false)) builder.AppendLine($"Name: \"{{autodesktop}}\\{appName}\"; Filename: \"{{app}}\\{executable}\"");
        if (GetBool(plan, "startMenuIcon", true)) builder.AppendLine($"Name: \"{{group}}\\{appName}\"; Filename: \"{{app}}\\{executable}\"");
        if (GetBool(plan, "autoStart", false)) builder.AppendLine($"Name: \"{{userstartup}}\\{appName}\"; Filename: \"{{app}}\\{executable}\"");
        if (sourceKind == "HTTP 服务 staging")
        {
            builder.AppendLine();
            builder.AppendLine("[UninstallDelete]");
            builder.AppendLine("Type: filesandordirs; Name: \"{app}\"");
        }

        var path = Path.Combine(plan.OutputDirectory, $"{plan.ArtifactName}.iss");
        Directory.CreateDirectory(plan.OutputDirectory);
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
        return path;
    }

    private static void AppendOptionalSetup(StringBuilder builder, InnoBuildPlan plan)
    {
        foreach (var pair in new[] { ("setupIconFile", "SetupIconFile"), ("uninstallDisplayIcon", "UninstallDisplayIcon"), ("wizardImageFile", "WizardImageFile"), ("wizardSmallImageFile", "WizardSmallImageFile"), ("licenseFile", "LicenseFile") })
        {
            var value = Get(plan, pair.Item1, string.Empty);
            if (!string.IsNullOrWhiteSpace(value)) builder.AppendLine($"{pair.Item2}={value}");
        }
    }

    private static string FindMainExe(string staging, string artifactName) =>
        Directory.EnumerateFiles(staging, "*.exe", SearchOption.AllDirectories).Select(Path.GetFileName).FirstOrDefault(name => name!.Equals($"{artifactName}.exe", StringComparison.OrdinalIgnoreCase)) ?? artifactName + ".exe";

    private static string Get(InnoBuildPlan plan, string key, string fallback) => plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
    private static bool GetBool(InnoBuildPlan plan, string key, bool fallback) => plan.Parameters.TryGetValue(key, out var value) && bool.TryParse(value?.ToString(), out var parsed) ? parsed : fallback;
}
