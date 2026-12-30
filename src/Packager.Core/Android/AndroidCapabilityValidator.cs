using Packager.Core.Models;

namespace Packager.Core.Android;

public static class AndroidCapabilityValidator
{
    public static bool IsSupported(LanguageId language) => language is LanguageId.Html or LanguageId.JavaScriptTypeScript;

    public static string? GetReason(LanguageId language) => language switch
    {
        LanguageId.Python => "Python APK 首版不支持，需要 Linux/WSL 原生工具链。",
        LanguageId.C => "C APK 首版不支持，需要 Android NDK 与 Java/Kotlin 壳。",
        LanguageId.CSharp => "C# APK 首版不支持，首版不包含 .NET MAUI Android。",
        _ => null
    };
}
