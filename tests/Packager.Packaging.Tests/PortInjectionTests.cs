using Packager.Runtime;

namespace Packager.Packaging.Tests;

public sealed class PortInjectionTests
{
    [Fact]
    public void TokensAreInjectedDirectly()
    {
        var result = new PortInjector().Inject("app.exe", new[] { "--host", "${HOST}", "--port", "${PORT}" }, 8123);
        Assert.True(result.Injected);
        Assert.Equal("8123", result.Arguments[^1]);
        Assert.False(result.RequiresReverseProxy);
    }

    [Fact]
    public void MissingTokensCauseLoopbackProxyFallback()
    {
        var result = new PortInjector().Inject("app.exe", Array.Empty<string>(), 8123);
        Assert.False(result.Injected);
        Assert.True(result.RequiresReverseProxy);
        Assert.Equal("127.0.0.1", result.UpstreamHost);
        Assert.NotNull(result.UpstreamPort);
        Assert.InRange(result.UpstreamPort!.Value, 1, 65535);
    }
}
