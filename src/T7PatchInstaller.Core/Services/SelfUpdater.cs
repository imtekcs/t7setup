using Octokit;

namespace T7PatchInstaller.Core.Services;

/// <summary>
/// Checks whether a newer version of this installer exists.
/// Configure Owner/Repo to your own GitHub repository when you publish it.
/// </summary>
public static class SelfUpdater
{
    private const string Owner = "imtekcs";
    private const string Repo = "COD-BO3-T7-PATCH-INSTALLER";
    public static string CurrentVersion =>
        typeof(SelfUpdater).Assembly.GetName().Version?.ToString(3) ?? "1.2.0";

    public sealed record UpdateInfo(string CurrentVersion, string LatestVersion, string ReleaseUrl)
    {
        public bool IsAvailable => Version.TryParse(LatestVersion, out var latest) &&
                                   Version.TryParse(CurrentVersion, out var current) &&
                                   latest > current;
    }

    public static async Task<UpdateInfo?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = new GitHubClient(new ProductHeaderValue("T7PatchInstaller"));
            var release = await client.Repository.Release.GetLatest(Owner, Repo);
            var latest = release.TagName.TrimStart('v', 'V');
            return new UpdateInfo(CurrentVersion, latest, release.HtmlUrl);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not check for installer updates: {ex.Message}");
            return null;
        }
    }

    public static async Task CheckForUpdateAsync()
    {
        var update = await GetLatestAsync();
        if (update is null)
            return;

        if (update.IsAvailable)
        {
            Logger.Info($"A newer version of the installer is available: v{update.LatestVersion}");
            Logger.Info($"Download: {update.ReleaseUrl}");
        }
        else
        {
            Logger.Info($"Installer is up to date (v{update.CurrentVersion}).");
        }
    }
}
