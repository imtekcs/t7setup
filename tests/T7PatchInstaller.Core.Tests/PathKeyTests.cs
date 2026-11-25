using T7PatchInstaller.Core.Services;
using Xunit;

namespace T7PatchInstaller.Core.Tests;

public class PathKeyTests
{
    private static readonly string Game = Path.Combine(Path.GetTempPath(), "T7PathKeyTest", "Call of Duty Black Ops III");

    [Fact]
    public void AreSame_IgnoresTrailingSeparator() =>
        Assert.True(PathKey.AreSame(Game, Game + Path.DirectorySeparatorChar));

    [Fact]
    public void AreSame_IgnoresCase() =>
        Assert.True(PathKey.AreSame(Game.ToLowerInvariant(), Game.ToUpperInvariant()));

    [Fact]
    public void AreSame_DifferentFolders_False() =>
        Assert.False(PathKey.AreSame(Game, Game + " 2"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AreSame_EmptyOrNull_False(string? empty)
    {
        Assert.False(PathKey.AreSame(empty, empty));
        Assert.False(PathKey.AreSame(Game, empty));
    }

    [Fact]
    public void AreSame_ForwardSlashes_SameAsBackslashes_OnWindows()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.True(PathKey.AreSame(@"C:\Games\BO3", "C:/Games/BO3/"));
    }

    [Fact]
    public void Normalize_KeepsDriveRoot_OnWindows()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.Equal(@"C:\", PathKey.Normalize(@"C:\"));
    }
}
