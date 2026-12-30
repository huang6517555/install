using Packager.Builders.C;
using Packager.Builders.CSharp;
using Packager.Core.Builders;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class CSharpAndCTests
{
    [Fact]
    public void CSharpResolver_RejectsProgramCsAndResolvesProject()
    {
        var resolver = new CSharpProjectResolver();
        var root = Path.Combine(FindRepositoryRoot(), "tests", "samples", "sample-csharp-web");
        Assert.EndsWith("Demo.Web.csproj", resolver.Resolve(root, "Demo.Web.csproj"), StringComparison.OrdinalIgnoreCase);
        Assert.Throws<InvalidOperationException>(() => resolver.Resolve(root, "Program.cs"));
    }

    [Fact]
    public void CSharpPublishCommand_UsesSingleFileOnlyForPortable()
    {
        var root = "C:\\project";
        var plan = new BuildPlan(new ProjectSpec(root, LanguageId.CSharp, "Demo.csproj", null, null, null, 1.0m, Array.Empty<DetectionEvidence>()), OutputKind.PortableExe, new Dictionary<string, object?>(), "C:\\out");
        var command = new CSharpPublishCommandBuilder().Create(plan, "C:\\project\\Demo.csproj", "C:\\out\\staging");
        Assert.Contains("-p:PublishSingleFile=true", command.Arguments);

        plan = plan with { OutputKind = OutputKind.MultiFileZip };
        command = new CSharpPublishCommandBuilder().Create(plan, "C:\\project\\Demo.csproj", "C:\\out\\staging");
        Assert.Contains("-p:PublishSingleFile=false", command.Arguments);
    }

    [Fact]
    public void CClassifier_DistinguishesSingleFileAndCMake()
    {
        var root = FindRepositoryRoot();
        var classifier = new CProjectClassifier();
        Assert.Equal(CProjectKind.SingleFile, classifier.Classify(Path.Combine(root, "tests", "samples", "sample-c-single"), "main.c"));
        Assert.Equal(CProjectKind.CMake, classifier.Classify(Path.Combine(root, "tests", "samples", "sample-c-multi-dll"), "CMakeLists.txt"));
    }

    [Fact]
    public async Task DumpbinMissingBranch_ReturnsExplicitDiagnostic()
    {
        var report = await new DumpbinDependencyScanner().ScanAsync(Path.Combine(FindRepositoryRoot(), "missing.exe"));
        Assert.NotEmpty(report.MissingDlls);
        Assert.Contains("dumpbin", report.MissingDlls[0], StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
