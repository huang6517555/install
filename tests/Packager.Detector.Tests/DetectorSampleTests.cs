using Packager.Core.Models;
using Packager.Detector;

namespace Packager.Detector.Tests;

public sealed class DetectorSampleTests
{
    private readonly Detector _detector = new();

    [Theory]
    [InlineData("sample-python-fastapi", LanguageId.Python, 1.0, "app.py", 8000)]
    [InlineData("sample-csharp-web", LanguageId.CSharp, 1.0, "Demo.Web.csproj", 5000)]
    [InlineData("sample-c-cmake", LanguageId.C, 1.0, "CMakeLists.txt", null)]
    [InlineData("sample-js-express", LanguageId.JavaScriptTypeScript, 1.0, "package.json", 3000)]
    [InlineData("sample-html-vite", LanguageId.Html, 1.0, "dist", 8080)]
    public void BaselineSamples_MatchExpectedResults(string sample, LanguageId language, double score, string entry, int? port)
    {
        var report = _detector.Detect(Path.Combine(FindRepositoryRoot(), "tests", "samples", sample));

        Assert.False(report.RequiresManualConfirmation);
        Assert.NotNull(report.Selected);
        Assert.Equal(language, report.Selected!.Language);
        Assert.Equal((decimal)score, report.OverallScore);
        Assert.Equal(entry, report.Selected.SelectedEntry);
        Assert.Equal(port, report.Selected.SuggestedPort);
    }

    [Fact]
    public void AmbiguousSample_IsExactlyPointFiveAndRequiresConfirmation()
    {
        var report = _detector.Detect(Path.Combine(FindRepositoryRoot(), "tests", "samples", "sample-ambiguous"));

        Assert.True(report.RequiresManualConfirmation);
        Assert.Null(report.Selected);
        Assert.Equal(0.50m, report.OverallScore);
        Assert.Contains("人工确认", report.ConfirmationReason);
        Assert.Equal(3, report.Candidates.Count);
    }

    [Fact]
    public void LanguageSwitch_RefreshesFilteredEntryCandidates()
    {
        var root = Path.Combine(FindRepositoryRoot(), "tests", "samples", "sample-ambiguous");
        Assert.Equal(new[] { "app.py" }, EntryCandidateResolver.GetCandidates(root, LanguageId.Python).Select(item => item.Path));
        Assert.Equal(new[] { "index.js" }, EntryCandidateResolver.GetCandidates(root, LanguageId.JavaScriptTypeScript).Select(item => item.Path));
        Assert.Equal(new[] { "main.c" }, EntryCandidateResolver.GetCandidates(root, LanguageId.C).Select(item => item.Path));
        Assert.Empty(EntryCandidateResolver.GetCandidates(root, LanguageId.CSharp));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
