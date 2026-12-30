using Packager.Core.Logging;

namespace Packager.Agent;

public sealed class BuildLogService
{
    private readonly BuildLogExporter _exporter = new();

    public void Export(BuildLogDocument document, string directory) => _exporter.Export(document, directory);
}
