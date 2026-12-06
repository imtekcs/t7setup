using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

public static class SteamPathFinder
{
    private const int Bo3AppId = 311210;
    private const string Bo3FolderName = "Call of Duty Black Ops III";

    public static List<GameInstall> FindInstalls()
        => FindInstalls(GetPossibleSteamRoots());

    public static List<GameInstall> FindInstalls(IEnumerable<string> steamRoots)
    {
        var results = new List<GameInstall>();
        var libraryPaths = GetSteamLibraryPaths(steamRoots);

        Logger.Info($"Steam libraries discovered: {libraryPaths.Count}");

        foreach (var library in libraryPaths)
        {
            var commonPath = Path.Combine(library, "steamapps", "common");
            var gamePath = Path.Combine(commonPath, Bo3FolderName);

            var manifestPath = Path.Combine(library, "steamapps", $"appmanifest_{Bo3AppId}.acf");
            var hasManifest = File.Exists(manifestPath);

            // Steam install found through appmanifest_311210.acf
            if (hasManifest)
            {
                var installDir = ParseInstallDirFromManifest(manifestPath);
                var resolved = PathIdentity.ResolveInstallDir(commonPath, installDir ?? string.Empty);
                if (resolved is null)
                {
                    Logger.Warn($"Steam manifest installdir was ignored (unsafe value): '{installDir}' in {manifestPath}");
                }
                else if (Directory.Exists(resolved))
                {
                    AddIfNew(results, resolved, InstallType.Steam, ReadStateFlagsWarning(manifestPath));
                }
            }

            // Default folder (no warning requirement; folder without manifest has no warning)
            if (Directory.Exists(gamePath))
                AddIfNew(results, gamePath, InstallType.Steam, null);
        }

        return results;
    }

    private static void AddIfNew(List<GameInstall> list, string path, InstallType type, string? warning)
    {
        var canonical = PathIdentity.Canonical(path);
        if (list.Any(r => PathIdentity.Comparer.Equals(r.Path, canonical)))
            return;

        list.Add(new GameInstall
        {
            Path = canonical,
            Type = type,
            DisplayName = "Steam",
            Warning = warning
        });
        Logger.Info($"Found Steam BO3 at: {canonical}");
    }

    private const int StateFlagsFullyInstalled = 4;

    private static string? ReadStateFlagsWarning(string manifestPath)
    {
        string? raw = null;
        try
        {
            var content = File.ReadAllText(manifestPath);
            var match = Regex.Match(content, @"""StateFlags""\s+""([^""]+)""", RegexOptions.IgnoreCase);
            if (match.Success)
                raw = match.Groups[1].Value;
        }
        catch
        {
            raw = null;
        }

        if (raw is not null && int.TryParse(raw, out var flags) && flags == StateFlagsFullyInstalled)
            return null;

        var shown = raw ?? "?";
        return $"Steam reports this install is updating or unfinished (state flags {shown}). Let Steam finish first.";
    }

    private static List<string> GetSteamLibraryPaths(IEnumerable<string> steamRoots)
    {
        var libraries = new List<string>();

        foreach (var root in steamRoots)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
                continue;

            var canonicalRoot = PathIdentity.Canonical(root);
            if (!libraries.Contains(canonicalRoot, PathIdentity.Comparer))
                libraries.Add(canonicalRoot);

            var vdfPath = Path.Combine(canonicalRoot, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdfPath))
                continue;

            try
            {
                var content = File.ReadAllText(vdfPath);
                var matches = Regex.Matches(content, @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                foreach (Match match in matches)
                {
                    var path = match.Groups[1].Value.Replace("\\\\", "\\");
                    if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                        continue;
                    var canonical = PathIdentity.Canonical(path);
                    if (!libraries.Contains(canonical, PathIdentity.Comparer))
                        libraries.Add(canonical);
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to parse {vdfPath}: {ex.Message}");
            }
        }

        return libraries.Distinct(PathIdentity.Comparer).ToList();
    }

    private static List<string> GetPossibleSteamRoots()
    {
        var roots = new List<string>();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            TryAddFromRegistry(roots, @"Software\Valve\Steam", "SteamPath", Hive.CurrentUser);
            TryAddFromRegistry(roots, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", Hive.LocalMachine);
            TryAddFromRegistry(roots, @"SOFTWARE\Valve\Steam", "InstallPath", Hive.LocalMachine);

            roots.Add(@"C:\Program Files (x86)\Steam");
            roots.Add(@"C:\Program Files\Steam");

            var x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(x86))
                roots.Add(Path.Combine(x86, "Steam"));

            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
                roots.Add(Path.Combine(local, "Steam"));
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            roots.Add(Path.Combine(home, ".steam", "steam"));
            roots.Add(Path.Combine(home, ".steam", "root"));
            roots.Add(Path.Combine(home, ".local", "share", "Steam"));
            roots.Add(Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", "data", "Steam"));
            roots.Add(Path.Combine(home, ".steam", "debian-installation"));
        }

        return roots.Where(Directory.Exists).Select(PathIdentity.Canonical).Distinct(PathIdentity.Comparer).ToList();
    }

    private enum Hive { CurrentUser, LocalMachine }

    private static void TryAddFromRegistry(List<string> roots, string keyPath, string valueName, Hive hive)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return;

        try
        {
            using var key = (hive == Hive.CurrentUser ? Registry.CurrentUser : Registry.LocalMachine)
                .OpenSubKey(keyPath);
            var value = key?.GetValue(valueName) as string;
            if (!string.IsNullOrEmpty(value))
            {
                var normalized = value.Replace('/', Path.DirectorySeparatorChar);
                roots.Add(normalized);
                Logger.Info($"Steam path from registry: {normalized}");
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to read Steam registry path: {ex.Message}");
        }
    }

    private static string? ParseInstallDirFromManifest(string manifestPath)
    {
        try
        {
            var content = File.ReadAllText(manifestPath);
            var match = Regex.Match(content, @"""installdir""\s+""([^""]+)""", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : null;
        }
        catch
        {
            return null;
        }
    }
}
