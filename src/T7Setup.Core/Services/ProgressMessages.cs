namespace T7Setup.Core.Services;

/// <summary>Identifies progress messages the installer also writes through <see cref="Logger"/>.</summary>
public static class ProgressMessages
{
    private static readonly string[] LoggedPrefixes =
    {
        "Installed: ", "Backed up: ",
        "Downloading patch...", "Download complete (SHA-256 ", "Extracting...",
        "Installation failed. Restoring ", "Could not recover '",
        "Installation failed and rollback was incomplete.", "Installation rolled back after a failure.",
        "Could not clean rollback data at '",
        "Linux / Steam Deck", "  WINEDLLOVERRIDES=", "Also use a recent Proton version",
        "Edit t7patch.conf in the game folder"
    };

    public static bool IsLoggedSeparately(string? message) =>
        message != null && LoggedPrefixes.Any(p => message.StartsWith(p, StringComparison.Ordinal));
}
