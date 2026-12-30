using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.Versioning;

namespace Packager.Packaging.Inno;

[SupportedOSPlatform("windows")]
public sealed class InnoSetupDetector
{
    public InnoSetupInfo Detect()
    {
        var candidates = new List<string>();
        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        candidates.AddRange(path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(directory => Path.Combine(directory, "ISCC.exe")));
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Inno Setup 6", "ISCC.exe"));
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Inno Setup 6", "ISCC.exe"));
        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Inno Setup 6_is1");
                var location = key?.GetValue("InstallLocation")?.ToString();
                if (!string.IsNullOrWhiteSpace(location)) candidates.Add(Path.Combine(location, "ISCC.exe"));
            }
            catch { }
        }

        var iscc = candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists);
        if (iscc is null) return InnoSetupInfo.Missing();
        var compiler = Path.Combine(Path.GetDirectoryName(iscc)!, "Compil32.exe");
        string? version = null;
        try
        {
            var info = FileVersionInfo.GetVersionInfo(iscc);
            version = info.FileVersion;
        }
        catch { }
        return new InnoSetupInfo(true, iscc, File.Exists(compiler) ? compiler : null, version, null);
    }
}
