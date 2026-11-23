using System.Text.Json;
using T7PatchInstaller.Core.Models;
using T7PatchInstaller.Core.Services;
using Xunit;

namespace T7PatchInstaller.Core.Tests;

public sealed class RecoverySafetyTests
{
    [Fact]
    public void Uninstall_preserves_overwritten_file_when_backup_copy_is_missing()
    {
        var root = CreateRoot();
        try
        {
            var source = Path.Combine(root, "source");
            var gamePath = Path.Combine(root, "game");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(gamePath);

            var destination = Path.Combine(gamePath, "existing.txt");
            File.WriteAllText(destination, "original");
            File.WriteAllText(Path.Combine(source, "existing.txt"), "patched");

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable recovery test"
            };
            var installer = new PatchInstaller();
            installer.Install(game, source, createBackup: true, dryRun: false);

            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var backupRoot = manifest.RootElement
                .GetProperty("BackupFolder").GetString()!;
            File.Delete(Path.Combine(backupRoot, "existing.txt"));

            // The failure policy may throw or return a failure result.
            // Regardless, missing recovery data must not cause deletion.
            _ = Record.Exception(() => installer.Uninstall(game));

            Assert.True(File.Exists(destination),
                "Uninstall deleted an overwritten file whose backup was missing.");
            Assert.Equal("patched", File.ReadAllText(destination));
            Assert.True(File.Exists(manifestPath),
                "Incomplete recovery must retain the tracking manifest.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Uninstall_does_not_delete_file_outside_game_directory()
    {
        var root = CreateRoot();
        try
        {
            var gamePath = Path.Combine(root, "game");
            Directory.CreateDirectory(gamePath);

            // Outside the fake game, but still inside this disposable fixture.
            var sentinel = Path.Combine(root, "sentinel.txt");
            File.WriteAllText(sentinel, "must survive");

            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(new
            {
                BackupFolder = "",
                Files = new[] { Path.Combine("..", "sentinel.txt") }
            }));

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable recovery test"
            };

            _ = Record.Exception(() => new PatchInstaller().Uninstall(game));

            Assert.True(File.Exists(sentinel),
                "Uninstall deleted a file outside the selected game directory.");
            Assert.Equal("must survive", File.ReadAllText(sentinel));
            Assert.True(File.Exists(manifestPath),
                "Rejected recovery must preserve the manifest for investigation.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateRoot()
    {
        var root = Path.Combine(
            Path.GetTempPath(), "T7PatchInstaller.RecoverySafety",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
