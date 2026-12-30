using Packager.Core.Diagnostics;

namespace Packager.Agent;

public sealed class DiagnosticsService
{
    private readonly DiagnosticMapper _mapper = new();

    public IReadOnlyList<DiagnosticResult> Diagnose(string rawLog) => _mapper.Map(rawLog);
}
