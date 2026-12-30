using Packager.Core.Diagnostics;

namespace Packager.Builders.Diagnostics;

public sealed class ExternalToolDiagnosticMapper
{
    private readonly DiagnosticMapper _mapper = new();

    public IReadOnlyList<DiagnosticResult> Map(string rawOutput) => _mapper.Map(rawOutput);
}
