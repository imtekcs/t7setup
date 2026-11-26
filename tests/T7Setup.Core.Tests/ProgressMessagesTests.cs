using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class ProgressMessagesTests
{
    [Theory]
    [InlineData("Installed: External.dll")]
    [InlineData("Backed up: External.dll")]
    [InlineData("Downloading patch...")]
    [InlineData("Download complete (SHA-256 0123456789ab...)")]
    [InlineData("Extracting...")]
    [InlineData("Installation failed. Restoring affected files...")]
    [InlineData("Could not recover 'C:\\Game\\a.dll': access denied")]
    [InlineData("Installation failed and rollback was incomplete. Recovery data retained at: C:\\Temp\\r")]
    [InlineData("Installation rolled back after a failure.")]
    [InlineData("Could not clean rollback data at 'C:\\Temp\\r': in use")]
    [InlineData("Linux / Steam Deck - set these Launch Options in Steam:")]
    [InlineData("  WINEDLLOVERRIDES=\"t7patch=n,b\" %command%")]
    [InlineData("Also use a recent Proton version (Proton Experimental or GE recommended).")]
    [InlineData("Edit t7patch.conf in the game folder if you need a network password or other settings.")]
    public void IsLoggedSeparately_TrueForMessagesTheInstallerAlsoLogs(string message) =>
        Assert.True(ProgressMessages.IsLoggedSeparately(message));

    [Theory]
    [InlineData("Files to install: 21 (1 will overwrite existing files)")]
    [InlineData("Backup folder: C:\\Game\\T7Patch_Backup_1")]
    [InlineData("Windows install complete. Run the T7 patch executable before launching the game.")]
    [InlineData("installed: lowercase is not a match")]
    [InlineData("Download failed: timeout")]
    [InlineData("Extracting archive from memory...")]
    [InlineData("Installation failed: access denied")]
    [InlineData("Could not recover the install")]
    [InlineData("Linux install complete.")]
    [InlineData("")]
    public void IsLoggedSeparately_FalseForOtherMessages(string message) =>
        Assert.False(ProgressMessages.IsLoggedSeparately(message));

    [Fact]
    public void IsLoggedSeparately_FalseForNull() =>
        Assert.False(ProgressMessages.IsLoggedSeparately(null));
}
