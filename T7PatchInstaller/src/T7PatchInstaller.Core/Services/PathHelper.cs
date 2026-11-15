using System.Runtime.InteropServices;

namespace T7PatchInstaller.Core.Services;

public static class PathHelper
{
    /// <summary>
    /// Returns the current user's Downloads folder, including relocated folders on Windows.
    /// Falls back to ~/Downloads if detection fails.
    /// </summary>
    public static string GetDownloadsFolder()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var known = TryGetWindowsKnownDownloads();
                if (!string.IsNullOrEmpty(known) && Directory.Exists(known))
                    return known;
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // XDG user dirs
                var xdg = Environment.GetEnvironmentVariable("XDG_DOWNLOAD_DIR");
                if (!string.IsNullOrEmpty(xdg))
                {
                    xdg = ExpandHome(xdg);
                    if (Directory.Exists(xdg))
                        return xdg;
                }

                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var userDirs = Path.Combine(home, ".config", "user-dirs.dirs");
                if (File.Exists(userDirs))
                {
                    foreach (var line in File.ReadAllLines(userDirs))
                    {
                        var trimmed = line.Trim();
                        if (!trimmed.StartsWith("XDG_DOWNLOAD_DIR", StringComparison.Ordinal))
                            continue;
                        var eq = trimmed.IndexOf('=');
                        if (eq < 0) continue;
                        var value = trimmed[(eq + 1)..].Trim().Trim('"');
                        value = ExpandHome(value);
                        if (Directory.Exists(value))
                            return value;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Downloads folder detection failed: {ex.Message}");
        }

        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        return fallback;
    }

    private static string ExpandHome(string path)
    {
        if (path.StartsWith("$HOME", StringComparison.Ordinal))
            path = path.Replace("$HOME", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        if (path.StartsWith("~/", StringComparison.Ordinal) || path == "~")
            path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path.TrimStart('~').TrimStart('/'));
        return path;
    }

    private static string? TryGetWindowsKnownDownloads()
    {
        try
        {
            // FOLDERID_Downloads = {374DE290-123F-4565-9164-39C4925E467B}
            var folderId = new Guid("374DE290-123F-4565-9164-39C4925E467B");
            var hr = SHGetKnownFolderPath(folderId, 0, IntPtr.Zero, out var pPath);
            if (hr != 0 || pPath == IntPtr.Zero)
                return null;
            try
            {
                return Marshal.PtrToStringUni(pPath);
            }
            finally
            {
                Marshal.FreeCoTaskMem(pPath);
            }
        }
        catch
        {
            return null;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
        uint dwFlags,
        IntPtr hToken,
        out IntPtr ppszPath);
}
