using Packager.Core.Diagnostics;

namespace Packager.Packaging.Android;

public static class ApkSigningCommandBuilder
{
    public static string Display(string apksigner, string apk, string keystore, string alias) =>
        SensitiveDataRedactor.Redact($"{apksigner} sign --ks {keystore} --ks-key-alias {alias} --ks-pass file:C:\\temp\\secret {apk}");
}
