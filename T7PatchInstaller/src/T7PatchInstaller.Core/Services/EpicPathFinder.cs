using System.Runtime.InteropServices;
using System.Text.Json;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

public static class EpicPathFinder
{
    // Black Ops 3 is rarely on Epic, but we still check
    private static readonly string[] PossibleNames =
    {
        "CallOfDutyBlackOpsIII",
        "Call of Duty Black Ops III",
        "BlackOps3",
        "BO3"
    };

    public static List<GameInstall> FindInstalls()
    {
        var results = new List<GameInstall>();
        var manifestDirs = GetEpicManifestDirectories();

        foreach (var dir in manifestDirs)
        {
            if (!Directory.Exists(dir))
                continue;

            foreach (var file in Directory.EnumerateFiles(dir, "*.item"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (!root.TryGetProperty("InstallLocation", out var locProp))
                        continue;

                    var installLocation = locProp.GetString();
                    if (string.IsNullOrEmpty(installLocation) || !Directory.Exists(installLocation))
                        continue;

                    var displayName = root.TryGetProperty("DisplayName", out var nameProp)
                        ? nameProp.GetString() ?? ""
                        : "";

                    var appName = root.TryGetProperty("AppName", out var appProp)
                        ? appProp.GetString() ?? ""
                        : "";

                    bool isBo3 = PossibleNames.Any(n =>
                        displayName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                        appName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                        installLocation.Contains(n, StringComparison.OrdinalIgnoreCase));

                    if (isBo3)
                    {
                        results.Add(new GameInstall
                        {
                            Path = installLocation,
                            Type = InstallType.Epic,
                            DisplayName = "Epic Games"
                        });
                    }
                }
                catch
                {
                    // Skip unreadable manifests
                }
            }
        }

        return results;
    }

    private static List<string> GetEpicManifestDirectories()
    {
        var dirs = new List<string>();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            dirs.Add(Path.Combine(programData, "Epic", "EpicGamesLauncher", "Data", "Manifests"));
            dirs.Add(Path.Combine(programData, "Epic", "EpicGamesLauncher", "Data", "Manifests", "Pending"));
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            // Heroic / Legendary / Rare are more common on Linux than native Epic
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            dirs.Add(Path.Combine(home, ".config", "legendary", "manifests"));
            dirs.Add(Path.Combine(home, ".var", "app", "com.heroicgameslauncher.hgl", "config", "legendary", "manifests"));
        }

        return dirs;
    }
}
