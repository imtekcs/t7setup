using System.Diagnostics;
using System.Runtime.InteropServices;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

public class PatchInstaller
{
    public record PlannedFile(string RelativePath, string SourcePath, string DestPath, bool WillOverwrite);

    public static string GetWindowsPatchInstallDir(string version)
    {
        var safe = string.Join("_", version.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "T7Patch",
            safe);
    }

    public List<PlannedFile> Plan(string extractedPatchFolder, string destRoot)
    {
        var plan = new List<PlannedFile>();
        foreach (var sourceFile in Directory.GetFiles(extractedPatchFolder, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(extractedPatchFolder, sourceFile);
            // Skip XML docs
            if (relative.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                continue;
            var dest = Path.Combine(destRoot, relative);
            plan.Add(new PlannedFile(relative, sourceFile, dest, File.Exists(dest)));
        }
        return plan;
    }

    /// <summary>
    /// Windows: install standalone package under %LocalAppData%/T7Patch/{version} and optionally launch it.
    /// Linux: install files into the game folder.
    /// </summary>
    public string Install(
        GameInstall game,
        string extractedPatchFolder,
        string version,
        bool createBackup,
        bool dryRun,
        bool launchAfterInstall,
        IProgress<string>? progress = null)
    {
        var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        var destRoot = isWindows
            ? GetWindowsPatchInstallDir(version)
            : game.Path;

        var plan = Plan(extractedPatchFolder, destRoot);
        var overwrites = plan.Where(p => p.WillOverwrite).ToList();

        progress?.Report(isWindows
            ? $"Windows install folder: {destRoot}"
            : $"Game folder install: {destRoot}");
        progress?.Report($"Files to install: {plan.Count} ({overwrites.Count} will overwrite existing files)");

        if (dryRun)
        {
            progress?.Report("[DRY-RUN] No files will be changed.");
            foreach (var f in plan)
            {
                var flag = f.WillOverwrite ? "OVERWRITE" : "NEW";
                progress?.Report($"  [{flag}] {f.RelativePath}");
            }
            return destRoot;
        }

        string? backupRoot = null;
        if (createBackup && overwrites.Count > 0)
        {
            backupRoot = Path.Combine(destRoot, "T7Patch_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupRoot);
            progress?.Report($"Backup folder: {backupRoot}");
        }

        Directory.CreateDirectory(destRoot);

        foreach (var file in plan)
        {
            var destDir = Path.GetDirectoryName(file.DestPath)!;
            Directory.CreateDirectory(destDir);

            if (file.WillOverwrite && backupRoot != null)
            {
                var backupFile = Path.Combine(backupRoot, file.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
                File.Copy(file.DestPath, backupFile, overwrite: true);
                progress?.Report($"Backed up: {file.RelativePath}");
            }

            File.Copy(file.SourcePath, file.DestPath, overwrite: true);
            progress?.Report($"Installed: {file.RelativePath}");
            Logger.Info($"Installed: {file.RelativePath}");
        }

        if (isWindows)
        {
            progress?.Report("Windows install complete.");
            progress?.Report("Run the T7 patch executable BEFORE launching Black Ops 3.");
            progress?.Report($"Patch location: {destRoot}");

            if (launchAfterInstall)
                TryLaunchWindowsPatch(destRoot, progress);
        }
        else
        {
            progress?.Report("Linux install complete.");
            PrintLinuxLaunchHelp(progress);
        }

        return destRoot;
    }

    public static bool TryLaunchWindowsPatch(string installDir, IProgress<string>? progress = null)
    {
        try
        {
            // Prefer known names, then any non-config exe
            var candidates = new[]
            {
                "t7patch.exe",
                "t7dwidm_protect.exe",
                "T7Patch.exe"
            };

            string? exe = candidates
                .Select(n => Path.Combine(installDir, n))
                .FirstOrDefault(File.Exists);

            exe ??= Directory.GetFiles(installDir, "*.exe", SearchOption.AllDirectories)
                .FirstOrDefault(f => !f.EndsWith(".config", StringComparison.OrdinalIgnoreCase));

            if (exe is null)
            {
                progress?.Report("Could not find patch executable to launch.");
                return false;
            }

            progress?.Report($"Launching: {exe}");
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            progress?.Report($"Failed to launch patch: {ex.Message}");
            Logger.Warn($"Failed to launch patch: {ex.Message}");
            return false;
        }
    }

    public static void PrintLinuxLaunchHelp(IProgress<string>? progress = null)
    {
        const string options = "WINEDLLOVERRIDES=\"t7patch=n,b\" %command%";

        void Write(string msg)
        {
            progress?.Report(msg);
            Logger.Info(msg);
        }

        Write("");
        Write("Linux / Steam Deck – set these Launch Options in Steam:");
        Write("  " + options);
        Write("Also use a recent Proton version (Proton Experimental or GE recommended).");
        Write("Edit t7patch.conf in the game folder if you need a network password or other settings.");
    }
}
