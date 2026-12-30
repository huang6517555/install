using Packager.Core.Models;
using Packager.Core.Parameters;

namespace Packager.Core.Tests;

public sealed class ParameterMetadataLoaderTests
{
    [Fact]
    public void AttachedParameters_LoadWithTenFieldsAndNoHardcodedCount()
    {
        var document = new ParameterMetadataLoader().Load(Path.Combine(FindRepositoryRoot(), "data", "parameters.json"));

        Assert.Equal(10, document.Fields.Count);
        Assert.Equal(125, document.Items.Count);
        Assert.Equal("8.x", document.Items.Single(item => item.ParameterName == "capacitorVersion").NormalizedDefaultValue);
        Assert.Equal(26m, document.Items.Single(item => item.ParameterName == "minSdkVersion").NormalizedDefaultValue);
        Assert.All(document.Items.Where(item => item.ControlType == "select"), item => Assert.Contains("枚举:", item.ValidationRule));
    }

    [Fact]
    public void InvalidItem_MissingFieldStopsLoadingWithEntryDetails()
    {
        var path = Path.Combine(Path.GetTempPath(), $"parameters-invalid-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """
        {"schemaVersion":1,"fields":["language","outputKind","toolOrModule","parameterName","requiredLevel","description","controlType","defaultValue","validationRule","commandMapping"],"items":[{"language":"*","outputKind":"*","toolOrModule":"Common","parameterName":"x","requiredLevel":"可选","description":"x","controlType":"text","defaultValue":"","validationRule":"","extra":"bad"}]}
        """);
        try
        {
            var exception = Assert.Throws<ParameterValidationException>(() => new ParameterMetadataLoader().Load(path));
            Assert.Contains("第 0 项", exception.Message);
            Assert.Contains("多余", exception.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Filter_UsesLanguageAndOutputKindWildcards()
    {
        var document = new ParameterMetadataLoader().Load(Path.Combine(FindRepositoryRoot(), "data", "parameters.json"));
        var fields = ParameterFilter.Filter(document, LanguageId.Html, OutputKind.HttpService);

        Assert.Contains(fields, item => item.ParameterName == "icon");
        Assert.Contains(fields, item => item.ParameterName == "staticDir");
        Assert.DoesNotContain(fields, item => item.ParameterName == "pythonExecutable");
    }

    [Fact]
    public void Tokens_AreResolvedAndAutoDetectionBracketsNeverReachUi()
    {
        var text = TokenResolver.Resolve(
            "<项目目录>|<项目目录名>|<artifactName>|<versionInfo>|<appName>|<自动检测：JDK 21>|%TEMP%|${PORT}",
            new TokenContext("C:\\项目", "项目", "demo", "1.2.3", "演示", "C:\\Java\\jdk-21"));
        Assert.DoesNotContain("<", text);
        Assert.Contains("C:\\Java\\jdk-21", text);
        Assert.Contains("%TEMP%", text);
        Assert.Contains("${PORT}", text);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
