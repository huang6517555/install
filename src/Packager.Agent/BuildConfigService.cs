using Packager.Core.Configuration;
using Packager.Core.Models;

namespace Packager.Agent;

public sealed class BuildConfigService
{
    private readonly BuildConfigSerializer _serializer = new();
    private readonly ConfigReuseValidator _validator = new();

    public void Save(BuildPlan plan, string path) => _serializer.Save(plan, path);

    public (SavedBuildConfig Config, IReadOnlyList<string> Errors) LoadAndValidate(string path)
    {
        var config = _serializer.Load(path);
        return (config, _validator.Validate(config));
    }
}
