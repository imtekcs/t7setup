namespace T7Setup.Core.Services;

public static class UnattendedPolicy
{
    public static bool ShouldRefuseInvalidFolder(bool assumeYes, bool force, bool dryRun)
        => assumeYes && !force && !dryRun;

    public static bool ShouldShowPostInstallMenu(bool assumeYes)
        => !assumeYes;
}