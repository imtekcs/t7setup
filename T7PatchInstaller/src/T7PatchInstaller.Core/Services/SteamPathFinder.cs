using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

public static class SteamPathFinder
{
    private const int Bo3AppId = 311210;
    private const string Bo3FolderName = "Call of Duty Black Ops III";

    public static List<GameInstall> FindInstalls()
    {
        var results = new List<GameInstall>();
        var libraryPaths = GetSteamLibraryPaths();

        Logger.Info($"Steam libraries discovered: {libraryPaths.Count}");

        foreach (var library in libraryPaths)
        {
            var commonPath = Path.Combine(library, "steamapps", "common");
            var gamePath = Path.Combine(commonPath, Bo3FolderName);

            if (Directory.Exists(gamePath))
                AddIfNew(results, gamePath, InstallType.Steam);

            var manifestPath = Path.Combine(library, "steamapps", $"appmanifest_{Bo3AppId}.acf");
            if (File.Exists(manifestPath))
            {
                var installDir = ParseInstallDirFromManifest(manifestPath);
                if (!string.IsNullOrEmpty(installDir))
                {
                    var resolved = Path.Combine(commonPath, installDir);
                    if (Directory.Exists(resolved))
                        AddIfNew(results, resolved, InstallType.Steam);
                }
            }
        }

        return results;
    }

    private static void AddIfNew(List<GameInstall> list, string path, InstallType type)
    {
        if (list.Any(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase)))
            return;

        list.Add(new GameInstall
        {
            Path = path,
            Type = type,
            DisplayName = "Steam"
        });
        Logger.Info($"Found Steam BO3 at: {path}");
    }

    private static List<string> GetSteamLibraryPaths()
    {
        var libraries = new List<string>();
        var steamRoots = GetPossibleSteamRoots();

        foreach (var root in steamRoots)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
                continue;

            libraries.Add(root);

            var vdfPath = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdfPath))
                continue;

            try
            {
                var content = File.ReadAllText(vdfPath);
                var matches = Regex.Matches(content, @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                foreach (Match match in matches)
                {
                    var path = match.Groups[1].Value.Replace("\\\\", "\\");
                    if (Directory.Exists(path) && !libraries.Contains(path, StringComparer.OrdinalIgnoreCase))
                        libraries.Add(path);
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to parse {vdfPath}: {ex.Message}");
            }
        }

        return libraries.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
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

        return roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private enum Hive { CurrentUser, LocalMachine }

    private static void TryAddFromRegistry(List<string> roots, string keyPath, string valueName, Hive hive)
    {
        try
        {
            var registryType = Type.GetType("Microsoft.Win32.Registry, Microsoft.Win32.Registry")
                            ?? Type.GetType("Microsoft.Win32.Registry");
            if (registryType is null) return;

            var hiveObj = hive == Hive.CurrentUser
                ? registryType.GetField("CurrentUser")?.GetValue(null)
                : registryType.GetField("LocalMachine")?.GetValue(null);
            if (hiveObj is null) return;

            var openSubKey = hiveObj.GetType().GetMethod("OpenSubKey", new[] { typeof(string) });
            var key = openSubKey?.Invoke(hiveObj, new object[] { keyPath });
            if (key is null) return;

            var getValue = key.GetType().GetMethod("GetValue", new[] { typeof(string) });
            var value = getValue?.Invoke(key, new object[] { valueName }) as string;
            if (!string.IsNullOrEmpty(value))
            {
                var normalized = value.Replace('/', Path.DirectorySeparatorChar);
                roots.Add(normalized);
                Logger.Info($"Steam path from registry: {normalized}");
            }

            (key as IDisposable)?.Dispose();
        }
        catch
        {
            // Registry not available – ignore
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
