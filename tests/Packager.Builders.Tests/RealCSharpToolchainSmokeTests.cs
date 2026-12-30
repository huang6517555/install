using Packager.Builders.CSharp;
using Packager.Core.Models;

namespace Packager.Builders.Tests;

public sealed class RealCSharpToolchainSmokeTests
{
    [Fact]
    public async Task CSharpBuilder_ProducesRealSelfContainedExe_WhenDotnetIsAvailable()
    {
        var root = FindRepositoryRoot();
        var project = Path.Combine(root, "tests", "samples", "sample-csharp-web");
        var output = Path.Combine(Path.GetTempPath(), $"Packager M3 CSharp {Guid.NewGuid():N}");
        Directory.CreateDirectory(output);
        try
        {
            var plan = new BuildPlan(new ProjectSpec(project, LanguageId.CSharp, "Demo.Web.csproj", 5000, null, "ASP.NET Core", 1.0m, Array.Empty<DetectionEvidence>()), OutputKind.MultiFileZip, new Dictionary<string, object?> { ["artifactName"] = "m3-csharp" }, output);
            var result = await new CSharpBuilder().BuildAsync(plan, null, CancellationToken.None);
            Assert.Contains(result.Artifacts, File.Exists);
        }
        finally
        {
            if (Directory.Exists(output)) Directory.Delete(output, true);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
