namespace Packager.Builders.CSharp;

public sealed class CSharpProjectResolver
{
    public string Resolve(string projectRoot, string entry)
    {
        var full = Path.GetFullPath(Path.Combine(projectRoot, entry));
        if (full.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) return full;
        if (full.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            var project = Directory.EnumerateFiles(projectRoot, "*.csproj", SearchOption.AllDirectories).FirstOrDefault();
            if (project is not null) return project;
        }
        throw new InvalidOperationException("C# 入口必须是 .csproj 或 .sln。");
    }
}
