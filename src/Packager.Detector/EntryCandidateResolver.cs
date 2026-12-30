using Packager.Core.Models;

namespace Packager.Detector;

public static class EntryCandidateResolver
{
    public static IReadOnlyList<EntryCandidate> GetCandidates(string projectRoot, LanguageId language)
    {
        var files = EnumerateRelativeFiles(projectRoot);
        return language switch
        {
            LanguageId.Python => files
                .Where(path => path.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
                .Select(path => new EntryCandidate(path, "Python 文件"))
                .ToArray(),
            LanguageId.CSharp => files
                .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
                .Select(path => new EntryCandidate(path, path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ? "解决方案" : "项目文件"))
                .ToArray(),
            LanguageId.C => GetCEntries(files),
            LanguageId.JavaScriptTypeScript => GetJavaScriptEntries(files),
            LanguageId.Html => GetHtmlCandidates(projectRoot, files),
            _ => Array.Empty<EntryCandidate>()
        };
    }

    private static IReadOnlyList<EntryCandidate> GetCEntries(IReadOnlyList<string> files)
    {
        var project = files.FirstOrDefault(path => path.Equals("CMakeLists.txt", StringComparison.OrdinalIgnoreCase) ||
                                                   path.EndsWith("Makefile", StringComparison.OrdinalIgnoreCase) ||
                                                   path.EndsWith(".vcxproj", StringComparison.OrdinalIgnoreCase));
        if (project is not null)
        {
            return new[] { new EntryCandidate(project, "C 工程文件", true) };
        }

        return files
            .Where(path => path.EndsWith(".c", StringComparison.OrdinalIgnoreCase))
            .Select(path => new EntryCandidate(path, "C 单文件"))
            .ToArray();
    }

    private static IReadOnlyList<EntryCandidate> GetJavaScriptEntries(IReadOnlyList<string> files)
    {
        var package = files.FirstOrDefault(path => path.Equals("package.json", StringComparison.OrdinalIgnoreCase));
        if (package is not null)
        {
            return new[] { new EntryCandidate(package, "Node 项目清单", true) };
        }

        return files
            .Where(path => path.EndsWith(".ts", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".mjs", StringComparison.OrdinalIgnoreCase))
            .Select(path => new EntryCandidate(path, "JavaScript/TypeScript 文件"))
            .ToArray();
    }

    private static IReadOnlyList<EntryCandidate> GetHtmlCandidates(string projectRoot, IReadOnlyList<string> files)
    {
        foreach (var directory in new[] { "dist", "build", "public" })
        {
            var full = Path.Combine(projectRoot, directory);
            if (Directory.Exists(full) && File.Exists(Path.Combine(full, "index.html")))
            {
                return new[] { new EntryCandidate(directory, "静态目录", true) };
            }
        }

        if (files.Any(path => path.Equals("index.html", StringComparison.OrdinalIgnoreCase)))
        {
            return new[] { new EntryCandidate("index.html", "HTML 入口", true) };
        }

        return Array.Empty<EntryCandidate>();
    }

    private static IReadOnlyList<string> EnumerateRelativeFiles(string projectRoot)
    {
        if (!Directory.Exists(projectRoot))
        {
            return Array.Empty<string>();
        }

        return Directory.EnumerateFiles(projectRoot, "*", SearchOption.AllDirectories)
            .Where(path => !IsIgnoredPath(path))
            .Select(path => Path.GetRelativePath(projectRoot, path).Replace('\\', '/'))
            .ToArray();
    }

    private static bool IsIgnoredPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        return normalized.Contains("/.git/", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("/node_modules/", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("/__pycache__/", StringComparison.OrdinalIgnoreCase);
    }
}
