using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class UnattendedPolicyTests
{
    [Fact]
    public void Refuses_WhenYesWithoutForce()
        => Assert.True(UnattendedPolicy.ShouldRefuseInvalidFolder(assumeYes: true, force: false, dryRun: false));

    [Fact]
    public void DoesNotRefuse_WhenForceIsSet()
        => Assert.False(UnattendedPolicy.ShouldRefuseInvalidFolder(assumeYes: true, force: true, dryRun: false));

    [Fact]
    public void DoesNotRefuse_ForDryRun()
        => Assert.False(UnattendedPolicy.ShouldRefuseInvalidFolder(assumeYes: true, force: false, dryRun: true));

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void DoesNotRefuse_WhenInteractive(bool force, bool dryRun)
        => Assert.False(UnattendedPolicy.ShouldRefuseInvalidFolder(assumeYes: false, force: force, dryRun: dryRun));

    [Fact]
    public void HidesPostInstallMenu_WhenYes()
        => Assert.False(UnattendedPolicy.ShouldShowPostInstallMenu(assumeYes: true));

    [Fact]
    public void ShowsPostInstallMenu_WhenInteractive()
        => Assert.True(UnattendedPolicy.ShouldShowPostInstallMenu(assumeYes: false));
}