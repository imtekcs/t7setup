using System.ComponentModel;
using System.Diagnostics;

namespace T7Setup.Core.Services;

/// <summary>Opens the project page in the default browser. Only the fixed project URL is ever opened.</summary>
public static class ProjectLink
{
    public static bool TryOpen()
    {
        try
        {
            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo(AppInfo.ProjectUrl) { UseShellExecute = true });
            else if (OperatingSystem.IsLinux())
                Process.Start(new ProcessStartInfo("xdg-open", AppInfo.ProjectUrl) { UseShellExecute = false });
            else
                return false;
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }
}