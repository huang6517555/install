using Packager.Core.Builders;
using Packager.Packaging;

namespace Packager.Packaging.Tests;

public sealed class ArtifactValidatorTests
{
    [Fact]
    public void MultiFileZipExcludesBatFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), $"Packager M2 validator {Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "app.exe"), "exe");
            File.WriteAllText(Path.Combine(root, "启动.bat"), "bat");
            var output = Path.Combine(root, "out");
            var zip = new MultiFileZipPackager().Package(new StagingResult(root, Packager.Core.Models.OutputKind.MultiFileZip, Array.Empty<string>(), Array.Empty<Diagnostic>()), output, "test");
            var validation = new ArtifactValidator().ValidateMultiFileZip(zip);
            Assert.True(validation.IsValid);
            using var archive = System.IO.Compression.ZipFile.OpenRead(zip);
            Assert.DoesNotContain(archive.Entries, entry => entry.FullName.EndsWith(".bat", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
