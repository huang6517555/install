using Packager.Core.Models;

namespace Packager.Core.Parameters;

public static class ParameterFilter
{
    public static IReadOnlyList<ParameterMetadata> Filter(ParameterDocument document, LanguageId language, OutputKind outputKind)
    {
        var languageId = language switch
        {
            LanguageId.Python => "python",
            LanguageId.CSharp => "csharp",
            LanguageId.C => "c",
            LanguageId.JavaScriptTypeScript => "js",
            LanguageId.Html => "html",
            _ => throw new ArgumentOutOfRangeException(nameof(language))
        };
        var kind = outputKind.ToString();
        return document.Items
            .Where(item => (item.Language == "*" || item.Language.Equals(languageId, StringComparison.OrdinalIgnoreCase)) &&
                           (item.OutputKind == "*" || item.OutputKind.Equals(kind, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }
}
