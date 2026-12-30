namespace Packager.Core.Android;

public static class CapacitorVersionMap
{
    public static int TargetApi(string version) => version switch
    {
        "7.x" => 35,
        "8.x" => 36,
        "9.x" => 37,
        _ => throw new ArgumentException($"不支持的 Capacitor 版本：{version}", nameof(version))
    };
}
