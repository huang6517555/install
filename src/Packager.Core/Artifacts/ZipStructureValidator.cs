using System.IO.Compression;

namespace Packager.Core.Artifacts;

public sealed class ZipStructureValidator
{
    public ArtifactValidationReport Validate(string path, bool allowBat, bool requireRuntimeFiles = false)
    {
        var errors = new List<string>();
        var entries = new List<string>();
        if (!File.Exists(path)) return new ArtifactValidationReport(false, new[] { "ZIP 不存在。" }, Array.Empty<string>());
        try
        {
            using var archive = ZipFile.OpenRead(path);
            entries.AddRange(archive.Entries.Select(entry => entry.FullName));
            if (!entries.Any(entry => entry.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))) errors.Add("ZIP 缺少 EXE 入口。");
            if (!allowBat && entries.Any(entry => entry.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))) errors.Add("该 ZIP 不允许包含 .bat。");
            if (requireRuntimeFiles)
                foreach (var required in new[] { "launcher.exe", "runtime.json", "启动.bat", "停止.bat" })
                    if (!entries.Any(entry => entry.Equals(required, StringComparison.OrdinalIgnoreCase))) errors.Add($"HTTP ZIP 缺少 {required}。");
        }
        catch (InvalidDataException) { errors.Add("ZIP 结构无效。"); }
        return new ArtifactValidationReport(errors.Count == 0, errors, Array.Empty<string>(), new ArtifactInspection(path, "zip", new FileInfo(path).Length, true, entries));
    }
}
