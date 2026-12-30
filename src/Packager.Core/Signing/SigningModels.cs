namespace Packager.Core.Signing;

public sealed record SigningRequest(string ArtifactPath, string? CertificatePath, string? ToolPath, string? TimestampServer);
public sealed record SigningResult(bool Succeeded, string Message);

public interface ISigningProvider
{
    Task<SigningResult> SignAsync(SigningRequest request, CancellationToken cancellationToken = default);
}

public sealed class ReservedSigningProvider : ISigningProvider
{
    public Task<SigningResult> SignAsync(SigningRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new SigningResult(false, "签名接口已预留；M4 默认不执行真实签名。"));
}
