using System.Net;
using System.Text;

namespace Packager.Runtime;

public sealed class StaticFileServer
{
    private readonly HttpListener _listener = new();
    private readonly string _root;
    private readonly bool _spaFallback;
    private readonly Action<string> _log;

    public StaticFileServer(string host, int port, string root, bool spaFallback, Action<string> log)
    {
        _root = Path.GetFullPath(root);
        _spaFallback = spaFallback;
        _log = log;
        var listenerHost = host is "0.0.0.0" or "*" ? "+" : host;
        _listener.Prefixes.Add($"http://{listenerHost}:{port}/");
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _listener.Start();
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
                _ = Task.Run(() => HandleAsync(context), cancellationToken);
            }
        }
        finally
        {
            _listener.Stop();
            _listener.Close();
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        var relative = Uri.UnescapeDataString(context.Request.Url?.AbsolutePath.TrimStart('/') ?? string.Empty)
            .Replace('/', Path.DirectorySeparatorChar);
        var candidate = Path.GetFullPath(Path.Combine(_root, relative));
        if (!candidate.StartsWith(_root, StringComparison.OrdinalIgnoreCase))
        {
            await WriteAsync(context, 403, "Forbidden", "text/plain; charset=utf-8");
            return;
        }

        if (Directory.Exists(candidate)) candidate = Path.Combine(candidate, "index.html");
        if (!File.Exists(candidate) && _spaFallback) candidate = Path.Combine(_root, "index.html");
        if (!File.Exists(candidate))
        {
            await WriteAsync(context, 404, "Not Found", "text/plain; charset=utf-8");
            return;
        }

        var bytes = await File.ReadAllBytesAsync(candidate);
        context.Response.StatusCode = 200;
        context.Response.ContentType = GetContentType(Path.GetExtension(candidate));
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes);
        context.Response.Close();
        _log($"{context.Request.HttpMethod} {context.Request.Url?.AbsolutePath} 200");
    }

    private static async Task WriteAsync(HttpListenerContext context, int status, string text, string contentType)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        context.Response.StatusCode = status;
        context.Response.ContentType = contentType;
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes);
        context.Response.Close();
    }

    private static string GetContentType(string extension) => extension.ToLowerInvariant() switch
    {
        ".html" or ".htm" => "text/html; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".js" or ".mjs" => "text/javascript; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".ico" => "image/x-icon",
        ".woff" => "font/woff",
        ".woff2" => "font/woff2",
        _ => "application/octet-stream"
    };
}
