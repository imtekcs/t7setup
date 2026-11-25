using System;
using System.IO;
using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class AppPathsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7Setup.Tests", Guid.NewGuid().ToString("N"));

    public AppPathsTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, true);
    }

    [Fact]
    public void MigrateLegacyFolder_MovesOldFolderWhenNewOneIsMissing()
    {
        var legacy = Path.Combine(root, "T7PatchInstaller");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "config.json"), "{}");

        Assert.True(AppPaths.MigrateLegacyFolder(root));
        Assert.True(File.Exists(Path.Combine(root, "T7Setup", "config.json")));
        Assert.False(Directory.Exists(legacy));
    }

    [Fact]
    public void MigrateLegacyFolder_LeavesBothFoldersWhenNewOneExists()
    {
        var legacy = Path.Combine(root, "T7PatchInstaller");
        var current = Path.Combine(root, "T7Setup");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(current);
        File.WriteAllText(Path.Combine(legacy, "config.json"), "old");
        File.WriteAllText(Path.Combine(current, "config.json"), "new");

        Assert.False(AppPaths.MigrateLegacyFolder(root));
        Assert.Equal("old", File.ReadAllText(Path.Combine(legacy, "config.json")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(current, "config.json")));
    }

    [Fact]
    public void MigrateLegacyFolder_DoesNothingWhenThereIsNoOldFolder()
    {
        Assert.False(AppPaths.MigrateLegacyFolder(root));
        Assert.False(Directory.Exists(Path.Combine(root, "T7Setup")));
    }
}