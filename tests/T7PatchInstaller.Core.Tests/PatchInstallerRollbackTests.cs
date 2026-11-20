using T7PatchInstaller.Core.Models;
using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Core.Tests;

public sealed class PatchInstallerRollbackTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7PatchInstaller.Tests", Guid.NewGuid().ToString("N"));
    private string Source => Path.Combine(root, "source");
    private string Destination => Path.Combine(root, "game");
    private GameInstall Game => new() { Path = Destination, Type = InstallType.Native, DisplayName = "Test" };

    public PatchInstallerRollbackTests()
    {
        Directory.CreateDirectory(Source);
        Directory.CreateDirectory(Destination);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Partial_copy_failure_recovers_current_destination(bool existing)
    {
        var source = Path.Combine(Source, "patch.txt");
        var destination = Path.Combine(Destination, "patch.txt");
        File.WriteAllText(source, "patch");
        if (existing) File.WriteAllText(destination, "original");
        string? snapshot = null;
        var expected = new IOException("Injected partial write");
        var installer = new PatchInstaller
        {
            CopyFile = (from, to) =>
            {
                if (from == source)
                {
                    File.WriteAllText(to, "partial");
                    throw expected;
                }
                File.Copy(from, to, true);
                if (from == destination) snapshot = to;
            }
        };
        Assert.Same(expected, Assert.Throws<IOException>(() => installer.Install(Game, Source, false, false)));
        if (existing) Assert.Equal("original", File.ReadAllText(destination));
        else Assert.False(File.Exists(destination));
        if (snapshot != null) Assert.False(Directory.Exists(Path.GetDirectoryName(snapshot)!));
    }

    [Fact]
    public void Snapshot_failure_leaves_original_untouched()
    {
        var destination = Path.Combine(Destination, "patch.txt");
        File.WriteAllText(Path.Combine(Source, "patch.txt"), "patch");
        File.WriteAllText(destination, "original");
        var installer = new PatchInstaller
        {
            CopyFile = (_, _) => throw new IOException("Injected snapshot failure")
        };
        Assert.Throws<IOException>(() => installer.Install(Game, Source, false, false));
        Assert.Equal("original", File.ReadAllText(destination));
    }

    [Fact]
    public void Recovery_continues_after_failure_and_preserves_snapshots()
    {
        File.WriteAllText(Path.Combine(Source, "one.txt"), "patch one");
        File.WriteAllText(Path.Combine(Source, "two.txt"), "patch two");
        File.WriteAllText(Path.Combine(Destination, "one.txt"), "original one");
        File.WriteAllText(Path.Combine(Destination, "two.txt"), "original two");
        var snapshots = new List<(string Snapshot, string Destination)>();
        var copies = 0;
        var recoveryAttempts = 0;
        var expected = new IOException("Injected second copy failure");
        var installer = new PatchInstaller
        {
            CopyFile = (from, to) =>
            {
                if (Path.GetDirectoryName(from) == Destination)
                {
                    File.Copy(from, to, true);
                    snapshots.Add((to, from));
                    return;
                }
                if (snapshots.Any(s => s.Snapshot == from))
                {
                    recoveryAttempts++;
                    if (recoveryAttempts == 1) throw new IOException("Injected recovery failure");
                }
                if (Path.GetDirectoryName(from) == Source && ++copies == 2)
                {
                    File.WriteAllText(to, "partial");
                    throw expected;
                }
                File.Copy(from, to, true);
            }
        };
        string? recoveryRoot = null;
        try
        {
            var error = Assert.Throws<AggregateException>(() => installer.Install(Game, Source, false, false));
            recoveryRoot = Assert.IsType<string>(error.Data["RollbackDirectory"]);
            Assert.Same(expected, error.InnerExceptions[0]);
            Assert.Equal(2, recoveryAttempts);
            Assert.Equal(2, error.InnerExceptions.Count);
            Assert.True(Directory.Exists(recoveryRoot));
            Assert.All(snapshots, s => Assert.True(File.Exists(s.Snapshot)));
            var recovered = snapshots[0];
            Assert.Equal(File.ReadAllText(recovered.Snapshot), File.ReadAllText(recovered.Destination));
        }
        finally
        {
            if (recoveryRoot != null && Directory.Exists(recoveryRoot))
                Directory.Delete(recoveryRoot, true);
        }
    }

    [Fact]
    public void Cancellation_after_copy_restores_original_and_removes_new_file()
    {
        File.WriteAllText(Path.Combine(Source, "existing.txt"), "patch");
        File.WriteAllText(Path.Combine(Source, "new.txt"), "patch");
        File.WriteAllText(Path.Combine(Destination, "existing.txt"), "original");
        using var cancellation = new CancellationTokenSource();
        var copies = 0;
        var installer = new PatchInstaller
        {
            CopyFile = (from, to) =>
            {
                File.Copy(from, to, true);
                if (Path.GetDirectoryName(from) == Source && ++copies == 2)
                    cancellation.Cancel();
            }
        };
        Assert.Throws<OperationCanceledException>(() => installer.Install(Game, Source, false, false,
            cancellationToken: cancellation.Token));
        Assert.Equal("original", File.ReadAllText(Path.Combine(Destination, "existing.txt")));
        Assert.False(File.Exists(Path.Combine(Destination, "new.txt")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}
