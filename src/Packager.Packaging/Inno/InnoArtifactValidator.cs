using System.IO.Compression;

namespace Packager.Packaging.Inno;

public sealed class InnoArtifactValidator
{
    public bool ValidateSetup(string setupPath) => File.Exists(setupPath) && setupPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<string> ValidateSourceStructure(string stagingDirectory, string sourceKind)
    {
        var errors = new List<string>();
        if (sourceKind == "HTTP 服务 staging")
        {
            foreach (var file in new[] { "launcher.exe", "runtime.json", "启动.bat", "停止.bat" })
                if (!File.Exists(Path.Combine(stagingDirectory, file))) errors.Add($"HTTP 来源缺少 {file}。");
        }
        else if (!Directory.EnumerateFiles(stagingDirectory, "*.exe", SearchOption.AllDirectories).Any())
        {
            errors.Add("普通 EXE 来源缺少主 EXE。");
        }
        return errors;
    }
}
