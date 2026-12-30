using Packager.Core.Builders;
using Packager.Core.Models;

namespace Packager.Builders.Python;

public sealed class PyInstallerCommandBuilder
{
    public BuildCommand Create(BuildPlan plan, string stagingDirectory)
    {
        var entry = plan.Project.EntryOrMainFile;
        var name = Get(plan, "artifactName", Path.GetFileNameWithoutExtension(entry));
        var oneFile = plan.OutputKind == OutputKind.PortableExe;
        var arguments = new List<string>
        {
            "-m", "PyInstaller", "--noconfirm", "--clean",
            oneFile ? "--onefile" : "--onedir",
            "--name", name,
            "--distpath", stagingDirectory,
            "--workpath", Path.Combine(stagingDirectory, ".pyinstaller-work"),
            "--specpath", Path.Combine(stagingDirectory, ".pyinstaller-spec")
        };
        AddParameterList(arguments, plan, "hiddenImports", "--hidden-import");
        AddParameterList(arguments, plan, "addData", "--add-data");
        AddParameterList(arguments, plan, "collectAll", "--collect-all");
        arguments.Add(entry);
        return new BuildCommand(Get(plan, "pythonExecutable", "python"), arguments, plan.Project.ProjectRoot);
    }

    private static void AddParameterList(List<string> arguments, BuildPlan plan, string key, string switchName)
    {
        if (!plan.Parameters.TryGetValue(key, out var value)) return;
        foreach (var item in value?.ToString()?.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>())
        {
            arguments.Add(switchName);
            arguments.Add(item);
        }
    }

    private static string Get(BuildPlan plan, string key, string fallback) =>
        plan.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString()) ? value.ToString()! : fallback;
}
