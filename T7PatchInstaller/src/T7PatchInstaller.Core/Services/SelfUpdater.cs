using Octokit;

namespace T7PatchInstaller.Core.Services;

/// <summary>
/// Checks whether a newer version of this installer exists.
/// Configure Owner/Repo to your own GitHub repository when you publish it.
/// </summary>
public static class SelfUpdater
{
    // Change these when you publish the installer under your own account
    private const string Owner = "YOUR_GITHUB_USER";
    private const string Repo = "T7PatchInstaller";
    public const string CurrentVersion = "1.2.0";

    public static async Task CheckForUpdateAsync()
    {
        if (Owner.StartsWith("YOUR_"))
        {
            Logger.Info("Self-update check skipped (repository not configured yet).");
            return;
        }

        try
        {
            var client = new GitHubClient(new ProductHeaderValue("T7PatchInstaller"));
            var release = await client.Repository.Release.GetLatest(Owner, Repo);
            var latest = release.TagName.TrimStart('v', 'V');

            if (IsNewer(latest, CurrentVersion))
            {
                Logger.Info($"A newer version of the installer is available: {release.TagName}");
                Logger.Info($"Download: {release.HtmlUrl}");
            }
            else
            {
                Logger.Info($"Installer is up to date (v{CurrentVersion}).");
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not check for installer updates: {ex.Message}");
        }
    }

    private static bool IsNewer(string latest, string current)
    {
        try
        {
            var l = Version.Parse(latest);
            var c = Version.Parse(current);
            return l > c;
        }
        catch
        {
            return !string.Equals(latest, current, StringComparison.OrdinalIgnoreCase);
        }
    }
}
