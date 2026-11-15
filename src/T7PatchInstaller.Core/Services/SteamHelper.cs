using System.Diagnostics;
using System.Runtime.InteropServices;

namespace T7PatchInstaller.Core.Services;

public static class SteamHelper
{
    public const int Bo3AppId = 311210;

    /// <summary>
    /// Returns true if a Steam client process appears to be running.
    /// </summary>
    public static bool IsSteamRunning()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return Process.GetProcessesByName("steam").Length > 0
                    || Process.GetProcessesByName("steamwebhelper").Length > 0;
            }

            // Linux: steam, steam.sh, or the reaper/bootstrap processes
            return Process.GetProcessesByName("steam").Length > 0
                || Process.GetProcessesByName("steamwebhelper").Length > 0
                || Process.GetProcessesByName("steam.sh").Length > 0;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not check if Steam is running: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Opens the given folder in the system file manager.
    /// </summary>
    public static bool OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            Logger.Warn($"Cannot open folder (missing): {path}");
            return false;
        }

        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{path}\"",
                    UseShellExecute = true
                });
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // xdg-open is the portable choice on most desktops
                Process.Start(new ProcessStartInfo
                {
                    FileName = "xdg-open",
                    Arguments = $"\"{path}\"",
                    UseShellExecute = false
                });
            }
            else
            {
                return false;
            }

            Logger.Info($"Opened folder: {path}");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to open folder: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Launches Black Ops 3 through the Steam client using the steam:// protocol.
    /// </summary>
    public static bool LaunchBo3ViaSteam()
    {
        var uri = $"steam://run/{Bo3AppId}";
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = uri,
                    UseShellExecute = true
                });
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // Prefer steam binary if present, otherwise xdg-open
                var steamBin = FindSteamBinary();
                if (steamBin != null)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = steamBin,
                        Arguments = $"steam://run/{Bo3AppId}",
                        UseShellExecute = false
                    });
                }
                else
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "xdg-open",
                        Arguments = uri,
                        UseShellExecute = false
                    });
                }
            }
            else
            {
                return false;
            }

            Logger.Info($"Launched BO3 via Steam ({uri})");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to launch via Steam: {ex.Message}");
            return false;
        }
    }

    private static string? FindSteamBinary()
    {
        var candidates = new[]
        {
            "/usr/bin/steam",
            "/usr/local/bin/steam",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".steam", "steam", "steam.sh"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Steam", "steam.sh")
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}
