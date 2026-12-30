using System.Text.Json;
using Packager.Core.Artifacts;

namespace Packager.Core.Tests;

public sealed class M4ArtifactValidatorTests
{
    [Fact]
    public void RuntimeJsonValidator_ReportsMissingAndInvalidFields()
    {
        var path = Path.Combine(Path.GetTempPath(), $"runtime-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { schemaVersion = 1, port = 70000 }));
        try
        {
            var result = new RuntimeJsonValidator().Validate(path);
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, item => item.Contains("appName", StringComparison.Ordinal));
            Assert.Contains(result.Errors, item => item.Contains("port", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }
}
