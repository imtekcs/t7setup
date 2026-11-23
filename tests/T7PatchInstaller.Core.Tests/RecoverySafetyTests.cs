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
                Files = new[] { Path.Combine("..", "sentinel.txt") },
                Version = 2,
                BackedUpFiles = Array.Empty<string>(),
                OverwrittenFiles = Array.Empty<string>()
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normal_recovery_restores_original(bool uninstall)
    {
        var root = CreateRoot();
        try
        {
            var source = Path.Combine(root, "source");
            var gamePath = Path.Combine(root, "game");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(gamePath);

            var original = Path.Combine(gamePath, "existing.txt");
            var added = Path.Combine(gamePath, "new.txt");
            var unrelated = Path.Combine(gamePath, "unrelated.txt");
            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");

            File.WriteAllText(original, "original");
            File.WriteAllText(unrelated, "keep");
            File.WriteAllText(Path.Combine(source, "existing.txt"), "patched");
            File.WriteAllText(Path.Combine(source, "new.txt"), "new patch file");

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable normal recovery test"
            };

            var installer = new PatchInstaller();
            installer.Install(game, source, createBackup: true, dryRun: false);

            Assert.Equal("patched", File.ReadAllText(original));
            Assert.True(File.Exists(added));

            using (var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)))
            {
                Assert.Equal(2, manifest.RootElement.GetProperty("Version").GetInt32());
                var backedUp = manifest.RootElement.GetProperty("BackedUpFiles")
                    .EnumerateArray().Select(entry => entry.GetString()).ToArray();
                Assert.Equal("existing.txt", Assert.Single(backedUp));
            }

            if (uninstall)
            {
                installer.Uninstall(game);
                Assert.False(File.Exists(added));
                Assert.False(File.Exists(manifestPath));
            }
            else
            {
                Assert.True(installer.RestoreLatestBackup(gamePath));
                Assert.Equal("new patch file", File.ReadAllText(added));
                Assert.True(File.Exists(manifestPath));
            }

            Assert.Equal("original", File.ReadAllText(original));
            Assert.Equal("keep", File.ReadAllText(unrelated));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Legacy_recovery_requires_complete_backups(
        bool uninstall, bool complete)
    {
        var root = CreateRoot();
        try
        {
            var gamePath = Path.Combine(root, "game");
            var backup = Path.Combine(gamePath, "T7Patch_Backup_legacy");
            Directory.CreateDirectory(backup);

            var first = Path.Combine(gamePath, "first.txt");
            var second = Path.Combine(gamePath, "second.txt");
            File.WriteAllText(first, "patched first");
            File.WriteAllText(second, "patched second");
            File.WriteAllText(Path.Combine(backup, "first.txt"), "original first");
            if (complete)
                File.WriteAllText(Path.Combine(backup, "second.txt"), "original second");

            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            var json = JsonSerializer.Serialize(new
            {
                BackupFolder = backup,
                Files = new[] { "first.txt", "second.txt" }
            });
            File.WriteAllText(manifestPath, json);

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable legacy recovery test"
            };
            var installer = new PatchInstaller();

            void Recover()
            {
                if (uninstall)
                    installer.Uninstall(game);
                else
                    Assert.True(installer.RestoreLatestBackup(gamePath));
            }

            if (complete)
            {
                Recover();
                Assert.Equal("original first", File.ReadAllText(first));
                Assert.Equal("original second", File.ReadAllText(second));
                Assert.Equal(!uninstall, File.Exists(manifestPath));
            }
            else
            {
                Assert.Throws<InvalidDataException>(Recover);
                Assert.Equal("patched first", File.ReadAllText(first));
                Assert.Equal("patched second", File.ReadAllText(second));
                Assert.Equal(json, File.ReadAllText(manifestPath));
            }

            Assert.Equal("original first",
                File.ReadAllText(Path.Combine(backup, "first.txt")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Recovery_rejects_linked_recovery_directory(
        bool uninstall, bool backupLink)
    {
        var root = CreateRoot();
        string? link = null;
        var linkCreated = false;
        try
        {
            var gamePath = Path.Combine(root, "game");
            var outside = Path.Combine(root, "outside");
            var backup = Path.Combine(gamePath, "T7Patch_Backup_linktest");
            Directory.CreateDirectory(gamePath);
            Directory.CreateDirectory(outside);
            Directory.CreateDirectory(backup);
            var ordinaryDirectory = Path.Combine(
                backupLink ? gamePath : backup, "linked");
            Directory.CreateDirectory(ordinaryDirectory);

            var sentinel = Path.Combine(outside, "sentinel.txt");
            File.WriteAllText(sentinel, "must survive unchanged");
            File.WriteAllText(
                Path.Combine(ordinaryDirectory, "sentinel.txt"),
                backupLink ? "patched destination" : "backup content");

            link = Path.Combine(backupLink ? backup : gamePath, "linked");
            if (OperatingSystem.IsWindows())
            {
                var start = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                    Arguments = $"/d /c mklink /J \"{link}\" \"{outside}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using var process = System.Diagnostics.Process.Start(start)!;
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                linkCreated = process.ExitCode == 0;
                Assert.True(linkCreated,
                    $"Junction setup failed: {output} {error}");
            }
            else
            {
                Directory.CreateSymbolicLink(link, outside);
                linkCreated = true;
            }

            var relative = Path.Combine("linked", "sentinel.txt");
            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            var json = JsonSerializer.Serialize(new
            {
                BackupFolder = backup,
                Files = new[] { relative },
                Version = 2,
                BackedUpFiles = new[] { relative },
                OverwrittenFiles = new[] { relative }
            });
            File.WriteAllText(manifestPath, json);

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable linked-path recovery test"
            };
            var installer = new PatchInstaller();
            var failure = Record.Exception(() =>
            {
                if (uninstall)
                    installer.Uninstall(game);
                else
                    installer.RestoreLatestBackup(gamePath);
            });

            Assert.Equal("must survive unchanged", File.ReadAllText(sentinel));
            Assert.Equal(
                backupLink ? "patched destination" : "backup content",
                File.ReadAllText(Path.Combine(ordinaryDirectory, "sentinel.txt")));
            Assert.Equal(json, File.ReadAllText(manifestPath));
            var rejection = Assert.IsType<InvalidDataException>(failure);
            Assert.Contains("link or reparse point", rejection.Message);
        }
        finally
        {
            // Remove the link itself before recursively deleting the fixture.
            if (linkCreated && link is not null)
                Directory.Delete(link);
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Uninstall_preserves_files_when_overwrite_was_not_backed_up()
    {
        var root = CreateRoot();
        try
        {
            var source = Path.Combine(root, "source");
            var gamePath = Path.Combine(root, "game");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(gamePath);

            var existing = Path.Combine(gamePath, "existing.txt");
            var added = Path.Combine(gamePath, "new.txt");
            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            File.WriteAllText(existing, "original");
            File.WriteAllText(Path.Combine(source, "existing.txt"), "patched");
            File.WriteAllText(Path.Combine(source, "new.txt"), "new patch file");

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable no-backup recovery test"
            };
            var installer = new PatchInstaller();
            installer.Install(game, source, createBackup: false, dryRun: false);

            Assert.Equal("patched", File.ReadAllText(existing));
            Assert.Equal("new patch file", File.ReadAllText(added));
            var manifestBefore = File.ReadAllText(manifestPath);

            var failure = Record.Exception(() => installer.Uninstall(game));

            Assert.True(File.Exists(existing), "Uninstall deleted an overwritten file.");
            Assert.Equal("patched", File.ReadAllText(existing));
            Assert.True(File.Exists(added), "Uninstall modified files before rejecting recovery.");
            Assert.Equal("new patch file", File.ReadAllText(added));
            Assert.Equal(manifestBefore, File.ReadAllText(manifestPath));
            Assert.IsType<InvalidDataException>(failure);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Recovery_ignores_backup_files_not_in_inventory(bool uninstall)
    {
        var root = CreateRoot();
        try
        {
            var source = Path.Combine(root, "source");
            var gamePath = Path.Combine(root, "game");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(gamePath);

            var existing = Path.Combine(gamePath, "existing.txt");
            var added = Path.Combine(gamePath, "new.txt");
            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");

            File.WriteAllText(existing, "original");
            File.WriteAllText(Path.Combine(source, "existing.txt"), "patched");
            File.WriteAllText(Path.Combine(source, "new.txt"), "new patch file");

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable backup inventory test"
            };
            var installer = new PatchInstaller();
            installer.Install(game, source, createBackup: true, dryRun: false);

            var manifestBefore = File.ReadAllText(manifestPath);
            string backup;
            using (var manifest = JsonDocument.Parse(manifestBefore))
            {
                var data = manifest.RootElement;
                backup = data.GetProperty("BackupFolder").GetString()!;
                var backedUp = data.GetProperty("BackedUpFiles")
                    .EnumerateArray().Select(entry => entry.GetString()).ToArray();
                var overwritten = data.GetProperty("OverwrittenFiles")
                    .EnumerateArray().Select(entry => entry.GetString()).ToArray();

                Assert.Equal("existing.txt", Assert.Single(backedUp));
                Assert.Equal("existing.txt", Assert.Single(overwritten));
            }

            var incidental = Path.Combine(backup, "new.txt");
            File.WriteAllText(incidental, "stray backup must not be restored");

            if (uninstall)
            {
                installer.Uninstall(game);
                Assert.False(File.Exists(added));
                Assert.False(File.Exists(manifestPath));
            }
            else
            {
                Assert.True(installer.RestoreLatestBackup(gamePath));
                Assert.Equal("new patch file", File.ReadAllText(added));
                Assert.Equal(manifestBefore, File.ReadAllText(manifestPath));
            }

            Assert.Equal("original", File.ReadAllText(existing));
            Assert.Equal("stray backup must not be restored",
                File.ReadAllText(incidental));
            Assert.Equal("original",
                File.ReadAllText(Path.Combine(backup, "existing.txt")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Uninstall_rejects_destination_inside_active_backup()
    {
        var root = CreateRoot();
        try
        {
            var gamePath = Path.Combine(root, "game");
            const string backupName = "T7Patch_Backup_overlap";
            var backup = Path.Combine(gamePath, backupName);
            Directory.CreateDirectory(backup);

            var installed = Path.Combine(gamePath, "patch.txt");
            var protectedBackup = Path.Combine(backup, "original.txt");
            File.WriteAllText(installed, "installed patch");
            File.WriteAllText(protectedBackup, "original backup");

            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            var json = JsonSerializer.Serialize(new
            {
                BackupFolder = backup,
                Files = new[]
                {
                    "patch.txt",
                    Path.Combine(backupName, "original.txt")
                },
                Version = 2,
                BackedUpFiles = Array.Empty<string>(),
                OverwrittenFiles = Array.Empty<string>()
            });
            File.WriteAllText(manifestPath, json);

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable backup overlap test"
            };
            var installer = new PatchInstaller();

            var failure = Record.Exception(() => installer.Uninstall(game));

            Assert.True(File.Exists(protectedBackup),
                "Uninstall deleted recovery data from the active backup directory.");
            Assert.Equal("original backup", File.ReadAllText(protectedBackup));
            Assert.True(File.Exists(installed),
                "Uninstall modified files before rejecting the unsafe manifest.");
            Assert.Equal("installed patch", File.ReadAllText(installed));
            Assert.Equal(json, File.ReadAllText(manifestPath));
            Assert.IsType<InvalidDataException>(failure);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Uninstall_rejects_duplicate_destination_aliases()
    {
        var root = CreateRoot();
        try
        {
            var gamePath = Path.Combine(root, "game");
            var backup = Path.Combine(gamePath, "T7Patch_Backup_alias");
            Directory.CreateDirectory(Path.Combine(gamePath, "sub"));
            Directory.CreateDirectory(Path.Combine(backup, "sub"));

            var destination = Path.Combine(gamePath, "sub", "existing.txt");
            var originalBackup = Path.Combine(backup, "sub", "existing.txt");
            File.WriteAllText(destination, "patched");
            File.WriteAllText(originalBackup, "original");

            const string first = "sub/existing.txt";
            var alias = OperatingSystem.IsWindows()
                ? @"sub\existing.txt"
                : first;

            var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");
            var json = JsonSerializer.Serialize(new
            {
                BackupFolder = backup,
                Files = new[] { first, alias },
                Version = 2,
                BackedUpFiles = new[] { first },
                OverwrittenFiles = new[] { first }
            });
            File.WriteAllText(manifestPath, json);

            var game = new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable destination alias test"
            };

            var failure = Record.Exception(
                () => new PatchInstaller().Uninstall(game));

            Assert.True(File.Exists(destination),
                "Uninstall deleted an original through an alternate path spelling.");
            Assert.Equal("patched", File.ReadAllText(destination));
            Assert.Equal("original", File.ReadAllText(originalBackup));
            Assert.Equal(json, File.ReadAllText(manifestPath));
            Assert.IsType<InvalidDataException>(failure);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Relative_game_path_install_supports_recovery(bool uninstall)
    {
        var currentDirectory = Environment.CurrentDirectory;
        var root = Path.Combine(
            currentDirectory, "TestResults", "RelativePathRecovery",
            Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var gamePath = Path.Combine(root, "game");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(gamePath);

        var relativeGamePath = Path.GetRelativePath(currentDirectory, gamePath);
        Assert.False(Path.IsPathFullyQualified(relativeGamePath));

        var existing = Path.Combine(gamePath, "existing.txt");
        var added = Path.Combine(gamePath, "new.txt");
        var manifestPath = Path.Combine(gamePath, "T7PatchInstaller.install.json");

        File.WriteAllText(existing, "original");
        File.WriteAllText(Path.Combine(source, "existing.txt"), "patched");
        File.WriteAllText(Path.Combine(source, "new.txt"), "new patch file");

        var installer = new PatchInstaller();
        installer.Install(new GameInstall
        {
            Path = relativeGamePath,
            Type = InstallType.Native,
            DisplayName = "Disposable relative-path install test"
        }, source, createBackup: true, dryRun: false);

        Assert.Equal("patched", File.ReadAllText(existing));
        Assert.Equal("new patch file", File.ReadAllText(added));

        using (var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)))
        {
            var backupFolder = manifest.RootElement
                .GetProperty("BackupFolder").GetString()!;
            Assert.True(Path.IsPathFullyQualified(backupFolder),
                $"BackupFolder must be absolute. Fixture retained at: {root}");
            Assert.Equal("original",
                File.ReadAllText(Path.Combine(backupFolder, "existing.txt")));
        }

        if (uninstall)
        {
            installer.Uninstall(new GameInstall
            {
                Path = gamePath,
                Type = InstallType.Native,
                DisplayName = "Disposable relative-path uninstall test"
            });
            Assert.False(File.Exists(added));
            Assert.False(File.Exists(manifestPath));
        }
        else
        {
            Assert.True(installer.RestoreLatestBackup(gamePath));
            Assert.Equal("new patch file", File.ReadAllText(added));
            Assert.True(File.Exists(manifestPath));
        }

        Assert.Equal("original", File.ReadAllText(existing));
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
