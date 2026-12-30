using System.Diagnostics;

namespace Packager.Packaging.Inno;

public sealed class InnoEditorLauncher
{
    public bool Open(InnoSetupInfo info, string issPath)
    {
        if (string.IsNullOrWhiteSpace(info.CompilerPath) || !File.Exists(info.CompilerPath)) return false;
        Process.Start(new ProcessStartInfo
        {
            FileName = info.CompilerPath,
            ArgumentList = { issPath },
            UseShellExecute = true
        });
        return true;
    }
}
