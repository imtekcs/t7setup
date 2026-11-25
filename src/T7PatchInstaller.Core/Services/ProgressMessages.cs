namespace T7PatchInstaller.Core.Services;

/// <summary>Identifies progress messages the installer also writes through <see cref="Logger"/>.</summary>
public static class ProgressMessages
{
    private static readonly string[] LoggedPrefixes =
    {
        "Installed: ", "Backed up: ",
        "Downloading patch...", "Download complete (SHA-256 ", "Extracting..."
    };

    public static bool IsLoggedSeparately(string? message) =>
        message != null && LoggedPrefixes.Any(p => message.StartsWith(p, StringComparison.Ordinal));
}
