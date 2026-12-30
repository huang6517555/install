namespace Packager.Core.Validation;

public static class InnoSourceValidator
{
    public static bool IsValid(string? value) => value is "HTTP 服务 staging" or "普通 EXE staging";

    public static string ValidateOrThrow(string? value)
    {
        if (!IsValid(value)) throw new InvalidOperationException("Inno Setup 不能以 APK 作为输入；APK 无需 PC 安装器。");
        return value!;
    }
}
