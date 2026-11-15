using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using T7PatchInstaller.Core.Models;
using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Gui.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly Window _window;
    private readonly StringBuilder _log = new();
    private readonly AppConfig _config;

    private GameInstall? _selectedInstall;
    private PatchRepo? _selectedRepo;
    private string _statusText = "Ready.";
    private string _pathStatus = "";
    private string _progressText = "";
    private double _progress;
    private bool _isBusy;
    private bool _createBackup = true;
    private bool _dryRun;
    private bool _installSucceeded;

    public MainViewModel() : this(null!) { } // design-time

    public MainViewModel(Window window)
    {
        _window = window;
        _config = AppConfig.Load();
        CreateBackup = _config.CreateBackupByDefault;

        Repos = new ObservableCollection<PatchRepo>(PatchRepo.KnownRepos);
        SelectedRepo = Repos.FirstOrDefault(r => r.FullName == _config.PreferredRepo) ?? Repos.FirstOrDefault();

        Installs = new ObservableCollection<GameInstall>();

        DetectCommand = new RelayCommand(async () => await DetectAsync(), () => !IsBusy);
        BrowseCommand = new RelayCommand(async () => await BrowseAsync(), () => !IsBusy);
        InstallCommand = new RelayCommand(async () => await InstallAsync(), () => CanInstall);
        OpenFolderCommand = new RelayCommand(OpenFolder, () => CanPostInstall);
        LaunchSteamCommand = new RelayCommand(LaunchSteam, () => CanPostInstall);

        Logger.Sink = (level, msg) =>
        {
            Dispatcher.UIThread.Post(() => AppendLog($"[{level}] {msg}"));
        };

        try
        {
            Logger.Info($"Downloads folder: {PathHelper.GetDownloadsFolder()}");
        }
        catch { /* ignore */ }

        // Auto-detect on startup
        _ = DetectAsync();
    }

    public ObservableCollection<GameInstall> Installs { get; }
    public ObservableCollection<PatchRepo> Repos { get; }

    public GameInstall? SelectedInstall
    {
        get => _selectedInstall;
        set
        {
            if (SetProperty(ref _selectedInstall, value))
            {
                UpdatePathStatus();
                RaiseCanExecute();
            }
        }
    }

    public PatchRepo? SelectedRepo
    {
        get => _selectedRepo;
        set => SetProperty(ref _selectedRepo, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string PathStatus
    {
        get => _pathStatus;
        set => SetProperty(ref _pathStatus, value);
    }

    public string LogText
    {
        get => _log.ToString();
        private set { /* bound via AppendLog */ OnPropertyChanged(); }
    }

    public string ProgressText
    {
        get => _progressText;
        set => SetProperty(ref _progressText, value);
    }

    public double Progress
    {
        get => _progress;
        set => SetProperty(ref _progress, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
                RaiseCanExecute();
        }
    }

    public bool CreateBackup
    {
        get => _createBackup;
        set => SetProperty(ref _createBackup, value);
    }

    public bool DryRun
    {
        get => _dryRun;
        set => SetProperty(ref _dryRun, value);
    }

    public bool CanInstall => !IsBusy && SelectedInstall != null && SelectedRepo != null;
    public bool CanPostInstall => !IsBusy && _installSucceeded && SelectedInstall != null;

    public ICommand DetectCommand { get; }
    public ICommand BrowseCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand LaunchSteamCommand { get; }

    private async Task DetectAsync()
    {
        IsBusy = true;
        StatusText = "Searching for Black Ops 3...";
        Installs.Clear();

        await Task.Run(() =>
        {
            try
            {
                var found = new List<GameInstall>();
                found.AddRange(SteamPathFinder.FindInstalls());
                found.AddRange(EpicPathFinder.FindInstalls());

                if (!string.IsNullOrEmpty(_config.LastGamePath) && Directory.Exists(_config.LastGamePath))
                {
                    if (!found.Any(i => string.Equals(i.Path, _config.LastGamePath, StringComparison.OrdinalIgnoreCase)))
                    {
                        found.Insert(0, new GameInstall
                        {
                            Path = _config.LastGamePath,
                            Type = InstallType.Native,
                            DisplayName = "Last used"
                        });
                    }
                }

                found = found
                    .GroupBy(i => i.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var i in found)
                        Installs.Add(i);
                    SelectedInstall = Installs.FirstOrDefault();
                    StatusText = found.Count > 0
                        ? $"Found {found.Count} installation(s)."
                        : "No installations found. Use Browse.";
                });
            }
            catch (Exception ex)
            {
                Logger.Error("Detection failed", ex);
                Dispatcher.UIThread.Post(() => StatusText = "Detection failed. See log.");
            }
        });

        IsBusy = false;
    }

    private async Task BrowseAsync()
    {
        if (_window is null) return;

        var options = new FolderPickerOpenOptions
        {
            Title = "Select Black Ops 3 folder",
            AllowMultiple = false
        };

        // Start folder picker near Downloads when possible (handles relocated Downloads on Windows)
        try
        {
            var downloads = PathHelper.GetDownloadsFolder();
            if (Directory.Exists(downloads))
            {
                var start = await _window.StorageProvider.TryGetFolderFromPathAsync(downloads);
                if (start is not null)
                    options.SuggestedStartLocation = start;
            }
        }
        catch { /* ignore */ }

        var folders = await _window.StorageProvider.OpenFolderPickerAsync(options);

        var folder = folders.FirstOrDefault();
        if (folder is null) return;

        var path = folder.Path.LocalPath;
        var install = new GameInstall
        {
            Path = path,
            Type = InstallType.Native,
            DisplayName = "Manual"
        };

        if (!Installs.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase)))
            Installs.Insert(0, install);

        SelectedInstall = install;
    }

    private async Task InstallAsync()
    {
        if (SelectedInstall is null || SelectedRepo is null) return;

        _installSucceeded = false;
        IsBusy = true;
        Progress = 0;
        ProgressText = "Starting...";
        StatusText = DryRun ? "Dry-run in progress..." : "Installing...";

        var game = SelectedInstall;
        var repo = SelectedRepo;
        var backup = CreateBackup;
        var dry = DryRun;
        string? extractFolder = null;

        try
        {
            var (valid, reason) = GameValidator.Validate(game.Path);
            AppendLog(reason);
            if (!valid)
            {
                StatusText = "Folder validation failed. Check log.";
                IsBusy = false;
                return;
            }

            var downloader = new GitHubDownloader();
            ProgressText = "Fetching release info...";
            var (version, assetName, url) = await downloader.GetLatestReleaseAsync(repo);
            AppendLog($"Version {version} – {assetName}");

            extractFolder = Path.Combine(Path.GetTempPath(), "T7Patch_Extract_" + Guid.NewGuid().ToString("N"));

            var dlProgress = new Progress<double>(p =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    Progress = p;
                    ProgressText = $"Downloading... {p:F0}%";
                });
            });
            var status = new Progress<string>(s =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    ProgressText = s;
                    AppendLog(s);
                });
            });

            await downloader.DownloadAndExtractAsync(url, extractFolder, dlProgress, status);

            var installer = new PatchInstaller();
            var isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
                System.Runtime.InteropServices.OSPlatform.Windows);
            var destRoot = isWindows
                ? PatchInstaller.GetWindowsPatchInstallDir(version)
                : game.Path;
            var plan = installer.Plan(extractFolder, destRoot);
            AppendLog($"Install target: {destRoot}");
            AppendLog($"Plan: {plan.Count} files, {plan.Count(p => p.WillOverwrite)} overwrites");

            await Task.Run(() =>
            {
                installer.Install(game, extractFolder, version, backup, dry, launchAfterInstall: !dry && isWindows, status);
            });

            if (!dry)
            {
                _config.LastGamePath = game.Path;
                _config.PreferredRepo = repo.FullName;
                _config.CreateBackupByDefault = backup;
                _config.Save();
                _installSucceeded = true;
            }

            Progress = 100;
            StatusText = dry ? "Dry-run complete (no changes)." : "Installation finished successfully.";
            ProgressText = StatusText;
        }
        catch (Exception ex)
        {
            Logger.Error("Install failed", ex);
            StatusText = "Install failed. See log.";
            ProgressText = ex.Message;
        }
        finally
        {
            if (extractFolder != null)
            {
                try { if (Directory.Exists(extractFolder)) Directory.Delete(extractFolder, true); }
                catch { /* ignore */ }
            }
            IsBusy = false;
            RaiseCanExecute();
        }
    }

    private void OpenFolder()
    {
        if (SelectedInstall is null) return;
        SteamHelper.OpenFolder(SelectedInstall.Path);
    }

    private void LaunchSteam()
    {
        if (!SteamHelper.IsSteamRunning())
            AppendLog("Warning: Steam does not appear to be running.");
        SteamHelper.LaunchBo3ViaSteam();
    }

    private void UpdatePathStatus()
    {
        if (SelectedInstall is null)
        {
            PathStatus = "";
            return;
        }

        var (valid, reason) = GameValidator.Validate(SelectedInstall.Path);
        var (hasPatch, details) = GameValidator.DetectExistingPatch(SelectedInstall.Path);
        PathStatus = valid
            ? (hasPatch ? $"OK – existing patch: {details}" : "OK – no existing patch files")
            : $"Warning: {reason}";
    }

    private void AppendLog(string line)
    {
        _log.AppendLine(line);
        OnPropertyChanged(nameof(LogText));
    }

    private void RaiseCanExecute()
    {
        OnPropertyChanged(nameof(CanInstall));
        OnPropertyChanged(nameof(CanPostInstall));
        (DetectCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (BrowseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (InstallCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (OpenFolderCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (LaunchSteamCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
