using System.Runtime.InteropServices;
using System.Text;

namespace T7PatchInstaller.Core.Services;

public static class DiagnosticsExporter
{
    public static string Export(string destinationPath, string? selectedGamePath = null)
    {
        var report = new StringBuilder()
            .AppendLine("T7 Patch Installer diagnostics")
            .AppendLine($"Installer version: {SelfUpdater.CurrentVersion}")
            .AppendLine($"OS: {RuntimeInformation.OSDescription}")
            .AppendLine($"Architecture: {RuntimeInformation.OSArchitecture}")
            .AppendLine($"Process architecture: {RuntimeInformation.ProcessArchitecture}")
            .AppendLine($".NET: {Environment.Version}")
            .AppendLine($"64-bit process: {Environment.Is64BitProcess}")
            .AppendLine($"Selected game folder name: {GetSafeFolderName(selectedGamePath)}")
            .AppendLine($"Log file name: {GetSafeFileName(Logger.LogPath)}")
            .ToString();

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        File.WriteAllText(destinationPath, report);
        return destinationPath;
    }

    private static string GetSafeFolderName(string? path)
        => string.IsNullOrWhiteSpace(path) ? "(none)" : Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));

    private static string GetSafeFileName(string? path)
        => string.IsNullOrWhiteSpace(path) ? "(none)" : Path.GetFileName(path);
}
