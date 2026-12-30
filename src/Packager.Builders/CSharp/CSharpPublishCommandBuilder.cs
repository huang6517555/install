using Packager.Core.Builders;
using Packager.Core.Models;

namespace Packager.Builders.CSharp;

public sealed class CSharpPublishCommandBuilder
{
    public BuildCommand Create(BuildPlan plan, string projectPath, string stagingDirectory)
    {
        var singleFile = plan.OutputKind == OutputKind.PortableExe;
        var args = new List<string>
        {
            "publish", projectPath, "-c", "Release", "-r", "win-x64",
            "--self-contained", Get(plan, "selfContained", "true"), "-o", stagingDirectory,
            "-p:PublishSingleFile=" + singleFile.ToString().ToLowerInvariant(),
            "-p:IncludeNativeLibrariesForSelfExtract=" + singleFile.ToString().ToLowerInvariant()
        };
        AddProperty(args, plan, "PublishTrimmed");
        AddProperty(args, plan, "PublishReadyToRun");
        AddProperty(args, plan, "PublishAot");
        return new BuildCommand(Get(plan, "dotnetExecutable", "dotnet"), args, plan.Project.ProjectRoot);
    }

    private static void AddProperty(List<string> args, BuildPlan plan, string property)
    {
        if (plan.Parameters.TryGetValue(property, out var value) && value is not null)
            args.Add($"-p:{property}={value.ToString()!.ToLowerInvariant()}");
    }

    private static string Get(BuildPlan plan, string key, string fallback) => plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
}
