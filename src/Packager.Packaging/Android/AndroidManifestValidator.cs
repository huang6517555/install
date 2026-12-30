namespace Packager.Packaging.Android;

public sealed class AndroidManifestValidator
{
    public IReadOnlyList<string> Validate(string manifestPath, string appId, string appName)
    {
        var errors = new List<string>();
        if (!File.Exists(manifestPath)) return new[] { "AndroidManifest.xml 不存在。" };
        var text = File.ReadAllText(manifestPath);
        if (!text.Contains(appId, StringComparison.Ordinal)) errors.Add("Manifest 包名与参数不一致。");
        if (!text.Contains(appName, StringComparison.Ordinal)) errors.Add("Manifest 应用名与参数不一致。");
        return errors;
    }
}
