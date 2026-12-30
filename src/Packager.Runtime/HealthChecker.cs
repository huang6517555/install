using System.Diagnostics;
using Packager.Core.Runtime;

namespace Packager.Runtime;

public sealed class HealthChecker
{
    private readonly HttpClient _client;

    public HealthChecker(HttpClient? client = null)
    {
        _client = client ?? new HttpClient();
    }

    public async Task<HealthCheckResult> CheckAsync(Uri endpoint, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            using var response = await _client.GetAsync(endpoint, timeoutSource.Token);
            stopwatch.Stop();
            return new HealthCheckResult(response.IsSuccessStatusCode, (int)response.StatusCode, null, stopwatch.Elapsed);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            stopwatch.Stop();
            return new HealthCheckResult(false, null, ex.Message, stopwatch.Elapsed);
        }
    }
}
