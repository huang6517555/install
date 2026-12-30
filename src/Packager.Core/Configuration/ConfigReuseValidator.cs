using Packager.Core.Models;
using Packager.Core.Validation;

namespace Packager.Core.Configuration;

public sealed class ConfigReuseValidator
{
    public IReadOnlyList<string> Validate(SavedBuildConfig config)
    {
        var errors = new List<string>();
        if (!Directory.Exists(config.ProjectRoot)) errors.Add("项目目录不存在。");
        if (!CapabilityMatrix.IsSupported(config.Language, config.OutputKind)) errors.Add(CapabilityMatrix.GetUnsupportedReason(config.Language, config.OutputKind)!);
        if (config.OutputKind == OutputKind.InnoSetup && config.Parameters.TryGetValue("innoSourceKind", out var source) && !InnoSourceValidator.IsValid(source?.ToString())) errors.Add("Inno 来源非法；APK 无需 PC 安装器。");
        return errors;
    }
}
