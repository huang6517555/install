namespace Packager.Core.Diagnostics;

public enum DiagnosticCode
{
    Unknown,
    PythonModuleNotFound,
    PythonFreezeSupportMissing,
    NodeSeaUnsupported,
    NodeNativeAddon,
    CSharpSdkMismatch,
    CMissingDll,
    CLinkerFileMissing,
    InnoMissing,
    PortInUse,
    LauncherResidualProcess,
    ArtifactInvalid,
    RuntimeJsonInvalid
}
