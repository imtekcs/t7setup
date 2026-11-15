using T7PatchInstaller.Core.Models;
using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Core.Tests;

public sealed class PatchInstallerTests
{
    [Fact]
    public void Plan_marks_existing_files_as_overwrites()
    {
        var root = CreateTempDirectory();
        try
        {
            var source = Path.Combine(root, "source");
            var destination = Path.Combine(root, "destination");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(destination);
            File.WriteAllText(Path.Combine(source, "new.txt"), "new");
            File.WriteAllText(Path.Combine(destination, "new.txt"), "old");

            var plan = new PatchInstaller().Plan(source, destination);

            var file = Assert.Single(plan);
            Assert.Equal("new.txt", file.RelativePath);
            Assert.True(file.WillOverwrite);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Dry_run_does_not_modify_destination()
    {
        var root = CreateTempDirectory();
        try
        {
            var source = Path.Combine(root, "source");
            var destination = Path.Combine(root, "destination");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(destination);
            File.WriteAllText(Path.Combine(source, "patch.txt"), "patched");

            var game = new GameInstall
            {
                Path = destination,
                Type = InstallType.Native,
                DisplayName = "Test"
            };

            new PatchInstaller().Install(game, source, createBackup: true, dryRun: true);

            Assert.False(File.Exists(Path.Combine(destination, "patch.txt")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Cancelled_install_does_not_modify_destination()
    {
        var root = CreateTempDirectory();
        try
        {
            var source = Path.Combine(root, "source");
            var destination = Path.Combine(root, "destination");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(destination);
            File.WriteAllText(Path.Combine(source, "patch.txt"), "patched");

            var game = new GameInstall
            {
                Path = destination,
                Type = InstallType.Native,
                DisplayName = "Test"
            };
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                new PatchInstaller().Install(
                    game,
                    source,
                    createBackup: true,
                    dryRun: false,
                    cancellationToken: cancellation.Token));
            Assert.False(File.Exists(Path.Combine(destination, "patch.txt")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "T7PatchInstaller.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
