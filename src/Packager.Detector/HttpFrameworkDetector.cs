using Packager.Core.Models;

namespace Packager.Detector;

public sealed record FrameworkDetection(string? Framework, int? SuggestedPort, string? StartCommandHint);

public static class HttpFrameworkDetector
{
    public static FrameworkDetection Detect(LanguageId language, string projectRoot)
    {
        var files = Directory.Exists(projectRoot)
            ? Directory.EnumerateFiles(projectRoot, "*", SearchOption.AllDirectories)
                .Where(path => !path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase) &&
                               !path.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase) &&
                               !path.Contains("\\node_modules\\", StringComparison.OrdinalIgnoreCase))
                .ToArray()
            : Array.Empty<string>();

        var text = string.Join("\n", files
            .Where(path => Path.GetExtension(path) is ".py" or ".cs" or ".csproj" or ".js" or ".ts" or ".json" or "")
            .Take(200)
            .Select(path => ReadText(path)));

        return language switch
        {
            LanguageId.Python when text.Contains("fastapi", StringComparison.OrdinalIgnoreCase) =>
                new FrameworkDetection("FastAPI", FindPort(text) ?? 8000, "uvicorn ${MODULE}:app --host ${HOST} --port ${PORT}"),
            LanguageId.Python when text.Contains("django", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(projectRoot, "manage.py")) =>
                new FrameworkDetection("Django", FindPort(text) ?? 8000, "python manage.py runserver ${HOST}:${PORT}"),
            LanguageId.Python when text.Contains("Flask(__name__", StringComparison.OrdinalIgnoreCase) =>
                new FrameworkDetection("Flask", FindPort(text) ?? 5000, "flask --app ${MODULE} run --host ${HOST} --port ${PORT}"),
            LanguageId.CSharp when text.Contains("Microsoft.NET.Sdk.Web", StringComparison.OrdinalIgnoreCase) =>
                new FrameworkDetection("ASP.NET Core", FindPort(text) ?? 5000, "${APP}.exe --urls http://${HOST}:${PORT}"),
            LanguageId.JavaScriptTypeScript when text.Contains("express(", StringComparison.OrdinalIgnoreCase) =>
                new FrameworkDetection("Express", FindPort(text) ?? 3000, "node ${BUNDLE}.js"),
            LanguageId.JavaScriptTypeScript when text.Contains("@nestjs/core", StringComparison.OrdinalIgnoreCase) =>
                new FrameworkDetection("NestJS", FindPort(text) ?? 3000, "node ${BUNDLE}.js"),
            LanguageId.JavaScriptTypeScript when files.Any(path => Path.GetFileName(path).StartsWith("vite.config.", StringComparison.OrdinalIgnoreCase)) =>
                new FrameworkDetection("Vite", FindPort(text) ?? 8080, null),
            LanguageId.Html => new FrameworkDetection("Static HTML", FindPort(text) ?? 8080, null),
            _ => new FrameworkDetection(null, FindPort(text), null)
        };
    }

    private static string ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static int? FindPort(string text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text, @"(?i)(?:port|listen)\s*[:=]\s*[""']?(\d{2,5})");
        return match.Success && int.TryParse(match.Groups[1].Value, out var port) ? port : null;
    }
}
