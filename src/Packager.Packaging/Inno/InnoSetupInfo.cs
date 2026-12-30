namespace Packager.Packaging.Inno;

public sealed record InnoSetupInfo(
    bool IsInstalled,
    string? IsccPath,
    string? CompilerPath,
    string? Version,
    string? InstallGuide)
{
    public static InnoSetupInfo Missing() => new(false, null, null, null, "未检测到 Inno Setup 6，请安装 Inno Setup 并重试。");
}
