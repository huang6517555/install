using Packager.Core.Models;

namespace Packager.Detector;

public sealed class Detector
{
    public DetectionReport Detect(string projectRoot)
    {
        var root = Path.GetFullPath(projectRoot);
        var candidates = new List<DetectionCandidate>();
        foreach (var language in Enum.GetValues<LanguageId>())
        {
            var candidate = DetectLanguage(root, language);
            if (candidate is not null)
            {
                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
        {
            return new DetectionReport(root, null, Array.Empty<DetectionCandidate>(), 0m, true, "未检测到支持的项目证据，请手动选择语言与入口。" );
        }

        var weakCandidates = candidates.Where(item => item.Evidence.Count > 0 && item.Evidence.All(evidence => !evidence.IsHighWeight)).ToArray();
        var projectScore = candidates.Max(item => item.Score);
        var selected = candidates.OrderByDescending(item => item.Score).First();
        string? reason = null;
        var requiresManual = selected.Score < 0.6m;

        if (weakCandidates.Length > 1)
        {
            var aggregateEvidence = weakCandidates.SelectMany(item => item.Evidence).ToArray();
            var aggregate = ConfidenceAggregator.Calculate(aggregateEvidence, EntryResolution.Multiple);
            projectScore = aggregate.Score;
            requiresManual = true;
            reason = "仅命中弱信号且存在多个语言候选，必须人工确认。";
            selected = selected with { Score = aggregate.Score, RequiresManualConfirmation = true, SelectedEntry = null };
        }
        else if (requiresManual)
        {
            reason = $"置信度 {selected.Score:0.00} 低于 0.60，必须人工确认。";
            selected = selected with { RequiresManualConfirmation = true };
        }

        return new DetectionReport(root, requiresManual ? null : selected, candidates, projectScore, requiresManual, reason);
    }

    private static DetectionCandidate? DetectLanguage(string root, LanguageId language)
    {
        var files = EnumerateRelativeFiles(root);
        var evidence = new List<DetectionEvidence>();
        var framework = HttpFrameworkDetector.Detect(language, root);

        switch (language)
        {
            case LanguageId.Python:
                AddFileSignal(files, "pyproject.toml", "pyproject.toml", 0.45m, true, evidence);
                AddFileSignal(files, "setup.py", "setup.py", 0.45m, true, evidence);
                AddFileSignal(files, "requirements.txt", "requirements.txt", 0.35m, true, evidence);
                AddFileSignal(files, "Pipfile", "Pipfile", 0.35m, true, evidence);
                if (framework.Framework == "FastAPI") AddContentSignal("FastAPI 框架引用", 0.20m, false, files, root, evidence, "fastapi");
                if (framework.Framework == "Django") AddFileSignal(files, "manage.py", "manage.py", 0.20m, false, evidence);
                if (framework.Framework == "Flask") AddContentSignal("Flask 应用构造", 0.20m, false, files, root, evidence, "Flask(__name__");
                if (!evidence.Any(item => item.IsHighWeight) && files.Any(path => path.Equals("app.py", StringComparison.OrdinalIgnoreCase)))
                    evidence.Add(new DetectionEvidence("app.py", 0.20m, false, "app.py", "发现 Python 弱入口线索"));
                break;
            case LanguageId.CSharp:
                AddExtensionSignal(files, ".sln", "解决方案文件", 0.50m, true, evidence);
                AddExtensionSignal(files, ".csproj", "C# 项目文件", 0.50m, true, evidence);
                if (framework.Framework == "ASP.NET Core") AddContentSignal("Microsoft.NET.Sdk.Web", 0.25m, false, files, root, evidence, "Microsoft.NET.Sdk.Web");
                if (files.Any(path => Path.GetFileName(path).Equals("Program.cs", StringComparison.OrdinalIgnoreCase)))
                {
                    evidence.Add(new DetectionEvidence("Program.cs", 0.20m, false, "Program.cs", "发现 C# 程序入口线索"));
                }
                break;
            case LanguageId.C:
                AddFileSignal(files, "CMakeLists.txt", "CMakeLists.txt", 0.50m, true, evidence);
                AddFileSignal(files, "Makefile", "Makefile", 0.50m, true, evidence);
                AddExtensionSignal(files, ".vcxproj", "MSBuild 工程文件", 0.50m, true, evidence);
                if (ContainsText(files, root, "add_executable")) AddContentSignal("add_executable", 0.25m, false, files, root, evidence, "add_executable");
                if (files.Any(path => path.Equals("src/main.c", StringComparison.OrdinalIgnoreCase) || path.Equals("main.c", StringComparison.OrdinalIgnoreCase)))
                {
                    evidence.Add(new DetectionEvidence("main.c", 0.20m, false, files.First(path => path.Equals("src/main.c", StringComparison.OrdinalIgnoreCase) || path.Equals("main.c", StringComparison.OrdinalIgnoreCase)), "发现 C 主函数文件"));
                }
                if (!evidence.Any(item => item.IsHighWeight) &&
                    !evidence.Any(item => item.Signal.Equals("main.c", StringComparison.OrdinalIgnoreCase)) &&
                    files.Any(path => path.Equals("main.c", StringComparison.OrdinalIgnoreCase)))
                {
                    evidence.Add(new DetectionEvidence("main.c", 0.20m, false, "main.c", "发现 C 弱入口线索"));
                }
                break;
            case LanguageId.JavaScriptTypeScript:
                AddFileSignal(files, "package.json", "package.json", 0.50m, true, evidence);
                if (files.Any(path => path.Equals("tsconfig.json", StringComparison.OrdinalIgnoreCase)))
                {
                    evidence.Add(new DetectionEvidence("tsconfig.json", 0.20m, false, "tsconfig.json", "发现 TypeScript 配置"));
                }
                if (HasPackageStartScript(root)) evidence.Add(new DetectionEvidence("package.json scripts.start", 0.30m, false, "package.json", "发现 package.json 的 scripts.start"));
                if (!evidence.Any(item => item.IsHighWeight) && files.Any(path => path.Equals("index.js", StringComparison.OrdinalIgnoreCase)))
                    evidence.Add(new DetectionEvidence("index.js", 0.20m, false, "index.js", "发现 JavaScript 弱入口线索"));
                break;
            case LanguageId.Html:
                AddFileSignal(files, "index.html", "index.html", 0.50m, true, evidence);
                if (Directory.Exists(Path.Combine(root, "dist"))) evidence.Add(new DetectionEvidence("dist/", 0.30m, false, "dist/", "发现静态构建目录"));
                else if (Directory.Exists(Path.Combine(root, "build"))) evidence.Add(new DetectionEvidence("build/", 0.30m, false, "build/", "发现静态构建目录"));
                else if (Directory.Exists(Path.Combine(root, "public"))) evidence.Add(new DetectionEvidence("public/", 0.30m, false, "public/", "发现静态资源目录"));
                if (files.Any(path => Path.GetFileName(path).StartsWith("vite.config.", StringComparison.OrdinalIgnoreCase)))
                {
                    evidence.Add(new DetectionEvidence("vite.config.*", 0.20m, false, files.First(path => Path.GetFileName(path).StartsWith("vite.config.", StringComparison.OrdinalIgnoreCase)), "发现 Vite 静态构建配置"));
                }
                break;
        }

        if (evidence.Count == 0)
        {
            return null;
        }

        var entries = EntryCandidateResolver.GetCandidates(root, language);
        var entryResolution = entries.Count switch
        {
            1 => EntryResolution.Unique,
            > 1 => EntryResolution.Multiple,
            _ => EntryResolution.Unknown
        };
        var score = ConfidenceAggregator.Calculate(evidence, entryResolution).Score;
        var selectedEntry = entries.Count == 1 ? entries[0].Path : null;
        var staticDirectory = language == LanguageId.Html ? StaticDirectoryDetector.Detect(root) : null;
        return new DetectionCandidate(
            language,
            score,
            evidence,
            entries,
            selectedEntry,
            framework.SuggestedPort,
            staticDirectory,
            score < 0.6m || entries.Count != 1);
    }

    private static bool ContainsText(IReadOnlyList<string> files, string root, string text)
    {
        return files.Any(path => ReadText(Path.Combine(root, path)).Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasPackageStartScript(string root)
    {
        var packagePath = Path.Combine(root, "package.json");
        if (!File.Exists(packagePath)) return false;
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(packagePath));
            return document.RootElement.TryGetProperty("scripts", out var scripts) &&
                   scripts.ValueKind == System.Text.Json.JsonValueKind.Object &&
                   scripts.TryGetProperty("start", out _);
        }
        catch
        {
            return false;
        }
    }

    private static void AddContentSignal(string signal, decimal weight, bool high, IReadOnlyList<string> files, string root, List<DetectionEvidence> evidence, string text)
    {
        var source = files.FirstOrDefault(path => ReadText(Path.Combine(root, path)).Contains(text, StringComparison.OrdinalIgnoreCase));
        if (source is not null)
        {
            evidence.Add(new DetectionEvidence(signal, weight, high, source, $"文件内容命中 {text}"));
        }
    }

    private static void AddFileSignal(IReadOnlyList<string> files, string relativePath, string signal, decimal weight, bool high, List<DetectionEvidence> evidence)
    {
        var match = files.FirstOrDefault(path => path.Equals(relativePath, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            evidence.Add(new DetectionEvidence(signal, weight, high, match, "发现匹配文件或目录"));
        }
    }

    private static void AddExtensionSignal(IReadOnlyList<string> files, string extension, string signal, decimal weight, bool high, List<DetectionEvidence> evidence)
    {
        var match = files.FirstOrDefault(path => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            evidence.Add(new DetectionEvidence(signal, weight, high, match, "发现匹配扩展名"));
        }
    }

    private static IReadOnlyList<string> EnumerateRelativeFiles(string root)
    {
        if (!Directory.Exists(root)) return Array.Empty<string>();
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => !IsIgnoredPath(path))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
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

    private static string ReadText(string path)
    {
        try { return File.ReadAllText(path); }
        catch { return string.Empty; }
    }
}
