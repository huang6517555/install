using System.Text;
using Packager.Packaging;

namespace Packager.Packaging.Tests;

public sealed class BatchScriptTests
{
    [Fact]
    public void Scripts_UseUtf8CodePageQuotedScriptDirectoryAndRuntimeConfig()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"Packager M1 scripts {Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var start = Path.Combine(directory, "启动.bat");
            var stop = Path.Combine(directory, "停止.bat");
            BatchScriptWriter.WriteStart(start);
            BatchScriptWriter.WriteStop(stop);
            var startText = File.ReadAllText(start, Encoding.UTF8);
            var stopText = File.ReadAllText(stop, Encoding.UTF8);
            Assert.Contains("chcp 65001", startText);
            Assert.Contains("%~dp0launcher.exe", startText);
            Assert.Contains("%~dp0runtime.json", startText);
            Assert.Contains("chcp 65001", stopText);
            Assert.Contains("--stop", stopText);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
