namespace T7Setup.Core.Services;

/// <summary>Per-user data folder name, with a one-time move from the folder used before the rename.</summary>
public static class AppPaths
{
    private const string Name = "T7Setup";
    private const string LegacyName = "T7PatchInstaller";

    public static readonly string DataFolderName = Initialize();

    private static string Initialize()
    {
        MigrateLegacyFolder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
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