using System.Runtime.InteropServices;
using System.Text;
using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

public static class MicrosoftStorePathFinder
{
    private const string Bo3Exe = "BlackOps3.exe";
    private const string DefaultGamesFolder = "XboxGames";
    private static readonly char[] InvalidNameChars = ['\\', '/', ':', '*', '?', '"', '<', '>', '|', '\0']; 

    public static List<GameInstall> FindInstalls()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return [];

        try
        {
            var roots = DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
                .Select(d => d.RootDirectory.FullName)
                .ToList();
            return FindInstalls(roots);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Microsoft Store detection error: {ex.Message}");
            return [];
        }
    }

    public static List<GameInstall> FindInstalls(IEnumerable<string> driveRoots)
    {
        var results = new List<GameInstall>();

        foreach (var drive in driveRoots)
        {
            foreach (var gamesFolder in GetGamesFolders(drive))
            {
                string[] titles;
                try
                {
                    titles = Directory.GetDirectories(gamesFolder);
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Could not read {gamesFolder}: {ex.Message}");
                    continue;
                }

                foreach (var title in titles)
                {
                    if (!LooksLikeBo3(Path.GetFileName(title)))
                        continue;

                    var content = Path.Combine(title, "Content");
                    var gamePath = File.Exists(Path.Combine(content, Bo3Exe)) ? content
                        : File.Exists(Path.Combine(title, Bo3Exe)) ? title
                        : null;
                    if (gamePath is null)
                    {
                        Logger.Warn($"Possible Microsoft Store Black Ops 3 folder without {Bo3Exe}: {title}");
                        continue;
                    }

                    if (results.Any(r => string.Equals(r.Path, gamePath, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    results.Add(new GameInstall
                    {
                        Path = gamePath,
                        Type = InstallType.MicrosoftStore,
                        DisplayName = "Microsoft Store"
                    });
                    Logger.Info($"Found Microsoft Store BO3 at: {gamePath}");
                }
            }
        }

        return results;
    }

    public static bool LooksLikeBo3(string? folderName)
    {
        if (string.IsNullOrEmpty(folderName))
            return false;
        var normalized = new string(folderName.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        return normalized.Contains("blackops3") || normalized.Contains("blackopsiii");
    }

    public static string? ReadGamingRoot(byte[] data)
    {
        if (data.Length <= 8)
            return null;

        var text = Encoding.Unicode.GetString(data, 8, data.Length - 8);
        var end = text.IndexOf('\0');
        if (end >= 0)
            text = text[..end];

        text = text.Trim().Trim('\\', '/');
        if (text.Length == 0 || text.IndexOfAny(InvalidNameChars) >= 0)
            return null;
        return text;
    }

    private static IEnumerable<string> GetGamesFolders(string driveRoot)
    {
        var folders = new List<string>();
        var marker = Path.Combine(driveRoot, ".GamingRoot");

        if (File.Exists(marker))
        {
            try
            {
                var name = ReadGamingRoot(File.ReadAllBytes(marker));
                if (name is not null)
                    folders.Add(Path.Combine(driveRoot, name));
            }
            catch (Exception ex)
            {
                Logger.Warn($"Could not read {marker}: {ex.Message}");
            }
        }

        folders.Add(Path.Combine(driveRoot, DefaultGamesFolder));
        return folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}