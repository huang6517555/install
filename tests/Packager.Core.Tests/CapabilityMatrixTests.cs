using Packager.Core.Models;
using Packager.Core.Validation;

namespace Packager.Core.Tests;

public sealed class CapabilityMatrixTests
{
    [Theory]
    [InlineData(LanguageId.Python, OutputKind.AndroidApk)]
    [InlineData(LanguageId.C, OutputKind.AndroidApk)]
    [InlineData(LanguageId.CSharp, OutputKind.AndroidApk)]
    [InlineData(LanguageId.Html, OutputKind.PortableExe)]
    [InlineData(LanguageId.Html, OutputKind.MultiFileZip)]
    public void UnsupportedCombinations_AreRejected(LanguageId language, OutputKind outputKind)
    {
        Assert.False(CapabilityMatrix.IsSupported(language, outputKind));
    }

    [Fact]
    public void InnoSetup_DoesNotAcceptApkSource()
    {
        var plan = new BuildPlan(
            new ProjectSpec(".", LanguageId.Html, "index.html", null, ".", null, 1.0m, Array.Empty<DetectionEvidence>()),
            OutputKind.InnoSetup,
            new Dictionary<string, object?> { ["innoSourceKind"] = "Android APK staging" },
            ".");

        var result = BuildPlanValidator.Validate(plan);
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "INVALID_INNO_SOURCE");
    }
}
