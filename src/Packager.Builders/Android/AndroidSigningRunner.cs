using System.Diagnostics;
using Packager.Core.Diagnostics;

namespace Packager.Builders.Android;

public sealed class AndroidSigningRunner
{
    public async Task<int> SignAsync(string apksignerPath, string apkPath, string keystorePath, string alias, string password, string outputDirectory, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(outputDirectory);
        var passwordFile = Path.Combine(outputDirectory, $".apk-password-{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(passwordFile, password, cancellationToken);
            var info = new ProcessStartInfo { FileName = apksignerPath, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var arg in new[] { "sign", "--ks", keystorePath, "--ks-key-alias", alias, "--ks-pass", $"file:{passwordFile}", apkPath }) info.ArgumentList.Add(arg);
            using var process = Process.Start(info) ?? throw new InvalidOperationException("无法启动 apksigner。");
            await Task.WhenAll(process.StandardOutput.ReadToEndAsync(cancellationToken), process.StandardError.ReadToEndAsync(cancellationToken), process.WaitForExitAsync(cancellationToken));
            return process.ExitCode;
        }
        finally
        {
            try { File.Delete(passwordFile); } catch { }
        }
    }

    public static string RedactedCommand(string apkPath, string keystorePath, string alias) =>
        SensitiveDataRedactor.Redact($"apksigner sign --ks {keystorePath} --ks-key-alias {alias} --ks-pass file:C:\\temporary\\secret --out {apkPath}");
}
