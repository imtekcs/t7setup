using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

internal sealed record InstallManifest(string BackupFolder, IReadOnlyList<string> Files);

public class PatchInstaller
{
    private const string ManifestFileName = "T7PatchInstaller.install.json";

    // Instance-scoped seam for deterministic filesystem-failure tests.
    internal Action<string, string> CopyFile { get; init; } =
        (source, destination) => File.Copy(source, destination, overwrite: true);

    public record PlannedFile(string RelativePath, string SourcePath, string DestPath, bool WillOverwrite);
    private sealed record RollbackEntry(string Destination, string? Snapshot);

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

        cancellationToken.ThrowIfCancellationRequested();
        string? backupRoot = null;
        var rollbackRoot = Path.Combine(Path.GetTempPath(), "T7Patch_Rollback_" + Guid.NewGuid().ToString("N"));
        var affected = new List<RollbackEntry>();
        var cleanupRollback = true;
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
                Directory.CreateDirectory(Path.GetDirectoryName(file.DestPath)!);
                string? snapshot = null;
                // Recheck existence immediately before taking the recovery snapshot.
                if (File.Exists(file.DestPath))
                {
                    snapshot = Path.Combine(rollbackRoot, file.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(snapshot)!);
                    CopyFile(file.DestPath, snapshot);
                    if (backupRoot != null)
                    {
                        var backupFile = Path.Combine(backupRoot, file.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
                        CopyFile(snapshot, backupFile);
                        progress?.Report($"Backed up: {file.RelativePath}");
                        Logger.Info($"Backup: {file.RelativePath}");
                    }
                }

                // A failed snapshot must never register an untouched original for deletion.
                // A failed destination copy must already be registered for recovery.
                affected.Add(new RollbackEntry(file.DestPath, snapshot));
                CopyFile(file.SourcePath, file.DestPath);
                progress?.Report($"Installed: {file.RelativePath}");
                Logger.Info($"Installed: {file.RelativePath}");
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                progress?.Report("Windows install complete. Run the T7 patch executable before launching the game.");
            else
            {
                progress?.Report("Linux install complete.");
                PrintLinuxLaunchHelp(progress);
            }

            var manifest = new InstallManifest(backupRoot ?? string.Empty,
                plan.Select(file => file.RelativePath).ToArray());
            File.WriteAllText(Path.Combine(game.Path, ManifestFileName),
                JsonSerializer.Serialize(manifest, PatchInstallerJsonSerializerContext.Default.InstallManifest));
        }
        catch (Exception installationError)
        {
            cleanupRollback = false;
            ReportRecovery("Installation failed. Restoring affected files...", progress);
            var recoveryErrors = new List<Exception>();
            foreach (var entry in affected.AsEnumerable().Reverse())
            {
                try
                {
                    if (entry.Snapshot != null)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(entry.Destination)!);
                        CopyFile(entry.Snapshot, entry.Destination);
                    }
                    else
                        File.Delete(entry.Destination);
                }
                catch (Exception recoveryError)
                {
                    recoveryErrors.Add(new IOException($"Could not recover '{entry.Destination}'.", recoveryError));
                    ReportRecovery($"Could not recover '{entry.Destination}': {recoveryError.Message}", progress);
                }
            }

            if (recoveryErrors.Count > 0)
            {
                var message = $"Installation failed and rollback was incomplete. Recovery data retained at: {rollbackRoot}";
                ReportRecovery(message, progress);
                var error = new AggregateException(message,
                    new[] { installationError }.Concat(recoveryErrors));
                error.Data["RollbackDirectory"] = rollbackRoot;
                throw error;
            }

            cleanupRollback = true;
            ReportRecovery("Installation rolled back after a failure.", progress);
            throw;
        }
        finally
        {
            if (cleanupRollback)
            {
                try
                {
                    if (Directory.Exists(rollbackRoot))
                        Directory.Delete(rollbackRoot, recursive: true);
                }
                catch (Exception ex)
                {
                    ReportRecovery($"Could not clean rollback data at '{rollbackRoot}': {ex.Message}", progress);
                }
            }
        }
    }

    private static void ReportRecovery(string message, IProgress<string>? progress)
    {
        // A failing observer or logger must not interrupt recovery or hide its cause.
        try { progress?.Report(message); } catch { }
        try { Logger.Warn(message); } catch { }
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
                ? null : Path.Combine(manifest.BackupFolder, relativePath);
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
            return JsonSerializer.Deserialize(File.ReadAllText(path),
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
