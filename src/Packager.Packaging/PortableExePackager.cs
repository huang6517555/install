using Packager.Core.Builders;

namespace Packager.Packaging;

public sealed class PortableExePackager
{
    public string Package(StagingResult staging, string outputDirectory, string artifactName)
    {
        var exe = staging.Artifacts.FirstOrDefault(path => path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            ?? Directory.EnumerateFiles(staging.StagingDirectory, "*.exe", SearchOption.AllDirectories).FirstOrDefault()
            ?? throw new FileNotFoundException("未找到便携式 EXE 产物。");
        Directory.CreateDirectory(outputDirectory);
        var target = Path.Combine(outputDirectory, $"{artifactName}.exe");
        File.Copy(exe, target, true);
        return target;
    }
}
