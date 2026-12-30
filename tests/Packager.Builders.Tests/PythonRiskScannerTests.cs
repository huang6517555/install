using Packager.Builders.Python;

namespace Packager.Builders.Tests;

public sealed class PythonRiskScannerTests
{
    [Fact]
    public void PythonRisks_ProduceExplicitDiagnostics()
    {
        var root = FindRepositoryRoot();
        var scanner = new PythonRiskScanner();
        var dynamicReport = scanner.Scan(Path.Combine(root, "tests", "samples", "sample-python-dynamic-import"));
        var dataReport = scanner.Scan(Path.Combine(root, "tests", "samples", "sample-python-data-file"));
        var multiprocessingReport = scanner.Scan(Path.Combine(root, "tests", "samples", "sample-python-multiprocessing"));

        Assert.True(dynamicReport.HasDynamicImport);
        Assert.Contains(dynamicReport.Diagnostics, item => item.Code == "PY_DYNAMIC_IMPORT");
        Assert.NotEmpty(dataReport.DataFiles);
        Assert.Contains(dataReport.Diagnostics, item => item.Code == "PY_DATA_FILES");
        Assert.True(multiprocessingReport.HasMultiprocessingWithoutFreezeSupport);
        Assert.Contains(multiprocessingReport.Diagnostics, item => item.Code == "PY_FREEZE_SUPPORT");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Packager.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("找不到仓库根目录。");
    }
}
