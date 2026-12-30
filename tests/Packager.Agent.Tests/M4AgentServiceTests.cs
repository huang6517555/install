using Packager.Agent;

namespace Packager.Agent.Tests;

public sealed class M4AgentServiceTests
{
    [Fact]
    public void DiagnosticsService_ExposesMappedSuggestions()
    {
        var results = new DiagnosticsService().Diagnose("ModuleNotFoundError: missing");
        Assert.Contains(results, item => item.Code == Packager.Core.Diagnostics.DiagnosticCode.PythonModuleNotFound);
    }
}
