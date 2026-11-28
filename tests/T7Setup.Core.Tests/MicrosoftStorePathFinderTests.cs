using System.Text;
using T7Setup.Core.Models;
using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class MicrosoftStorePathFinderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7Setup.Tests", Guid.NewGuid().ToString("N"));

    public MicrosoftStorePathFinderTests() => Directory.CreateDirectory(root);

    private string MakeGame(string gamesFolder, string title, bool withExe = true, string sub = "Content")
    {
        var dir = Path.Combine(root, gamesFolder, title, sub);
        Directory.CreateDirectory(dir);
        if (withExe) File.WriteAllText(Path.Combine(dir, "BlackOps3.exe"), "x");
        return dir;
    }

    [Fact]
    public void Finds_install_in_default_xboxgames_folder()
    {
        var expected = MakeGame("XboxGames", "Call of Duty Black Ops III");
        var found = MicrosoftStorePathFinder.FindInstalls([root]);
        var install = Assert.Single(found);
        Assert.Equal(expected, install.Path);
        Assert.Equal(InstallType.MicrosoftStore, install.Type);
    }

    [Fact]
    public void Finds_install_using_gamingroot_marker()
    {
        var expected = MakeGame("MyGames", "Call of Duty Black Ops III");
        var bytes = Encoding.ASCII.GetBytes("RGBX")
            .Concat(new byte[] { 1, 0, 0, 0 })
            .Concat(Encoding.Unicode.GetBytes("MyGames\0"))
            .ToArray();
        File.WriteAllBytes(Path.Combine(root, ".GamingRoot"), bytes);
        var install = Assert.Single(MicrosoftStorePathFinder.FindInstalls([root]));
        Assert.Equal(expected, install.Path);
    }

    [Fact]
    public void Ignores_other_games_and_folders_without_the_executable()
    {
        MakeGame("XboxGames", "Some Other Game");
        MakeGame("XboxGames", "Call of Duty Black Ops III Multiplayer Starter Pack", withExe: false);
        Assert.Empty(MicrosoftStorePathFinder.FindInstalls([root]));
    }

    [Theory]
    [InlineData("Call of Duty Black Ops III", true)]
    [InlineData("Call of Duty® Black Ops 3", true)]
    [InlineData("BlackOps3", true)]
    [InlineData("Black Ops 6", false)]
    [InlineData("", false)]
    public void LooksLikeBo3_matches_expected_names(string name, bool expected)
        => Assert.Equal(expected, MicrosoftStorePathFinder.LooksLikeBo3(name));

    [Fact]
    public void ReadGamingRoot_rejects_short_or_invalid_data()
    {
        Assert.Null(MicrosoftStorePathFinder.ReadGamingRoot([1, 2, 3]));
        var bad = new byte[8].Concat(Encoding.Unicode.GetBytes("a:b\0")).ToArray();
        Assert.Null(MicrosoftStorePathFinder.ReadGamingRoot(bad));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}