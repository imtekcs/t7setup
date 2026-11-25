using T7PatchInstaller.Core.Services;
using Xunit;

namespace T7PatchInstaller.Core.Tests;

public class ProgressMessagesTests
{
    [Theory]
    [InlineData("Installed: External.dll")]
    [InlineData("Backed up: External.dll")]
    [InlineData("Downloading patch...")]
    [InlineData("Download complete (SHA-256 0123456789ab...)")]
    [InlineData("Extracting...")]
    public void IsLoggedSeparately_TrueForMessagesTheInstallerAlsoLogs(string message) =>
        Assert.True(ProgressMessages.IsLoggedSeparately(message));

    [Theory]
    [InlineData("Files to install: 21 (1 will overwrite existing files)")]
    [InlineData("Backup folder: C:\\Game\\T7Patch_Backup_1")]
    [InlineData("Windows install complete. Run the T7 patch executable before launching the game.")]
    [InlineData("installed: lowercase is not a match")]
    [InlineData("Download failed: timeout")]
    [InlineData("Extracting archive from memory...")]
    [InlineData("")]
    public void IsLoggedSeparately_FalseForOtherMessages(string message) =>
        Assert.False(ProgressMessages.IsLoggedSeparately(message));

    [Fact]
    public void IsLoggedSeparately_FalseForNull() =>
        Assert.False(ProgressMessages.IsLoggedSeparately(null));
}
