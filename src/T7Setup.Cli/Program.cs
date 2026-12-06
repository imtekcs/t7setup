using System.Runtime.InteropServices;
using T7Setup.Core.Models;
using T7Setup.Core.Services;

// ---------- CLI flags ----------
bool dryRun = args.Any(a => a is "--dry-run" or "-n");
bool skipUpdateCheck = args.Any(a => a is "--skip-update-check");
bool assumeYes = args.Any(a => a is "--yes" or "-y");
bool installRequested = args.Any(a => a == "--install");
bool forceInvalidPath = args.Any(a => a == "--force");
bool uninstallRequested = args.Any(a => a == "--uninstall");
bool restoreRequested = args.Any(a => a == "--restore");
if (args.Any(a => a == "--backup") && args.Any(a => a == "--no-backup"))
{
    Console.Error.WriteLine("--backup and --no-backup cannot be used together.");
    return 2;
}
bool? backupOverride = args.Any(a => a == "--backup")
    ? true
    : args.Any(a => a == "--no-backup")
        ? false
        : null;
string? requestedPath = GetOptionValue(args, "--path");
string? requestedRepo = GetOptionValue(args, "--repo");

if (args.Any(a => a is "--help" or "-h"))
{
    PrintUsage();
    return 0;
}
if (args.Any(a => a is "--version" or "-v"))
{
    Console.WriteLine(SelfUpdater.CurrentVersion);
    return 0;
}
if ((uninstallRequested ? 1 : 0) + (restoreRequested ? 1 : 0) + (installRequested ? 1 : 0) > 1)
{
    Console.Error.WriteLine("--install, --uninstall and --restore cannot be combined.");
    return 2;
}
if ((uninstallRequested || restoreRequested) && dryRun)
{
    Console.Error.WriteLine("--dry-run is not supported with --uninstall or --restore.");
    return 2;
}
if (assumeYes && !dryRun && !installRequested && !uninstallRequested && !restoreRequested)
{
    Console.Error.WriteLine("Unattended installation requires --install.");
    return 2;
}

Logger.Initialize();
Logger.Info($"T7 Setup CLI v{SelfUpdater.CurrentVersion} starting (dryRun={dryRun})");

Console.Title = "T7 Setup";
Console.WriteLine("========================================");
Console.WriteLine($"   T7 Setup v{SelfUpdater.CurrentVersion} (CLI)");
Console.WriteLine("   Cross-platform (Windows + Linux)");
Console.WriteLine($"   {AppInfo.ProjectUrl}");
Console.WriteLine("========================================");
if (dryRun) Console.WriteLine("   *** DRY-RUN MODE – no files will be changed ***");
Console.WriteLine();

if (!skipUpdateCheck)
    await SelfUpdater.CheckForUpdateAsync();

var os = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows"
       : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "Linux"
       : "Unsupported";

Console.WriteLine($"Detected OS: {os}");
if (os == "Unsupported")
{
    Logger.Error("Unsupported operating system.");
    return 1;
}
Console.WriteLine();

bool steamRunning = SteamHelper.IsSteamRunning();
Console.WriteLine(steamRunning
    ? "Steam client: running"
    : "Steam client: not detected (you can still install)");
if (!steamRunning && !assumeYes && !uninstallRequested && !restoreRequested && SteamPathFinder.FindInstalls().Count > 0)
{
    Console.Write("Steam does not appear to be running. Continue anyway? (Y/n): ");
    var steamCont = Console.ReadLine()?.Trim().ToLowerInvariant();
    if (steamCont is "n" or "no")
    {
        Logger.Info("User aborted because Steam was not running.");
        return 0;
    }
}
Console.WriteLine();

var config = AppConfig.Load();

Console.WriteLine(requestedPath is null
    ? "Searching for Call of Duty: Black Ops III..."
    : "Using the game path supplied on the command line...");
var installs = new List<GameInstall>();

if (requestedPath is null)
{
    try { installs.AddRange(SteamPathFinder.FindInstalls()); }
    catch (Exception ex) { Logger.Warn($"Steam detection error: {ex.Message}"); }

    installs.AddRange(MicrosoftStorePathFinder.FindInstalls());

    if (!string.IsNullOrEmpty(config.LastGamePath) && Directory.Exists(config.LastGamePath))
    {
        if (!installs.Any(i => string.Equals(i.Path, config.LastGamePath, StringComparison.OrdinalIgnoreCase)))
        {
            installs.Insert(0, new GameInstall
            {
                Path = config.LastGamePath,
                Type = InstallType.Native,
                DisplayName = "Last used"
            });
        }
    }
}

installs = installs
    .GroupBy(i => i.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
             StringComparer.OrdinalIgnoreCase)
    .Select(g => g.First())
    .ToList();

GameInstall? selected = requestedPath is null
    ? null
    : Directory.Exists(requestedPath)
        ? new GameInstall { Path = requestedPath, Type = InstallType.Native, DisplayName = "Command line" }
        : null;

if (requestedPath is not null && selected is null)
{
    Logger.Error($"The supplied game path does not exist: {requestedPath}");
    return 1;
}

if (selected is null && installs.Count == 0)
{
    Console.WriteLine("No automatic installations found.");
    selected = AskManualPath();
    if (selected is null) return 1;
}
else if (selected is null)
{
    Console.WriteLine($"Found {installs.Count} installation(s):");
    for (int i = 0; i < installs.Count; i++)
    {
        Console.WriteLine($"  [{i + 1}] {installs[i]}");
        if (!string.IsNullOrEmpty(installs[i].Warning))
            Console.WriteLine($"      [!] {installs[i].Warning}");
    }
    Console.WriteLine($"  [{installs.Count + 1}] Enter path manually");
    Console.WriteLine();

    Console.Write("Select an option: ");
    if (!int.TryParse(Console.ReadLine(), out int choice) || choice < 1 || choice > installs.Count + 1)
    {
        Logger.Error("Invalid selection.");
        return 1;
    }

    selected = choice == installs.Count + 1
        ? AskManualPath()
        : installs[choice - 1];

    if (selected is null) return 1;
}

var (isValid, reason) = GameValidator.Validate(selected.Path);
Console.WriteLine();
Console.WriteLine($"Validation: {reason}");
if (!isValid)
{
    if (UnattendedPolicy.ShouldRefuseInvalidFolder(assumeYes, forceInvalidPath, dryRun))
    {
        Logger.Error("Refusing to install: the folder failed Black Ops 3 validation. Re-run with --force to install anyway.");
        return 1;
    }
    Console.Write("This does not look like a BO3 folder. Continue anyway? (y/N): ");
    var cont = assumeYes ? "y" : Console.ReadLine()?.Trim().ToLowerInvariant();
    if (assumeYes) Console.WriteLine("y (--force)");
    if (cont is not ("y" or "yes"))
    {
        Logger.Info("User aborted after failed validation.");
        return 1;
    }
}

var (hasPatch, patchDetails) = GameValidator.DetectExistingPatch(selected.Path);
if (hasPatch)
    Console.WriteLine($"Existing T7-related files detected: {patchDetails}");
else
    Console.WriteLine("No existing T7 patch files detected.");

Console.WriteLine();
Console.WriteLine($"Selected: {selected}");
Console.WriteLine();

if (uninstallRequested || restoreRequested)
{
    var recoveryInstaller = new PatchInstaller();
    var recoveryProgress = new SynchronousProgress<string>(msg =>
    {
        if (string.IsNullOrEmpty(msg) || ProgressMessages.IsLoggedSeparately(msg)) return;
        Console.WriteLine($"  → {msg}");
    });
    var actionText = uninstallRequested ? "Uninstall the tracked patch" : "Restore the latest backup";
    if (!assumeYes)
    {
        Console.Write($"{actionText} in {selected.Path}? (y/N): ");
        var answer = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (answer is not ("y" or "yes"))
        {
            Logger.Info("User cancelled before recovery.");
            return 0;
        }
    }

    try
    {
        if (uninstallRequested)
        {
            var tracked = recoveryInstaller.Uninstall(selected, recoveryProgress);
            Console.WriteLine(tracked == 0
                ? "Nothing to uninstall: no install record in this game folder."
                : "Uninstall finished.");
        }
        else
        {
            var restored = recoveryInstaller.RestoreLatestBackup(selected.Path, recoveryProgress);
            Console.WriteLine(restored
                ? "Backup restored."
                : "Nothing to restore: the installer recorded no backup for this game folder.");
        }
    }
    catch (Exception ex)
    {
        Logger.Error(uninstallRequested ? "Uninstall failed" : "Restore failed", ex);
        Console.WriteLine($"Log file: {Logger.LogPath}");
        return 1;
    }

    Console.WriteLine($"Log file: {Logger.LogPath}");
    return 0;
}

if (!dryRun && PatchInstaller.HasInstallRecord(selected.Path))
{
    Logger.Error("This game folder already has a T7 Setup install record. Run T7Setup --uninstall on it first (or use Uninstall in the GUI), then install again.");
    return 1;
}

var repos = PatchRepo.KnownRepos;
var preferredRepoIndex = PatchRepoSelection.IndexOfPreferred(repos, config.PreferredRepo);
var defaultRepoIndex = Math.Max(0, preferredRepoIndex);
Console.WriteLine("Available patch sources:");
for (int i = 0; i < repos.Count; i++)
{
    var marker = i == preferredRepoIndex ? " (preferred)" : "";
    Console.WriteLine($"  [{i + 1}] {repos[i].DisplayName}{marker}");
}
PatchRepo? chosenRepo;
if (!string.IsNullOrWhiteSpace(requestedRepo))
{
    chosenRepo = repos.FirstOrDefault(r =>
        string.Equals(r.FullName, requestedRepo, StringComparison.OrdinalIgnoreCase))
        ;
    if (chosenRepo is null)
    {
        Logger.Error($"Unknown patch repository '{requestedRepo}'.");
        return 1;
    }
}
else if (assumeYes)
{
    chosenRepo = repos[defaultRepoIndex];
    Console.WriteLine($"Using patch source: {chosenRepo.DisplayName}");
}
else
{
    Console.Write($"Select source [1-{repos.Count}] (default {defaultRepoIndex + 1}): ");
    var repoInput = Console.ReadLine()?.Trim();
    int repoIndex = PatchRepoSelection.ParseSelection(repoInput, repos.Count, defaultRepoIndex);
    chosenRepo = repos[repoIndex];
}
if (chosenRepo is null)
    return 1;
config.PreferredRepo = chosenRepo.FullName;

bool createBackup;
if (backupOverride.HasValue)
{
    createBackup = backupOverride.Value;
}
else if (assumeYes)
{
    createBackup = config.CreateBackupByDefault;
}
else
{
    Console.Write("Create backup of files that will be overwritten? (Y/n): ");
    var backupInput = Console.ReadLine()?.Trim().ToLowerInvariant();
    createBackup = string.IsNullOrEmpty(backupInput) || backupInput is "y" or "yes";
}

Console.WriteLine();
Console.WriteLine($"Fetching latest release from {chosenRepo.FullName}...");

var downloader = new GitHubDownloader();
string version, assetName, downloadUrl;

try
{
    (version, assetName, downloadUrl) = await downloader.GetLatestReleaseAsync(chosenRepo);
    Console.WriteLine($"Latest version : {version}");
    Console.WriteLine($"Asset          : {assetName}");
}
catch (Exception ex)
{
    Logger.Error("Failed to get release information", ex);
    Console.WriteLine($"Log file: {Logger.LogPath}");
    return 1;
}

var statusProgress = new SynchronousProgress<string>(msg =>
{
    if (string.IsNullOrEmpty(msg) || ProgressMessages.IsLoggedSeparately(msg)) return;
    Console.WriteLine($"  → {msg}");
});
var lastPct = -1;
var downloadProgress = new SynchronousProgress<double>(pct =>
{
    var whole = (int)pct;
    if (whole == lastPct) return;
    lastPct = whole;
    Console.Write($"\r  → Downloading... {pct:F0}%   ");
    if (pct >= 100) Console.WriteLine();
});

string extractFolder = Path.Combine(Path.GetTempPath(), "T7Patch_Extract_" + Guid.NewGuid().ToString("N"));

try
{
    await downloader.DownloadAndExtractAsync(downloadUrl, extractFolder, downloadProgress, statusProgress);
}
catch (Exception ex)
{
    Logger.Error("Download / extract failed", ex);
    Console.WriteLine($"Log file: {Logger.LogPath}");
    return 1;
}

var installer = new PatchInstaller();
var plan = installer.Plan(extractFolder, selected.Path);
var overwrites = plan.Where(p => p.WillOverwrite).ToList();

Console.WriteLine();
Console.WriteLine($"Install plan: {plan.Count} file(s), {overwrites.Count} overwrite(s).");
if (overwrites.Count > 0)
{
    Console.WriteLine("Files that will be overwritten:");
    foreach (var f in overwrites.Take(15))
        Console.WriteLine($"  - {f.RelativePath}");
    if (overwrites.Count > 15)
        Console.WriteLine($"  ... and {overwrites.Count - 15} more");
}

if (!dryRun && !assumeYes)
{
    Console.Write("Proceed with installation? (Y/n): ");
    var proceed = Console.ReadLine()?.Trim().ToLowerInvariant();
    if (proceed is "n" or "no")
    {
        Logger.Info("User cancelled before install.");
        Cleanup(extractFolder);
        return 0;
    }
}

Console.WriteLine();
Console.WriteLine(dryRun ? "Dry-run preview:" : "Installing...");

try
{
    installer.Install(selected, extractFolder, createBackup, dryRun, statusProgress);
}
catch (ExistingInstallException ex)
{
    Logger.Error(ex.Message);
    Console.WriteLine($"Log file: {Logger.LogPath}");
    return 1;
}
catch (Exception ex)
{
    Logger.Error("Installation failed", ex);
    Console.WriteLine($"Log file: {Logger.LogPath}");
    Cleanup(extractFolder);
    return 1;
}
finally
{
    Cleanup(extractFolder);
}

if (!dryRun)
{
    config.LastGamePath = selected.Path;
    config.CreateBackupByDefault = createBackup;
    config.Save();
}

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine(dryRun ? "  Dry-run finished (no changes made)." : "  Installation finished successfully!");
Console.WriteLine("========================================");
Console.WriteLine();

if (!dryRun)
{
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
        Console.WriteLine("Next steps (Windows):");
        Console.WriteLine("  1. Run the T7 patch executable from the game folder.");
        Console.WriteLine(selected.Type == InstallType.MicrosoftStore ? "  2. Then launch Black Ops 3 from the Xbox app." : "  2. Then launch Black Ops 3 through Steam.");
        Console.WriteLine("  3. (Recommended) Set a network password for private matches.");
    }
    else
    {
        Console.WriteLine("Next steps (Linux): use the Steam launch options printed above.");
    }

    if (UnattendedPolicy.ShouldShowPostInstallMenu(assumeYes) && selected.Type != InstallType.MicrosoftStore)
    {
        Console.WriteLine();
        Console.WriteLine("Post-install actions:");
        Console.WriteLine("  [1] Open game folder");
        Console.WriteLine("  [2] Launch Black Ops 3 via Steam");
        Console.WriteLine("  [3] Open game folder, then launch via Steam");
        Console.WriteLine("  [4] Exit");
        Console.Write("Choose: ");
        var action = Console.ReadLine()?.Trim();
        switch (action)
        {
            case "1":
                SteamHelper.OpenFolder(selected.Path);
                break;
            case "2":
                if (!SteamHelper.IsSteamRunning())
                    Console.WriteLine("Warning: Steam does not appear to be running. Launch may fail.");
                SteamHelper.LaunchBo3ViaSteam();
                break;
            case "3":
                SteamHelper.OpenFolder(selected.Path);
                if (!SteamHelper.IsSteamRunning())
                    Console.WriteLine("Warning: Steam does not appear to be running. Launch may fail.");
                SteamHelper.LaunchBo3ViaSteam();
                break;
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Log file: {Logger.LogPath}");
if (!assumeYes && !Console.IsInputRedirected && !Console.IsOutputRedirected)
{
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey(true);
}
return 0;

static GameInstall? AskManualPath()
{
    Console.Write("Enter the full path to your Black Ops 3 folder: ");
    var manual = Console.ReadLine()?.Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(manual) || !Directory.Exists(manual))
    {
        Logger.Error("Invalid path.");
        return null;
    }
    return new GameInstall { Path = manual, Type = InstallType.Native, DisplayName = "Manual" };
}

static void Cleanup(string folder)
{
    try
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }
    catch { /* ignore */ }
}

static string? GetOptionValue(string[] arguments, string option)
{
    for (var i = 0; i < arguments.Length - 1; i++)
    {
        if (string.Equals(arguments[i], option, StringComparison.OrdinalIgnoreCase))
            return arguments[i + 1];
    }

    return null;
}

static void PrintUsage()
{
    Console.WriteLine("T7Setup [options]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --path <folder>          Use a specific Black Ops 3 folder");
    Console.WriteLine("  --repo <owner/name>      Select a known patch repository");
    Console.WriteLine("  --backup                 Create backups of overwritten files");
    Console.WriteLine("  --no-backup              Do not create backups");
    Console.WriteLine("  --yes, -y                Skip confirmation prompts");
    Console.WriteLine("  --install                Required with --yes for a real installation");
    Console.WriteLine("  --uninstall              Remove the tracked patch and restore backed-up originals");
    Console.WriteLine("  --restore                Restore the latest backup; keep patch files and the record");
    Console.WriteLine("  --force                  With --yes, install even if the folder fails validation");
    Console.WriteLine("  --dry-run, -n            Preview changes without modifying files");
    Console.WriteLine("  --skip-update-check      Skip the installer update check");
    Console.WriteLine("  --version, -v            Show the installer version");
    Console.WriteLine("  --help, -h               Show this help");
    Console.WriteLine();
    Console.WriteLine($"Project: {AppInfo.ProjectUrl}");
}
