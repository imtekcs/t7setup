using System;
using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class SelfUpdaterVersionTests
{
    [Fact]
    public void FormatVersion_StripsBuildMetadataFromReleaseVersion()
    {
        Assert.Equal("1.2.0", SelfUpdater.FormatVersion("1.2.0+823e03cb9168012c628dc9d1174150b3a3fbcaae", new Version(1, 2, 0, 0)));
    }

    [Fact]
    public void FormatVersion_KeepsDevSuffixAndStripsBuildMetadata()
    {
        Assert.Equal("1.2.0-dev.gabc1234", SelfUpdater.FormatVersion("1.2.0-dev.gabc1234+abc1234def", new Version(1, 2, 0, 0)));
        Assert.Equal("1.2.0-dev.gabc1234", SelfUpdater.FormatVersion("1.2.0-dev.gabc1234", new Version(1, 2, 0, 0)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("+onlymetadata")]
    public void FormatVersion_FallsBackToAssemblyVersionWhenInformationalIsUnusable(string? informational)
    {
        Assert.Equal("2.3.4", SelfUpdater.FormatVersion(informational, new Version(2, 3, 4, 0)));
    }

    [Fact]
    public void FormatVersion_FallsBackToDefaultWhenNothingIsAvailable()
    {
        Assert.Equal("unknown", SelfUpdater.FormatVersion(null, null));
    }

    [Theory]
    [InlineData("1.2.0", 1, 2, 0)]
    [InlineData("1.2.0-dev.gabc1234", 1, 2, 0)]
    [InlineData("1.2.0+build5", 1, 2, 0)]
    [InlineData("1.2.1-dev.g0123456+meta", 1, 2, 1)]
    public void ParseNumericVersion_IgnoresSuffixes(string value, int major, int minor, int build)
    {
        Assert.Equal(new Version(major, minor, build), SelfUpdater.ParseNumericVersion(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-version")]
    public void ParseNumericVersion_ReturnsNullForInvalidInput(string? value)
    {
        Assert.Null(SelfUpdater.ParseNumericVersion(value));
    }

    [Fact]
    public void UpdateInfo_DevBuildSeesNewerRelease()
    {
        var info = new SelfUpdater.UpdateInfo("1.2.0-dev.gabc1234", "1.2.1", "https://example.invalid/release");
        Assert.True(info.IsAvailable);
    }

    [Fact]
    public void UpdateInfo_DevBuildOfSameNumberIsNotOutdated()
    {
        var info = new SelfUpdater.UpdateInfo("1.2.0-dev.gabc1234", "1.2.0", "https://example.invalid/release");
        Assert.False(info.IsAvailable);
    }

    [Fact]
    public void UpdateInfo_ReleaseBuildBehaviourIsUnchanged()
    {
        Assert.True(new SelfUpdater.UpdateInfo("1.2.0", "1.3.0", "u").IsAvailable);
        Assert.False(new SelfUpdater.UpdateInfo("1.2.0", "1.2.0", "u").IsAvailable);
        Assert.False(new SelfUpdater.UpdateInfo("1.3.0", "1.2.0", "u").IsAvailable);
        Assert.False(new SelfUpdater.UpdateInfo("1.2.0", "not-a-version", "u").IsAvailable);
    }
}
