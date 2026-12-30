using Packager.Core.Logging;
using Packager.Core.Signing;

namespace Packager.Packaging.Tests;

public sealed class M4LoggingAndSigningTests
{
    [Fact]
    public void BuildLogExporter_WritesJsonlAndMarkdownWithRedaction()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"Packager M4 logs {Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var document = new BuildLogDocument("build-1", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, new[] { new BuildLogEntry(DateTimeOffset.UtcNow, "sign", "info", "--ks-pass file:C:\\secret", "keystorePassword=secret", 95) });
            new BuildLogExporter().Export(document, directory);
            var jsonl = File.ReadAllText(Path.Combine(directory, "build-1.jsonl"));
            var markdown = File.ReadAllText(Path.Combine(directory, "build-1.md"));
            Assert.DoesNotContain("secret", jsonl);
            Assert.DoesNotContain("secret", markdown);
            Assert.Contains("build-1", markdown);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task ReservedSigningProvider_DoesNotSignByDefault()
    {
        var result = await new ReservedSigningProvider().SignAsync(new SigningRequest("x.exe", null, null, null));
        Assert.False(result.Succeeded);
        Assert.Contains("预留", result.Message);
    }
}
