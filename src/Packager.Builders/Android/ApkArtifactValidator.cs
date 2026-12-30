using System.IO.Compression;
using Packager.Core.Artifacts;

namespace Packager.Builders.Android;

public sealed class ApkArtifactValidator
{
    public ArtifactValidationReport Validate(string apkPath)
    {
        var errors = new List<string>();
        if (!File.Exists(apkPath)) return new ArtifactValidationReport(false, new[] { "APK 不存在。" }, Array.Empty<string>());
        try
        {
            using var archive = ZipFile.OpenRead(apkPath);
            foreach (var required in new[] { "AndroidManifest.xml", "classes.dex" })
                if (!archive.Entries.Any(entry => entry.FullName.Equals(required, StringComparison.OrdinalIgnoreCase))) errors.Add($"APK 缺少 {required}。");
            if (!archive.Entries.Any(entry => entry.FullName.StartsWith("assets/", StringComparison.OrdinalIgnoreCase))) errors.Add("APK 缺少 Web 资源 assets。");
        }
        catch (InvalidDataException) { errors.Add("APK 不是有效 ZIP。"); }
        return new ArtifactValidationReport(errors.Count == 0, errors, Array.Empty<string>(), new ArtifactInspection(apkPath, "apk", new FileInfo(apkPath).Length, true, Array.Empty<string>()));
    }
}
