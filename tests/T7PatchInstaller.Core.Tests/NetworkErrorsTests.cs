using System.Net.Sockets;
using T7PatchInstaller.Core.Services;
using Xunit;

namespace T7PatchInstaller.Core.Tests;

public class NetworkErrorsTests
{
    [Fact]
    public void Describe_ReturnsFriendlyMessage_ForHttpRequestException()
    {
        var ex = new HttpRequestException("No such host is known.", new SocketException(11001));
        Assert.Equal(NetworkErrors.FriendlyMessage, NetworkErrors.Describe(ex));
    }

    [Fact]
    public void Describe_FindsNetworkErrorInsideWrapper()
    {
        var ex = new InvalidOperationException("outer", new HttpRequestException("inner"));
        Assert.Equal(NetworkErrors.FriendlyMessage, NetworkErrors.Describe(ex));
    }

    [Fact]
    public void Describe_TreatsTimeoutAsNetworkError()
    {
        Assert.Equal(NetworkErrors.FriendlyMessage,
            NetworkErrors.Describe(new TaskCanceledException("timed out")));
    }

    [Fact]
    public void Describe_IgnoresUserCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Null(NetworkErrors.Describe(new TaskCanceledException("cancelled", null, cts.Token)));
    }

    [Fact]
    public void Describe_ReturnsNull_ForUnrelatedErrors()
    {
        Assert.Null(NetworkErrors.Describe(new InvalidOperationException("nope")));
    }

    [Fact]
    public void LoggerError_DoesNotShowStackTrace_ForNetworkFailure()
    {
        var lines = new List<string>();
        var previous = Logger.Sink;
        Logger.Sink = (_, msg) => lines.Add(msg);
        try
        {
            Exception ex;
            try { throw new HttpRequestException("No such host is known."); }
            catch (Exception caught) { ex = caught; }

            Logger.Error("Failed to get release information", ex);
        }
        finally
        {
            Logger.Sink = previous;
        }

        Assert.Contains(NetworkErrors.FriendlyMessage, lines);
        Assert.DoesNotContain(lines, l => l.Contains("   at "));
    }
}
