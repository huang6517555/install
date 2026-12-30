using System.IO.Compression;
using Packager.Builders.Android;
using Packager.Packaging.Android;

namespace Packager.Packaging.Tests;

public sealed class M5ApkPackagingTests
{
    [Fact]
    public void ApkArtifactValidator_ValidatesRequiredEntries()
    {
        var path = Path.Combine(Path.GetTempPath(), $"m5-{Guid.NewGuid():N}.apk");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            archive.CreateEntry("AndroidManifest.xml");
            archive.CreateEntry("classes.dex");
            archive.CreateEntry("assets/public/index.html");
        }
        try
        {
            Assert.True(new ApkArtifactValidator().Validate(path).IsValid);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CapacitorConfigWriter_WritesAppIdNameAndWebDir()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"m5-config-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "capacitor.config.json");
        try
        {
            CapacitorConfigWriter.Write(path, "com.example.demo", "Demo", "www");
            var text = File.ReadAllText(path);
            Assert.Contains("com.example.demo", text);
            Assert.Contains("Demo", text);
            Assert.Contains("www", text);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [Fact]
    public void ApkSigningCommandBuilder_DoesNotExposePassword()
    {
        var command = ApkSigningCommandBuilder.Display("apksigner", "app.apk", "release.jks", "alias");
        Assert.Contains("--ks-pass file:***", command);
        Assert.DoesNotContain("secret", command);
    }
}
