using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class DownloadSafetyTests
{
    [Theory]
    [InlineData("https://github.com/Scroptss/T7Patch/releases/download/v1/t7patch.zip", true)]
    [InlineData("http://github.com/o/r/releases/download/v1/a.zip", false)]
    [InlineData("https://example.com/o/r/releases/download/v1/a.zip", false)]
    [InlineData("https://github.com/o/r/archive/main.zip", false)]
    [InlineData("https://github.com.evil.test/o/r/releases/download/v1/a.zip", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsTrustedReleaseDownloadUrl_accepts_only_https_github_release_downloads(string? url, bool expected)
    {
        Assert.Equal(expected, GitHubDownloader.IsTrustedReleaseDownloadUrl(url));
    }

    [Theory]
    [InlineData("t7patch_2.04.Windows.Only.zip", false, false)]
    [InlineData("t7patch_2.04.Windows.Only.zip", true, true)]
    [InlineData("t7patch-linux.zip", true, false)]
    [InlineData("t7patch-linux.zip", false, true)]
    [InlineData("t7patch-steamdeck.zip", true, false)]
    [InlineData("t7patch.zip", true, true)]
    [InlineData("t7patch.zip", false, true)]
    [InlineData("t7patch.exe", true, false)]
    public void IsFallbackZip_rejects_other_platform_and_non_zip_assets(string name, bool isWindows, bool expected)
    {
        Assert.Equal(expected, GitHubDownloader.IsFallbackZip(name, isWindows));
    }
}