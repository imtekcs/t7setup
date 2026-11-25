using System;
using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class AppInfoTests
{
    [Fact]
    public void ProjectUrl_IsAnHttpsGitHubAddressBuiltFromOwnerAndName()
    {
        Assert.True(Uri.TryCreate(AppInfo.ProjectUrl, UriKind.Absolute, out var uri));
        Assert.Equal("https", uri!.Scheme);
        Assert.Equal("github.com", uri.Host);
        Assert.Equal($"/{AppInfo.RepositoryOwner}/{AppInfo.RepositoryName}", uri.AbsolutePath);
    }
}