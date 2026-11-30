using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

internal sealed record InstallManifest(
    string BackupFolder,
    IReadOnlyList<string> Files,
    int Version = 1,
    IReadOnlyList<string>? BackedUpFiles = null,
    IReadOnlyList<string>? OverwrittenFiles = null);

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
        var gameRoot = Path.GetFullPath(game.Path);
        var plan = Plan(extractedPatchFolder, gameRoot);
        var overwrites = plan.Where(p => p.WillOverwrite).ToList();
        progress?.Report($"Files to install: {plan.Count} ({overwrites.Count} will overwrite existing files)");

        var hasExistingInstall = HasInstallRecord(gameRoot);
        if (dryRun)
        {
            if (hasExistingInstall)
                progress?.Report("[DRY-RUN] Warning: this folder already has a T7 Setup install record. A real install would be refused until the tracked patch is uninstalled.");
            progress?.Report("[DRY-RUN] No files will be changed.");
            foreach (var f in plan)
            {
                var flag = f.WillOverwrite ? "OVERWRITE" : "NEW";
                progress?.Report($"  [{flag}] {f.RelativePath}");
            }
            return;
        }

        if (hasExistingInstall)
            throw new ExistingInstallException(
                "This game folder already has a T7 Setup install record (T7PatchInstaller.install.json). " +
                "Uninstall the tracked patch first (T7Setup --uninstall or the GUI Uninstall button), which restores any backed-up originals, then install again. " +
                "Installing over it would record already-patched files as the originals. " +
                "If Uninstall reports nothing to uninstall, the record is unreadable: check it, then move it out of the game folder.");

        EnsureNoLinksBelow(gameRoot, plan.Select(file => file.DestPath));

        cancellationToken.ThrowIfCancellationRequested();
        string? backupRoot = null;
        var rollbackRoot = Path.Combine(Path.GetTempPath(), "T7Patch_Rollback_" + Guid.NewGuid().ToString("N"));
        var affected = new List<RollbackEntry>();
        var backedUpFiles = new List<string>();
        var overwrittenFiles = new List<string>();
        var cleanupRollback = true;
        if (createBackup && overwrites.Count > 0)
        {
            backupRoot = Path.Combine(gameRoot, "T7Patch_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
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
                    overwrittenFiles.Add(file.RelativePath);
                    snapshot = Path.Combine(rollbackRoot, file.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(snapshot)!);
                    CopyFile(file.DestPath, snapshot);
                    if (backupRoot != null)
                    {
                        var backupFile = Path.Combine(backupRoot, file.RelativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
                        CopyFile(snapshot, backupFile);
                        backedUpFiles.Add(file.RelativePath);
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
                plan.Select(file => file.RelativePath).ToArray(), 2,
                backedUpFiles.ToArray(), overwrittenFiles.ToArray());
            File.WriteAllText(Path.Combine(gameRoot, ManifestFileName),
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
            RemoveBackupFolderIfEmpty(backupRoot);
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

    public static bool HasInstallRecord(string gamePath) =>
        File.Exists(Path.Combine(Path.GetFullPath(gamePath), ManifestFileName));

    private static void RemoveBackupFolderIfEmpty(string? backupRoot)
    {
        try
        {
            if (backupRoot != null && Directory.Exists(backupRoot) &&
                !Directory.EnumerateFileSystemEntries(backupRoot).Any())
                Directory.Delete(backupRoot);
        }
        catch
        {
            // An empty leftover folder is harmless; never mask the install failure.
        }
    }

    // Only components below the game folder are checked, so a symlinked
    // Steam library or game folder itself is still allowed.
    private static void EnsureNoLinksBelow(string gameRoot, IEnumerable<string> destinations)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameRoot));
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        foreach (var destination in destinations)
        {
            var current = Path.GetFullPath(destination);
            while (current.Length > root.Length && current.StartsWith(root, comparison))
            {
                FileSystemInfo info = Directory.Exists(current)
                    ? new DirectoryInfo(current)
                    : new FileInfo(current);
                if (info.LinkTarget is not null)
                    throw new InvalidDataException(
                        $"Install path contains a link or reparse point: '{current}'. No changes made.");
                current = Path.GetDirectoryName(current)!;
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
        if (manifest is null)
            return false;
        ValidateRecoveryPaths(gamePath, manifest);
        return RestoreValidatedBackup(gamePath, manifest, progress);
    }

    private static bool RestoreValidatedBackup(
        string gamePath, InstallManifest manifest, IProgress<string>? progress)
    {
        if (string.IsNullOrWhiteSpace(manifest.BackupFolder) ||
            !Directory.Exists(manifest.BackupFolder))
            return false;
        var filesToRestore = manifest.Version == 1
            ? manifest.Files
            : manifest.BackedUpFiles!;
        foreach (var relativePath in filesToRestore)
        {
            var backupPath = Path.Combine(manifest.BackupFolder, relativePath);
            var destinationPath = Path.Combine(gamePath, relativePath);
            if (!File.Exists(backupPath))
                throw new InvalidDataException(
                    $"Required backup disappeared for '{relativePath}'. Recovery stopped.");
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
        if (manifest is not null) ValidateRecoveryPaths(game.Path, manifest);
        if (manifest is null)
            return 0;
        var restored = RestoreValidatedBackup(game.Path, manifest, progress);
        var comparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
        var preservedFiles = new HashSet<string>(
            manifest.Version == 1 ? manifest.Files : manifest.BackedUpFiles!,
            comparer);
        var removed = 0;
        foreach (var relativePath in manifest.Files)
        {
            if (preservedFiles.Contains(relativePath))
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

    private static void ValidateRecoveryPaths(string gamePath, InstallManifest manifest)
    {
        if (manifest.Files is null)
            throw new InvalidDataException("Recovery manifest has no file list.");

        var gameRoot = Path.GetFullPath(gamePath);
        var normalizedDestinations = new HashSet<string>(
            OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal);
        string? backupRoot = null;

        if (!string.IsNullOrWhiteSpace(manifest.BackupFolder))
        {
            if (!Path.IsPathFullyQualified(manifest.BackupFolder))
                throw new InvalidDataException("Recovery backup folder must be absolute.");

            backupRoot = Path.GetFullPath(manifest.BackupFolder);
            EnsureRecoveryChild(gameRoot, backupRoot);
        }

        foreach (var relativePath in manifest.Files)
        {
            if (string.IsNullOrWhiteSpace(relativePath) ||
                Path.IsPathRooted(relativePath) ||
                relativePath.Contains(':'))
                throw new InvalidDataException("Invalid recovery file path.");

            var segments = relativePath.Replace('\\', '/').Split('/');
            if (segments.Any(segment =>
                    string.IsNullOrWhiteSpace(segment) ||
                    segment == "." ||
                    segment == ".." ||
                    segment.EndsWith(' ') ||
                    segment.EndsWith('.')))
                throw new InvalidDataException("Unsafe recovery file path.");

            var destination = Path.GetFullPath(Path.Combine(gameRoot, relativePath));
            EnsureRecoveryChild(gameRoot, destination);

            if (!normalizedDestinations.Add(destination))
                throw new InvalidDataException(
                    "Recovery manifest contains duplicate normalized destinations.");

            if (backupRoot is not null)
            {
                var comparison = OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                var protectedRoot = Path.TrimEndingDirectorySeparator(backupRoot);
                var protectedPrefix = protectedRoot + Path.DirectorySeparatorChar;

                if (string.Equals(destination, protectedRoot, comparison) ||
                    destination.StartsWith(protectedPrefix, comparison))
                    throw new InvalidDataException(
                        "Recovery cannot target its active backup directory.");
            }

            if (string.Equals(
                    destination,
                    Path.Combine(gameRoot, ManifestFileName),
                    OperatingSystem.IsWindows()
                        ? StringComparison.OrdinalIgnoreCase
                        : StringComparison.Ordinal))
                throw new InvalidDataException("Recovery cannot target its own manifest.");

            if (backupRoot is not null)
            {
                var backup = Path.GetFullPath(Path.Combine(backupRoot, relativePath));
                EnsureRecoveryChild(backupRoot, backup);
            }
        }
        ValidateBackupInventory(manifest);
    }

    private static void ValidateBackupInventory(InstallManifest manifest)
    {
        var comparer = OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

        var tracked = new HashSet<string>(comparer);
        foreach (var file in manifest.Files)
        {
            if (string.IsNullOrWhiteSpace(file) || !tracked.Add(file))
                throw new InvalidDataException("Invalid or duplicate tracked file.");
        }

        IReadOnlyList<string> required;
        if (manifest.Version == 2)
        {
            if (manifest.BackedUpFiles is null)
                throw new InvalidDataException("Missing backup inventory.");

            var seen = new HashSet<string>(comparer);
            foreach (var file in manifest.BackedUpFiles)
            {
                if (string.IsNullOrWhiteSpace(file) ||
                    !tracked.Contains(file) || !seen.Add(file))
                    throw new InvalidDataException("Invalid backup inventory.");
            }
            if (manifest.OverwrittenFiles is null)
                throw new InvalidDataException(
                    "Missing overwrite inventory. No changes made.");

            var overwritten = new HashSet<string>(comparer);
            foreach (var file in manifest.OverwrittenFiles)
            {
                if (string.IsNullOrWhiteSpace(file) ||
                    !tracked.Contains(file) || !overwritten.Add(file))
                    throw new InvalidDataException("Invalid overwrite inventory.");
            }

            if (!seen.IsSubsetOf(overwritten))
                throw new InvalidDataException(
                    "Backup inventory includes a file not recorded as overwritten.");

            if (!overwritten.SetEquals(seen))
                throw new InvalidDataException(
                    "An overwritten file has no original backup. No changes made.");

            required = manifest.BackedUpFiles;
        }
        else if (manifest.Version == 1)
        {
            // Legacy manifests do not distinguish new files from lost backups.
            if (string.IsNullOrWhiteSpace(manifest.BackupFolder))
                throw new InvalidDataException(
                    "Legacy recovery has no reliable backup inventory. No changes made.");
            required = manifest.Files;
        }
        else
        {
            throw new InvalidDataException("Unsupported manifest version.");
        }

        if (required.Count == 0)
            return;

        if (string.IsNullOrWhiteSpace(manifest.BackupFolder) ||
            !Directory.Exists(manifest.BackupFolder))
            throw new InvalidDataException(
                "Required backup folder is missing. No changes made.");

        foreach (var file in required)
        {
            if (!File.Exists(Path.Combine(manifest.BackupFolder, file)))
                throw new InvalidDataException(
                    $"Required backup is missing for '{file}'. No changes made.");
        }
    }

    private static void EnsureRecoveryChild(string root, string candidate)
    {
        var prefix = Path.TrimEndingDirectorySeparator(root)
            + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!candidate.StartsWith(prefix, comparison))
            throw new InvalidDataException("Recovery path escapes its allowed folder.");

        EnsureNoRecoveryLinks(candidate);
    }

    private static void EnsureNoRecoveryLinks(string path)
    {
        // Check parents before children, including the leaf itself.
        var components = new Stack<string>();
        string? current = Path.GetFullPath(path);
        while (current is not null)
        {
            components.Push(current);
            current = Path.GetDirectoryName(current);
        }

        while (components.Count > 0)
        {
            var component = components.Pop();
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(component);
            }
            catch (FileNotFoundException)
            {
                continue;
            }
            catch (DirectoryNotFoundException)
            {
                continue;
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException(
                    $"Recovery path contains a link or reparse point: '{component}'. No changes made.");
        }
    }

    private static InstallManifest? LoadManifest(string gamePath)
    {
        var path = Path.Combine(gamePath, ManifestFileName);
        EnsureNoRecoveryLinks(path);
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
