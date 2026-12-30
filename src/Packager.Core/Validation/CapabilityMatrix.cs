using Packager.Core.Models;

namespace Packager.Core.Validation;

public static class CapabilityMatrix
{
    public static bool IsSupported(LanguageId language, OutputKind outputKind) =>
        (language, outputKind) switch
        {
            (LanguageId.Html, OutputKind.PortableExe) => false,
            (LanguageId.Html, OutputKind.MultiFileZip) => false,
            (LanguageId.Python, OutputKind.AndroidApk) => false,
            (LanguageId.C, OutputKind.AndroidApk) => false,
            (LanguageId.CSharp, OutputKind.AndroidApk) => false,
            _ => true
        };

    public static string? GetUnsupportedReason(LanguageId language, OutputKind outputKind) =>
        (language, outputKind) switch
        {
            (LanguageId.Html, OutputKind.PortableExe) => "HTML 没有可编译业务程序，便携式 EXE 不适用。",
            (LanguageId.Html, OutputKind.MultiFileZip) => "HTML 没有可编译业务程序，ZIP（多文件 EXE）不适用。",
            (LanguageId.Python, OutputKind.AndroidApk) => "Python APK 首版不支持，需要 Linux/WSL 原生工具链。",
            (LanguageId.C, OutputKind.AndroidApk) => "C APK 首版不支持，需要 Android NDK 与 Java/Kotlin 壳。",
            (LanguageId.CSharp, OutputKind.AndroidApk) => "C# APK 首版不支持，首版不包含 .NET MAUI Android。",
            _ => null
        };

    public static bool IsValidInnoSource(string? source) =>
        source is "HTTP 服务 staging" or "普通 EXE staging";
}
