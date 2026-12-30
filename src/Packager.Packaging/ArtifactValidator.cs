using System.IO.Compression;
using System.Text.Json;

namespace Packager.Packaging;

public sealed record ArtifactValidationResult(bool IsValid, IReadOnlyList<string> Errors);

public sealed class ArtifactValidator
{
    public ArtifactValidationResult ValidatePortableExe(string path)
    {
        var errors = new List<string>();
        if (!File.Exists(path)) errors.Add("EXE 不存在。");
        else if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) errors.Add("产物不是 EXE。");
        return new ArtifactValidationResult(errors.Count == 0, errors);
    }

    public ArtifactValidationResult ValidateMultiFileZip(string path)
    {
        var errors = new List<string>();
        if (!File.Exists(path))
        {
            errors.Add("ZIP 不存在。");
            return new ArtifactValidationResult(false, errors);
        }
        try
        {
            using var archive = ZipFile.OpenRead(path);
            if (!archive.Entries.Any(entry => entry.FullName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))) errors.Add("ZIP 缺少 EXE。");
            if (archive.Entries.Any(entry => entry.FullName.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))) errors.Add("ZIP（多文件 EXE）不允许包含 .bat。");
        }
        catch (InvalidDataException) { errors.Add("ZIP 结构无效。"); }
        return new ArtifactValidationResult(errors.Count == 0, errors);
    }

    public ArtifactValidationResult ValidateHttpServiceStaging(string stagingDirectory)
    {
        var errors = new List<string>();
        foreach (var file in new[] { "launcher.exe", "runtime.json", "启动.bat", "停止.bat" })
            if (!File.Exists(Path.Combine(stagingDirectory, file))) errors.Add($"缺少 {file}。");
        var runtime = Path.Combine(stagingDirectory, "runtime.json");
        if (File.Exists(runtime))
        {
            try { using var document = JsonDocument.Parse(File.ReadAllText(runtime)); }
            catch (JsonException) { errors.Add("runtime.json 不是有效 JSON。"); }
        }
        return new ArtifactValidationResult(errors.Count == 0, errors);
    }
}
