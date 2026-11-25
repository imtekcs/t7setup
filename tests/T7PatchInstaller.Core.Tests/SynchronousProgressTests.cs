using T7PatchInstaller.Core.Services;
using Xunit;

namespace T7PatchInstaller.Core.Tests;

public class SynchronousProgressTests
{
    [Fact]
    public void Report_RunsHandlerImmediatelyOnCallingThread()
    {
        int? handlerThread = null;
        var progress = new SynchronousProgress<int>(_ => handlerThread = Environment.CurrentManagedThreadId);

        progress.Report(1);

        Assert.Equal(Environment.CurrentManagedThreadId, handlerThread);
    }

    [Fact]
    public void Report_DeliversValuesInOrder()
    {
        var seen = new List<int>();
        var progress = new SynchronousProgress<int>(v => seen.Add(v));

        for (var i = 0; i < 100; i++)
            progress.Report(i);

        Assert.Equal(Enumerable.Range(0, 100), seen);
    }

    [Fact]
    public async Task Report_FromManyThreads_NeverRunsHandlersConcurrently()
    {
        var active = 0;
        var overlapped = false;
        var progress = new SynchronousProgress<int>(_ =>
        {
            if (Interlocked.Increment(ref active) > 1) overlapped = true;
            Thread.SpinWait(500);
            Interlocked.Decrement(ref active);
        });

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            Task.Run(() => { for (var i = 0; i < 200; i++) progress.Report(i); })));

        Assert.False(overlapped);
    }
}
