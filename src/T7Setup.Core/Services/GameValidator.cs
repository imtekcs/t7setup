using System.Runtime.InteropServices;
using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

public static class GameValidator
{
    private static readonly string[] WindowsMarkers =
    [
        "BlackOps3.exe",
        "BlackOps3",
        "cod_mp64steam.exe" // older naming sometimes seen
    ];

    private static readonly string[] CommonMarkers =
    [
        "zone",
        "players",
        "steam_api64.dll",
        "steam_api.dll"
    ];

    public static (bool IsValid, string Reason) Validate(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            return (false, "Path does not exist.");

        bool isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        if (isWindows)
        {
            foreach (var marker in WindowsMarkers)
            {
                if (File.Exists(Path.Combine(path, marker)))
                    return (true, "Black Ops 3 executable found.");
            }
        }

        // Typical folder structure / common markers
        int hits = CommonMarkers.Count(m =>
            Directory.Exists(Path.Combine(path, m)) ||
            File.Exists(Path.Combine(path, m)));

        if (hits >= 2)
            return (true, "Folder structure looks like Black Ops 3.");

        // Linux / Proton: Proton installs still contain the Windows executable.
        // Require BlackOps3.exe OR at least two common markers (above).
        if (!isWindows && File.Exists(Path.Combine(path, "BlackOps3.exe")))
            return (true, "Black Ops 3 executable found (Proton/Linux).");

        // No 'any file containing BlackOps' fallback: a lone BlackOps-named file is not enough.
        // Require BlackOps3.exe OR at least two common markers. Windows markers above are unchanged.
        return (false, "Could not confirm this is a Black Ops 3 installation (missing BlackOps3.exe / typical folders).");
    }

    public static (bool Installed, string? Details) DetectExistingPatch(string gamePath)
    {
        var candidates = new[]
        {
            "t7patch.dll",
            "t7patch.conf",
            "t7patch.exe",
            "T7Patch.dll",
            "t7patch"
        };

        var found = new List<string>();
        foreach (var name in candidates)
        {
            var full = Path.Combine(gamePath, name);
            if (File.Exists(full))
                found.Add(name);
        }

        // Also scan one level deeper for some layouts
        try
        {
            foreach (var dir in Directory.GetDirectories(gamePath))
            {
                foreach (var name in candidates)
                {
                    var full = Path.Combine(dir, name);
                    if (File.Exists(full))
                        found.Add(Path.GetRelativePath(gamePath, full));
                }
            }
        }
        catch { /* ignore */ }

        if (found.Count == 0)
            return (false, null);

        var comparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
        return (true, string.Join(", ", found.Distinct(comparer)));
    }
}
