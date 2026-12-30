using System.Net;

namespace Packager.Runtime;

public sealed class ReverseProxy
{
    private readonly HttpClient _client = new();

    public async Task ProxyAsync(HttpListenerContext context, Uri upstream, CancellationToken cancellationToken)
    {
        var target = new Uri(upstream, context.Request.Url?.PathAndQuery ?? "/");
        using var request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), target);
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        context.Response.StatusCode = (int)response.StatusCode;
        foreach (var header in response.Headers) context.Response.Headers[header.Key] = string.Join(", ", header.Value);
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        context.Response.ContentLength64 = body.Length;
        await context.Response.OutputStream.WriteAsync(body, cancellationToken);
        context.Response.Close();
    }
}
