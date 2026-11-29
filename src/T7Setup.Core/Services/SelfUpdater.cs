using System.Reflection;
using Octokit;

namespace T7Setup.Core.Services;

/// <summary>
/// Checks whether a newer version of this installer exists.
/// Uses the project repository defined in <see cref="AppInfo"/>.
/// </summary>
public static class SelfUpdater
{
    private const string Owner = AppInfo.RepositoryOwner;
    private const string Repo = AppInfo.RepositoryName;
    private const string FallbackVersion = "unknown";

    public static string CurrentVersion
    {
        get
        {
            var assembly = typeof(SelfUpdater).Assembly;
            var informational = assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return FormatVersion(informational, assembly.GetName().Version);
        }
    }

    /// <summary>
    /// Returns the informational version without build metadata (the part after '+'),
    /// keeping any pre-release suffix such as -dev.gabc1234. Falls back to the
    /// three-part assembly version.
    /// </summary>
    public static string FormatVersion(string? informationalVersion, Version? assemblyVersion)
    {
        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            var text = informationalVersion.Trim();
            var plus = text.IndexOf('+');
            if (plus >= 0)
                text = text[..plus];
            if (text.Length > 0)
                return text;
        }

        return assemblyVersion?.ToString(3) ?? FallbackVersion;
    }

    /// <summary>
    /// Parses the numeric part of a version, ignoring any pre-release or build suffix.
    /// </summary>
    public static Version? ParseNumericVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var text = value.Trim();
        var end = text.IndexOfAny(new[] { '-', '+' });
        if (end >= 0)
            text = text[..end];

        return Version.TryParse(text, out var parsed) ? parsed : null;
    }

    public sealed record UpdateInfo(string CurrentVersion, string LatestVersion, string ReleaseUrl)
    {
        public bool IsAvailable
        {
            get
            {
                if (!Version.TryParse(LatestVersion, out var latest))
                    return false;

                var current = ParseNumericVersion(CurrentVersion);
                return current is not null && latest > current;
            }
        }
    }

    public static async Task<UpdateInfo?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = new GitHubClient(new ProductHeaderValue("T7Setup"));
            var release = await client.Repository.Release.GetLatest(Owner, Repo);
            var latest = release.TagName.TrimStart('v', 'V');
            return new UpdateInfo(CurrentVersion, latest, release.HtmlUrl);
        }
        catch (Exception ex)
        {
            Logger.Info($"Installer update check unavailable: {ex.Message}");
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
