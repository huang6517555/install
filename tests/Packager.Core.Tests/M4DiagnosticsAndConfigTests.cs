using Packager.Core.Configuration;
using Packager.Core.Diagnostics;
using Packager.Core.Models;

namespace Packager.Core.Tests;

public sealed class M4DiagnosticsAndConfigTests
{
    [Fact]
    public void DiagnosticMapper_MapsKnownFailuresWithSuggestions()
    {
        var results = new DiagnosticMapper().Map("ModuleNotFoundError: x\nNETSDK1005\n端口已被占用");
        Assert.Contains(results, item => item.Code == DiagnosticCode.PythonModuleNotFound);
        Assert.Contains(results, item => item.Code == DiagnosticCode.CSharpSdkMismatch);
        Assert.Contains(results, item => item.Code == DiagnosticCode.PortInUse);
        Assert.All(results, item => Assert.False(string.IsNullOrWhiteSpace(item.Suggestion)));
    }

    [Fact]
    public void Redactor_RemovesPasswordsAndKsPassPaths()
    {
        var value = SensitiveDataRedactor.Redact("keystorePassword=secret --ks-pass file:C:\\Temp\\password.txt");
        Assert.DoesNotContain("secret", value);
        Assert.DoesNotContain("password.txt", value);
        Assert.Contains("--ks-pass file:***", value);
    }

    [Fact]
    public void BuildConfigSerializer_DoesNotPersistPassword()
    {
        var path = Path.Combine(Path.GetTempPath(), $"Packager M4 config {Guid.NewGuid():N}.json");
        var plan = new BuildPlan(new ProjectSpec("C:\\project", LanguageId.Html, "index.html", 8080, "dist", null, 1.0m, Array.Empty<DetectionEvidence>()), OutputKind.AndroidApk, new Dictionary<string, object?> { ["apkAppName"] = "Demo", ["keystorePassword"] = "secret" }, "C:\\out");
        try
        {
            new BuildConfigSerializer().Save(plan, path);
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("secret", text);
            Assert.DoesNotContain("keystorePassword", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
