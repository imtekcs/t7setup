using System.Runtime.InteropServices;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

public class PatchInstaller
{
    public record PlannedFile(string RelativePath, string SourcePath, string DestPath, bool WillOverwrite);

    public List<PlannedFile> Plan(string extractedPatchFolder, string gamePath)
    {
        var plan = new List<PlannedFile>();
        foreach (var sourceFile in Directory.GetFiles(extractedPatchFolder, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(extractedPatchFolder, sourceFile);
            var dest = Path.Combine(gamePath, relative);
            plan.Add(new PlannedFile(relative, sourceFile, dest, File.Exists(dest)));
        }
        return plan;
    }

    public void Install(
        GameInstall game,
        string extractedPatchFolder,
        bool createBackup,
        bool dryRun,
        IProgress<string>? progress = null)
    {
        var plan = Plan(extractedPatchFolder, game.Path);
        var overwrites = plan.Where(p => p.WillOverwrite).ToList();

        progress?.Report($"Files to install: {plan.Count} ({overwrites.Count} will overwrite existing files)");

        if (dryRun)
        {
            progress?.Report("[DRY-RUN] No files will be changed.");
            foreach (var f in plan)
            {
                var flag = f.WillOverwrite ? "OVERWRITE" : "NEW";
                progress?.Report($"  [{flag}] {f.RelativePath}");
            }
            return;
        }

        string? backupRoot = null;
        if (createBackup && overwrites.Count > 0)
        {
            backupRoot = Path.Combine(game.Path, "T7Patch_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupRoot);
            progress?.Report($"Backup folder: {backupRoot}");
        }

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
                Logger.Info($"Backup: {file.RelativePath}");
            }

            File.Copy(file.SourcePath, file.DestPath, overwrite: true);
            progress?.Report($"Installed: {file.RelativePath}");
            Logger.Info($"Installed: {file.RelativePath}");
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            progress?.Report("Windows install complete. Run the T7 patch executable before launching the game.");
        }
        else
        {
            progress?.Report("Linux install complete.");
            PrintLinuxLaunchHelp(progress);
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
