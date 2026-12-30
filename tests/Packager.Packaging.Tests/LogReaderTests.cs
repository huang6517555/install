using System.Text;
using Packager.Runtime;

namespace Packager.Packaging.Tests;

public sealed class LogReaderTests
{
    [Fact]
    public void Decode_PrefersUtf8AndFallsBackToGbk()
    {
        var utf8 = Encoding.UTF8.GetBytes("中文日志");
        Assert.Equal("中文日志", LogReader.Decode(utf8));

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var gbk = Encoding.GetEncoding(936).GetBytes("中文日志");
        Assert.Equal("中文日志", LogReader.Decode(gbk));
    }
}
