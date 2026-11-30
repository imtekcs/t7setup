using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using T7Setup.Core.Models;
using T7Setup.Core.Services;
using T7Setup.Gui.Resources;

namespace T7Setup.Gui.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly Window _window;
    private readonly StringBuilder _log = new();
    private readonly AppConfig _config;

    private GameInstall? _selectedInstall;
    private PatchRepo? _selectedRepo;
    private string _statusText = UiText.Get("Ready");
    private string _pathStatus = "";
    private string _progressText = "";
    private double _progress;
    private bool _isBusy;
    private bool _createBackup = true;
    private bool _dryRun;
    private bool _installSucceeded;
    private CancellationTokenSource? _installCancellation;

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
        CancelCommand = new RelayCommand(CancelInstall, () => CanCancel);
        UninstallCommand = new RelayCommand(async () => await UninstallAsync(), () => CanManageInstall);
        RestoreCommand = new RelayCommand(async () => await RestoreAsync(), () => CanManageInstall);
        ExportDiagnosticsCommand = new RelayCommand(ExportDiagnostics, () => !IsBusy);
        OpenFolderCommand = new RelayCommand(OpenFolder, () => CanPostInstall);
        OpenProjectPageCommand = new RelayCommand(OpenProjectPage, () => true);
        LaunchSteamCommand = new RelayCommand(LaunchSteam, () => CanLaunchSteam);

        Logger.Sink = (level, msg) =>
        {
            Dispatcher.UIThread.Post(() => AppendLog($"[{level}] {msg}"));
        };

        // Auto-detect on startup
        _ = DetectAsync();
        _ = CheckForUpdatesAsync();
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

    private bool _showInstallProgress;

    public bool ShowInstallProgress
    {
        get => _showInstallProgress;
        private set => SetProperty(ref _showInstallProgress, value);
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
    public bool CanLaunchSteam => CanPostInstall && SelectedInstall?.Type != InstallType.MicrosoftStore;
    public bool CanCancel => IsBusy && _installCancellation != null;
    public bool CanManageInstall => !IsBusy && SelectedInstall != null;

    public ICommand DetectCommand { get; }
    public ICommand BrowseCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand UninstallCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand ExportDiagnosticsCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand OpenProjectPageCommand { get; }
    public ICommand LaunchSteamCommand { get; }

    private async Task DetectAsync()
    {
        IsBusy = true;
        StatusText = UiText.Get("Searching");
        Installs.Clear();

        await Task.Run(() =>
        {
            try
            {
                var found = new List<GameInstall>();
                found.AddRange(SteamPathFinder.FindInstalls());
                found.AddRange(MicrosoftStorePathFinder.FindInstalls());

                if (!string.IsNullOrEmpty(_config.LastGamePath) && Directory.Exists(_config.LastGamePath))
                {
                    if (!found.Any(i => PathKey.AreSame(i.Path, _config.LastGamePath)))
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
                    .GroupBy(i => PathKey.Normalize(i.Path),
                        StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var i in found)
                        Installs.Add(i);
                    SelectedInstall = Installs.FirstOrDefault();
                    StatusText = found.Count > 0
                        ? (found.Count == 1 ? "Found 1 installation." : $"Found {found.Count} installations.")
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

    private async Task CheckForUpdatesAsync()
    {
        var update = await SelfUpdater.GetLatestAsync();
        if (update?.IsAvailable == true)
        {
            Dispatcher.UIThread.Post(() =>
            {
                AppendLog($"Update available: v{update.LatestVersion} ({update.ReleaseUrl})");
                StatusText = $"Update available: v{update.LatestVersion}";
            });
        }
    }

    private async Task BrowseAsync()
    {
        if (_window is null) return;

        var folders = await _window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Black Ops 3 folder",
            AllowMultiple = false
        });

        var folder = folders.FirstOrDefault();
        if (folder is null) return;

        var path = folder.Path.LocalPath;
        var install = new GameInstall
        {
            Path = path,
            Type = InstallType.Native,
            DisplayName = "Manual"
        };

        var existing = Installs.FirstOrDefault(i => PathKey.AreSame(i.Path, path));
        if (existing is null)
            Installs.Insert(0, install);

        SelectedInstall = existing ?? install;
    }

    private async Task InstallAsync()
    {
        if (SelectedInstall is null || SelectedRepo is null) return;

        _installSucceeded = false;
        IsBusy = true;
        Progress = 0;
        ProgressText = "Starting...";
        ShowInstallProgress = true;
        StatusText = DryRun ? "Dry-run in progress..." : "Installing...";

        var game = SelectedInstall;
        var repo = SelectedRepo;
        var backup = CreateBackup;
        var dry = DryRun;
        string? extractFolder = null;
        using var cancellation = new CancellationTokenSource();
        _installCancellation = cancellation;
        RaiseCanExecute();

        try
        {
            var cancellationToken = cancellation.Token;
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
            AppendLog($"Install target: {game.Path}");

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
                    AppendProgress(s);
                });
            });

            await downloader.DownloadAndExtractAsync(url, extractFolder, dlProgress, status, cancellationToken);

            var installer = new PatchInstaller();

            await Task.Run(() =>
            {
                installer.Install(game, extractFolder, backup, dry, status, cancellationToken);
            });

            if (!dry)
            {
                _config.LastGamePath = game.Path;
                _config.PreferredRepo = repo.FullName;
                _config.CreateBackupByDefault = backup;
                _config.Save();
                _installSucceeded = true;
                if (game.Type == InstallType.MicrosoftStore)
                    AppendLog("Microsoft Store install: launch Black Ops 3 from the Xbox app.");
            }

            Progress = 100;
            StatusText = dry ? "Dry-run complete (no changes)." : "Installation finished successfully.";
            ProgressText = StatusText;
        }
        catch (OperationCanceledException)
        {
            StatusText = UiText.Get("Cancelled");
            ProgressText = StatusText;
            AppendLog("Installation cancelled by user.");
        }
        catch (ExistingInstallException ex)
        {
            Logger.Warn(ex.Message);
            StatusText = "This folder already has an install record. Uninstall first, then install again.";
            ProgressText = StatusText;
        }
        catch (Exception ex)
        {
            Logger.Error("Install failed", ex);
            var friendly = NetworkErrors.Describe(ex);
            StatusText = friendly ?? "Install failed. See log.";
            ProgressText = friendly ?? ex.Message;
        }
        finally
        {
            if (extractFolder != null)
            {
                try { if (Directory.Exists(extractFolder)) Directory.Delete(extractFolder, true); }
                catch { /* ignore */ }
            }
            ShowInstallProgress = false;
            _installCancellation = null;
            IsBusy = false;
            RaiseCanExecute();
        }
    }

    private void CancelInstall()
    {
        _installCancellation?.Cancel();
    }

    private async Task UninstallAsync()
    {
        if (IsBusy || SelectedInstall is null || _window is null) return;
        var game = SelectedInstall;
        var gamePath = game.Path;
        IsBusy = true;
        try
        {
            var approved = await T7Setup.Gui.Views.RecoveryConfirmation.ShowAsync(
                _window,
                "Confirm patch uninstall",
                gamePath,
                "This runs the installer-tracked patch uninstall in the selected folder. "
                + "Tracked patch files may be removed or replaced with backed-up versions. "
                + "This is not a Steam game uninstall. Continue?",
                "Uninstall tracked patch");
            if (!approved)
            {
                StatusText = "Uninstall cancelled. No changes made.";
                return;
            }

            var result = await Task.Run(() => new PatchInstaller().Uninstall(
                game,
                new Progress<string>(AppendProgress)));
            StatusText = result == 0 ? "Nothing to uninstall: no installer manifest in this game folder." : "Patch files removed or restored.";
            _installSucceeded = false;
        }
        catch (Exception ex)
        {
            Logger.Error("Uninstall failed", ex);
            StatusText = "Uninstall failed. See log.";
        }
        finally
        {
            IsBusy = false;
            RaiseCanExecute();
        }
    }

    private async Task RestoreAsync()
    {
        if (IsBusy || SelectedInstall is null || _window is null) return;
        var game = SelectedInstall;
        var gamePath = game.Path;
        IsBusy = true;
        try
        {
            var approved = await T7Setup.Gui.Views.RecoveryConfirmation.ShowAsync(
                _window,
                "Confirm backup restore",
                gamePath,
                "Restore the latest patch backup in the selected folder?\n\n"
                + "Files included in the backup may replace their current versions. "
                + "This restores patch-related files only, not the complete game.",
                "Restore backup");
            if (!approved)
            {
                StatusText = "Restore cancelled. No changes made.";
                return;
            }

            var restored = await Task.Run(() => new PatchInstaller().RestoreLatestBackup(
                gamePath,
                new Progress<string>(AppendProgress)));
            StatusText = restored ? "Backup restored." : "Nothing to restore: the installer recorded no backup for this game folder.";
        }
        catch (Exception ex)
        {
            Logger.Error("Restore failed", ex);
            StatusText = "Restore failed. See log.";
        }
        finally
        {
            IsBusy = false;
            RaiseCanExecute();
        }
    }

    private void ExportDiagnostics()
    {
        if (SelectedInstall is null && _window is null) return;
        try
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var file = Path.Combine(folder, $"T7Setup-diagnostics-{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            DiagnosticsExporter.Export(file, SelectedInstall?.Path);
            AppendLog($"Diagnostics: {file}");
            StatusText = UiText.Get("DiagnosticsExported");
        }
        catch (Exception ex)
        {
            Logger.Error("Diagnostics export failed", ex);
            StatusText = "Diagnostics export failed. See log.";
        }
    }

    private void OpenProjectPage()
    {
        if (!ProjectLink.TryOpen())
            Logger.Info("Could not open the project page: " + AppInfo.ProjectUrl);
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
            ? (hasPatch ? $"OK – existing patch: {details}" : "OK – no T7 patch installed yet")
            : $"Warning: {reason}";
    }

    private void AppendProgress(string message)
    {
        // Installer messages the Logger already printed would show twice in the log pane.
        if (ProgressMessages.IsLoggedSeparately(message))
            return;

        AppendLog(message);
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
        OnPropertyChanged(nameof(CanLaunchSteam));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanManageInstall));
        (DetectCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (BrowseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (InstallCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (UninstallCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RestoreCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ExportDiagnosticsCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (OpenFolderCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (LaunchSteamCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
