namespace Packager.Packaging.Inno;

public sealed class InnoStagingAssembler
{
    public string Assemble(string sourceStagingDirectory, string outputDirectory)
    {
        var target = Path.Combine(outputDirectory, "staging-innosetup");
        if (Directory.Exists(target)) Directory.Delete(target, true);
        CopyDirectory(sourceStagingDirectory, target);
        return target;
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, true);
        }
    }
}
