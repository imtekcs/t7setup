using T7Setup.Core.Models;
using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class InstallSafetyTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7Setup.InstallSafety", Guid.NewGuid().ToString("N"));
    private string Source => Path.Combine(root, "source");
    private string Destination => Path.Combine(root, "game");
    private GameInstall Game => new() { Path = Destination, Type = InstallType.Native, DisplayName = "Test" };
    private string ManifestPath => Path.Combine(Destination, "T7PatchInstaller.install.json");

    public InstallSafetyTests()
    {
        Directory.CreateDirectory(Source);
        Directory.CreateDirectory(Destination);
    }

    [Fact]
    public void Second_install_over_existing_install_is_refused_without_changes()
    {
        var existing = Path.Combine(Destination, "existing.txt");
        File.WriteAllText(existing, "original");
        File.WriteAllText(Path.Combine(Source, "existing.txt"), "patched");
        var installer = new PatchInstaller();
        installer.Install(Game, Source, true, false);
        var manifestBefore = File.ReadAllText(ManifestPath);
        File.WriteAllText(Path.Combine(Source, "existing.txt"), "patched again");

        Assert.Throws<InvalidOperationException>(() => installer.Install(Game, Source, true, false));

        Assert.Equal("patched", File.ReadAllText(existing));
        Assert.Equal(manifestBefore, File.ReadAllText(ManifestPath));
        Assert.Single(Directory.GetDirectories(Destination, "T7Patch_Backup_*"));

        installer.Uninstall(Game);
        Assert.Equal("original", File.ReadAllText(existing));
    }

    [Fact]
    public void Dry_run_over_existing_install_warns_instead_of_failing()
    {
        File.WriteAllText(Path.Combine(Source, "patch.txt"), "patch");
        var installer = new PatchInstaller();
        installer.Install(Game, Source, false, false);
        var messages = new List<string>();

        installer.Install(Game, Source, false, true, new SynchronousProgress<string>(messages.Add));

        Assert.Contains(messages, m => m.Contains("already has a T7 Setup install record"));
    }

    [Fact]
    public void Failed_backup_snapshot_does_not_leave_an_empty_backup_folder()
    {
        var existing = Path.Combine(Destination, "existing.txt");
        File.WriteAllText(existing, "original");
        File.WriteAllText(Path.Combine(Source, "existing.txt"), "patched");
        var installer = new PatchInstaller
        {
            CopyFile = (from, to) =>
            {
                if (string.Equals(Path.GetFullPath(from), Path.GetFullPath(existing), StringComparison.Ordinal))
                    throw new IOException("Injected snapshot failure");
                File.Copy(from, to, true);
            }
        };

        Assert.Throws<IOException>(() => installer.Install(Game, Source, true, false));

        Assert.Equal("original", File.ReadAllText(existing));
        Assert.Empty(Directory.GetDirectories(Destination, "T7Patch_Backup_*"));
    }

    [Fact]
    public void Install_refuses_destination_below_a_linked_folder()
    {
        var outside = Path.Combine(root, "outside");
        Directory.CreateDirectory(outside);
        Directory.CreateDirectory(Path.Combine(Source, "linked"));
        File.WriteAllText(Path.Combine(Source, "linked", "patch.txt"), "patch");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(Destination, "linked"), outside);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return;
        }

        var failure = Assert.Throws<InvalidDataException>(() =>
            new PatchInstaller().Install(Game, Source, false, false));

        Assert.Contains("link or reparse point", failure.Message);
        Assert.Empty(Directory.GetFileSystemEntries(outside));
        Assert.False(File.Exists(ManifestPath));
    }

    public void Dispose()
    {
        var link = Path.Combine(Destination, "linked");
        if (Directory.Exists(link) && new DirectoryInfo(link).LinkTarget is not null)
            Directory.Delete(link);
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}