using Packager.Builders.Python;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class PyInstallerCommandBuilderTests
{
    [Fact]
    public void PortablePython_UsesOneFile()
    {
        var plan = Plan(OutputKind.PortableExe, new Dictionary<string, object?> { ["artifactName"] = "demo" });
        var command = new PyInstallerCommandBuilder().Create(plan, "C:\\staging");
        Assert.Contains("--onefile", command.Arguments);
        Assert.DoesNotContain("--onedir", command.Arguments);
    }

    [Fact]
    public void HttpPython_UsesOneDirAndCarriesExplicitOptions()
    {
        var plan = Plan(OutputKind.HttpService, new Dictionary<string, object?>
        {
            ["hiddenImports"] = "a\nb",
            ["addData"] = "assets;assets"
        });
        var command = new PyInstallerCommandBuilder().Create(plan, "C:\\staging");
        Assert.Contains("--onedir", command.Arguments);
        Assert.Equal(2, command.Arguments.Count(item => item == "--hidden-import"));
        Assert.Contains("assets;assets", command.Arguments);
    }

    private static BuildPlan Plan(OutputKind kind, IReadOnlyDictionary<string, object?> parameters) =>
        new(new ProjectSpec("C:\\project", LanguageId.Python, "app.py", null, null, null, 1.0m, Array.Empty<DetectionEvidence>()), kind, parameters, "C:\\out");
}
