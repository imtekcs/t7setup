using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Core.Tests;

public sealed class GitHubDownloaderTests
{
    [Fact]
    public void GetSafeDestinationPath_rejects_path_traversal()
    {
        var root = Path.Combine(Path.GetTempPath(), "T7PatchInstaller.Tests");
        var destinationRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var exception = Assert.Throws<InvalidDataException>(() =>
            GitHubDownloader.GetSafeDestinationPath(destinationRoot, "..\\outside.txt", "..\\outside.txt"));

        Assert.Contains("outside the destination folder", exception.Message);
    }

    [Fact]
    public void GetSafeDestinationPath_allows_nested_files()
    {
        var root = Path.Combine(Path.GetTempPath(), "T7PatchInstaller.Tests");
        var destinationRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var path = GitHubDownloader.GetSafeDestinationPath(destinationRoot, "nested\\patch.dll", "nested/patch.dll");

        Assert.Equal(Path.Combine(destinationRoot, "nested", "patch.dll"), path);
    }
}
