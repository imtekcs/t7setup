using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

internal sealed record InstallManifest(string BackupFolder, IReadOnlyList<string> Files);

public class PatchInstaller
{
    private const string ManifestFileName = "T7PatchInstaller.install.json";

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
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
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
        var rollbackRoot = Path.Combine(Path.GetTempPath(), "T7Patch_Rollback_" + Guid.NewGuid().ToString("N"));
        var completed = new List<PlannedFile>();
        if (createBackup && overwrites.Count > 0)
        {
            backupRoot = Path.Combine(game.Path, "T7Patch_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupRoot);
            progress?.Report($"Backup folder: {backupRoot}");
        }

        try
        {
            foreach (var file in plan)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var destDir = Path.GetDirectoryName(file.DestPath)!;
                Directory.CreateDirectory(destDir);

                if (file.WillOverwrite)
                {
                    var rollbackFile = Path.Combine(rollbackRoot, file.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(rollbackFile)!);
                    File.Copy(file.DestPath, rollbackFile, overwrite: true);

                    if (backupRoot != null)
                    {
                        var backupFile = Path.Combine(backupRoot, file.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
                        File.Copy(file.DestPath, backupFile, overwrite: true);
                        progress?.Report($"Backed up: {file.RelativePath}");
                        Logger.Info($"Backup: {file.RelativePath}");
                    }
                }

                File.Copy(file.SourcePath, file.DestPath, overwrite: true);
                completed.Add(file);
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

            var manifest = new InstallManifest(
                backupRoot ?? string.Empty,
                plan.Select(file => file.RelativePath).ToArray());
            File.WriteAllText(
                Path.Combine(game.Path, ManifestFileName),
                JsonSerializer.Serialize(manifest, PatchInstallerJsonSerializerContext.Default.InstallManifest));
        }
        catch
        {
            progress?.Report("Installation failed. Restoring files changed so far...");
            foreach (var file in completed.AsEnumerable().Reverse())
            {
                var rollbackFile = Path.Combine(rollbackRoot, file.RelativePath);
                if (File.Exists(rollbackFile))
                    File.Copy(rollbackFile, file.DestPath, overwrite: true);
                else if (File.Exists(file.DestPath))
                    File.Delete(file.DestPath);
            }

            Logger.Warn("Installation rolled back after a failure.");
            throw;
        }
        finally
        {
            try
            {
                if (Directory.Exists(rollbackRoot))
                    Directory.Delete(rollbackRoot, recursive: true);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Could not clean rollback data: {ex.Message}");
            }
        }
    }

    public bool RestoreLatestBackup(string gamePath, IProgress<string>? progress = null)
        {
            var manifest = LoadManifest(gamePath);
            if (manifest is null || string.IsNullOrWhiteSpace(manifest.BackupFolder) ||
                !Directory.Exists(manifest.BackupFolder))
                return false;

            foreach (var relativePath in manifest.Files)
            {
                var backupPath = Path.Combine(manifest.BackupFolder, relativePath);
                var destinationPath = Path.Combine(gamePath, relativePath);
                if (!File.Exists(backupPath))
                    continue;

                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                File.Copy(backupPath, destinationPath, overwrite: true);
                progress?.Report($"Restored: {relativePath}");
            }

            progress?.Report($"Restored backup: {manifest.BackupFolder}");
            return true;
        }

    public int Uninstall(GameInstall game, IProgress<string>? progress = null)
        {
            var manifest = LoadManifest(game.Path);
            if (manifest is null)
                return 0;

            var restored = RestoreLatestBackup(game.Path, progress);
            var removed = 0;
            foreach (var relativePath in manifest.Files)
            {
                var backupPath = string.IsNullOrWhiteSpace(manifest.BackupFolder)
                    ? null
                    : Path.Combine(manifest.BackupFolder, relativePath);
                if (restored && backupPath is not null && File.Exists(backupPath))
                    continue;

                var destinationPath = Path.Combine(game.Path, relativePath);
                if (!File.Exists(destinationPath))
                    continue;

                File.Delete(destinationPath);
                removed++;
                progress?.Report($"Removed: {relativePath}");
            }

            File.Delete(Path.Combine(game.Path, ManifestFileName));
            progress?.Report(restored
                ? "Uninstall complete; original files were restored."
                : $"Uninstall complete; removed {removed} installed file(s).");
            return manifest.Files.Count;
        }

    private static InstallManifest? LoadManifest(string gamePath)
        {
            var path = Path.Combine(gamePath, ManifestFileName);
            if (!File.Exists(path))
                return null;

            try
            {
                return JsonSerializer.Deserialize(
                    File.ReadAllText(path),
                    PatchInstallerJsonSerializerContext.Default.InstallManifest);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Could not read install manifest: {ex.Message}");
                return null;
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

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(InstallManifest))]
internal partial class PatchInstallerJsonSerializerContext : JsonSerializerContext
{
}
