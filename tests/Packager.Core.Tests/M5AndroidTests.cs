using Packager.Core.Android;
using Packager.Core.Models;
using Packager.Core.Validation;

namespace Packager.Core.Tests;

public sealed class M5AndroidTests
{
    [Theory]
    [InlineData("7.x", 35)]
    [InlineData("8.x", 36)]
    [InlineData("9.x", 37)]
    public void CapacitorVersionMapsToTargetApi(string version, int api) => Assert.Equal(api, CapacitorVersionMap.TargetApi(version));

    [Theory]
    [InlineData(LanguageId.Html, true)]
    [InlineData(LanguageId.JavaScriptTypeScript, true)]
    [InlineData(LanguageId.Python, false)]
    [InlineData(LanguageId.C, false)]
    [InlineData(LanguageId.CSharp, false)]
    public void AndroidCapabilityMatrix_IsStrict(LanguageId language, bool supported) => Assert.Equal(supported, AndroidCapabilityValidator.IsSupported(language));

    [Fact]
    public void ReleaseSigningIsDerivedFromBuildType()
    {
        var release = ApkSigningPlan.FromBuildType("release", "x.jks", "alias");
        var debug = ApkSigningPlan.FromBuildType("debug", null, null);
        Assert.True(release.RequiresLocalKeystore);
        Assert.False(debug.RequiresLocalKeystore);
    }

    [Fact]
    public void BuildPlanValidatorRejectsPythonApk()
    {
        var plan = new BuildPlan(new ProjectSpec(".", LanguageId.Python, "app.py", null, null, null, 1.0m, Array.Empty<DetectionEvidence>()), OutputKind.AndroidApk, new Dictionary<string, object?>(), ".");
        Assert.False(BuildPlanValidator.Validate(plan).IsValid);
    }
}
