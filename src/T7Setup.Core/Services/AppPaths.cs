namespace T7Setup.Core.Services;

/// <summary>Per-user data folder name, with a one-time move from the folder used before the rename.</summary>
public static class AppPaths
{
    private const string Name = "T7Setup";
    private const string LegacyName = "T7PatchInstaller";

    /// <summary>
    /// Base folder for per-user data. On Linux, GetFolderPath returns an empty string when ~/.local/share
    /// does not exist yet, so ask for it to be created and fall back to the home folder if still empty.
    /// </summary>
    public static readonly string LocalDataRoot = ResolveLocalDataRoot();

    public static readonly string DataFolderName = Initialize();

    private static string ResolveLocalDataRoot()
    {
        var root = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);
        if (!string.IsNullOrEmpty(root))
            return root;

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? Path.Combine(Path.GetTempPath(), "T7Setup-data")
            : Path.Combine(home, ".local", "share");
    }

    private static string Initialize()
    {
        MigrateLegacyFolder(LocalDataRoot);
        return Name;
    }

    internal static bool MigrateLegacyFolder(string baseDirectory)
    {
        try
        {
            var legacy = Path.Combine(baseDirectory, LegacyName);
            var current = Path.Combine(baseDirectory, Name);
            if (!Directory.Exists(legacy) || Directory.Exists(current))
                return false;

            Directory.Move(legacy, current);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}