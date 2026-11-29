using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security;
using Octokit;
using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

public class GitHubDownloader
{
    private const long MaxArchiveBytes = 200L * 1024 * 1024;
    private const long MaxExtractedBytes = 1024L * 1024 * 1024;
    private const int MaxArchiveEntries = 5000;

    private readonly GitHubClient _client;

    public GitHubDownloader()
    {
        _client = new GitHubClient(new Octokit.ProductHeaderValue("T7Setup"));
    }

    public async Task<(string Version, string AssetName, string DownloadUrl)> GetLatestReleaseAsync(PatchRepo repo)
    {
        Logger.Info($"Querying GitHub releases for {repo.FullName}...");
        var release = await _client.Repository.Release.GetLatest(repo.Owner, repo.Name);

        var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        ReleaseAsset? asset = null;

        if (isWindows)
        {
            asset = release.Assets.FirstOrDefault(a =>
                a.Name.Contains("Windows.Only", StringComparison.OrdinalIgnoreCase) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

            asset ??= release.Assets.FirstOrDefault(a =>
                (a.Name.Contains("Manual.Windows", StringComparison.OrdinalIgnoreCase) ||
                 a.Name.Contains("Windows", StringComparison.OrdinalIgnoreCase)) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            asset = release.Assets.FirstOrDefault(a =>
                (a.Name.Contains("Linux", StringComparison.OrdinalIgnoreCase) ||
                 a.Name.Contains("Steamdeck", StringComparison.OrdinalIgnoreCase)) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        asset ??= release.Assets.FirstOrDefault(a => IsFallbackZip(a.Name, isWindows));

        if (asset is null)
            throw new InvalidOperationException($"No suitable .zip asset found in {repo.FullName} release {release.TagName}.");

        if (!Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out var downloadUri) ||
            downloadUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(downloadUri.Host, "github.com", StringComparison.OrdinalIgnoreCase) ||
            !downloadUri.AbsolutePath.Contains($"/{repo.Owner}/{repo.Name}/releases/",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Release asset URL is not trusted: {asset.BrowserDownloadUrl}");
        }

        Logger.Info($"Selected asset: {asset.Name} ({asset.Size / 1024.0:F1} KB)");
        return (release.TagName, asset.Name, asset.BrowserDownloadUrl);
    }

    public async Task<string> DownloadAndExtractAsync(
        string downloadUrl,
        string destinationFolder,
        IProgress<double>? downloadProgress = null,
        IProgress<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsTrustedReleaseDownloadUrl(downloadUrl))
            throw new InvalidOperationException($"Release asset URL is not trusted: {downloadUrl}");

        Directory.CreateDirectory(destinationFolder);

        status?.Report("Downloading patch...");
        Logger.Info($"Downloading: {downloadUrl}");

        byte[] data;
        using (var http = new HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("T7Setup");
            http.Timeout = TimeSpan.FromMinutes(10);
            data = await DownloadWithResumeAsync(http, downloadUrl, downloadProgress, cancellationToken);
        }
        var sha256 = Convert.ToHexString(SHA256.HashData(data));
        Logger.Info($"Downloaded archive SHA-256: {sha256}");
        status?.Report($"Download complete (SHA-256 {sha256[..12]}...)");

        status?.Report("Extracting...");
        Logger.Info("Extracting archive from memory...");

        using (var ms = new MemoryStream(data))
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            var destinationRoot = Path.GetFullPath(destinationFolder)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (archive.Entries.Count > MaxArchiveEntries)
                throw new InvalidDataException($"The archive has more than {MaxArchiveEntries} entries.");
            if (archive.Entries.Sum(e => e.Length) > MaxExtractedBytes)
                throw new InvalidDataException($"The archive would extract to more than {MaxExtractedBytes / (1024 * 1024)} MB.");
            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith("/"))
                    continue;

                var relative = entry.FullName
                    .Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar);
                var destPath = GetSafeDestinationPath(destinationRoot, relative, entry.FullName);

                var destDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(destDir))
                    Directory.CreateDirectory(destDir);

                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                try
                {
                    entry.ExtractToFile(destPath, overwrite: true);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new SecurityException($"Access denied extracting '{entry.FullName}'.", ex);
                }
            }
        }

        UnwrapSingleRootFolder(destinationFolder);
        if (OperatingSystem.IsLinux())
            UnwrapLinuxPayloadFolder(destinationFolder);

        Logger.Info($"Extracted to: {destinationFolder}");
        downloadProgress?.Report(100);
        return destinationFolder;
    }

    private static async Task<byte[]> DownloadWithResumeAsync(
        HttpClient http,
        string url,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), "T7Patch_Download_" + Guid.NewGuid().ToString("N") + ".part");
        long downloaded = 0;
        const int maxAttempts = 3;
        try
        {
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, url);
                    if (downloaded > 0)
                        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(downloaded, null);

                    using var response = await http.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead,
                        cancellationToken);
                    var retryable = (int)response.StatusCode == 408 ||
                                    (int)response.StatusCode == 429 ||
                                    (int)response.StatusCode >= 500;
                    if (!response.IsSuccessStatusCode && (!retryable || attempt == maxAttempts))
                        response.EnsureSuccessStatusCode();
                    if (!response.IsSuccessStatusCode)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
                        continue;
                    }

                    if (downloaded > 0 && response.StatusCode != System.Net.HttpStatusCode.PartialContent)
                    {
                        downloaded = 0;
                        if (File.Exists(tempPath))
                            File.Delete(tempPath);
                    }

                    var total = response.Content.Headers.ContentRange?.Length
                               ?? ((response.Content.Headers.ContentLength ?? -1L) + downloaded);
                    if (total > MaxArchiveBytes)
                        throw new InvalidDataException($"The download is larger than the {MaxArchiveBytes / (1024 * 1024)} MB limit.");
                    await using var remote = await response.Content.ReadAsStreamAsync(cancellationToken);
                    await using (var local = new FileStream(
                        tempPath,
                        downloaded == 0 ? System.IO.FileMode.Create : System.IO.FileMode.Append,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        var buffer = new byte[81920];
                        int read;
                        while ((read = await remote.ReadAsync(buffer, cancellationToken)) > 0)
                        {
                            await local.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                            downloaded += read;
                            if (downloaded > MaxArchiveBytes)
                                throw new InvalidDataException($"The download is larger than the {MaxArchiveBytes / (1024 * 1024)} MB limit.");
                            if (total > 0)
                                progress?.Report(downloaded * 100.0 / total);
                        }
                    }

                    return await File.ReadAllBytesAsync(tempPath, cancellationToken);
                }
                catch (HttpRequestException) when (attempt < maxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
                }
                catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
                }
            }

            throw new HttpRequestException("The download failed after multiple attempts.");
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Could not clean partial download: {ex.Message}");
            }
        }
    }

    internal static bool IsTrustedReleaseDownloadUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.Contains("/releases/download/", StringComparison.OrdinalIgnoreCase);

    internal static bool IsFallbackZip(string name, bool isWindows)
    {
        if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            return false;
        var otherPlatform = isWindows
            ? new[] { "linux", "steamdeck" }
            : new[] { "windows", "win32", "win64" };
        return !otherPlatform.Any(token => name.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    internal static string GetSafeDestinationPath(
        string destinationRoot,
        string relativePath,
        string entryName)
    {
        destinationRoot = Path.GetFullPath(destinationRoot)
            .TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var normalizedPath = relativePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        var destPath = Path.GetFullPath(
            Path.Combine(destinationRoot, normalizedPath));

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!destPath.StartsWith(destinationRoot, comparison))
        {
            throw new InvalidDataException(
                $"Archive entry '{entryName}' would extract outside the destination folder.");
        }

        return destPath;
    }

    internal static void UnwrapLinuxPayloadFolder(string destinationFolder)
    {
        var entries = Directory.GetFileSystemEntries(destinationFolder);
        if (entries.Length != 1 || !Directory.Exists(entries[0]) ||
            !string.Equals(Path.GetFileName(entries[0]), "linux", StringComparison.Ordinal))
            return;

        // Recognize the T7 Linux payload, not arbitrary nested directories.
        string[] requiredFiles =
        [
            "dsound.dll",
            "t7patch.conf",
            "t7patch.dll",
            "t7patchloader.dll"
        ];
        if (!requiredFiles.All(name => File.Exists(Path.Combine(entries[0], name))))
            return;

        UnwrapSingleRootFolder(destinationFolder);
    }

    private static void UnwrapSingleRootFolder(string destinationFolder)
    {
        var entries = Directory.GetFileSystemEntries(destinationFolder);
        if (entries.Length != 1 || !Directory.Exists(entries[0]))
            return;

        var root = entries[0];
        foreach (var item in Directory.GetFileSystemEntries(root))
        {
            var name = Path.GetFileName(item);
            var dest = Path.Combine(destinationFolder, name);
            if (Directory.Exists(item))
            {
                if (Directory.Exists(dest))
                    CopyDirectory(item, dest);
                else
                    Directory.Move(item, dest);
            }
            else
            {
                if (File.Exists(dest))
                    File.Delete(dest);
                File.Move(item, dest);
            }
        }

        try { Directory.Delete(root, true); } catch { }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(sourceDir))
            File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), overwrite: true);
        foreach (var dir in Directory.GetDirectories(sourceDir))
            CopyDirectory(dir, Path.Combine(destDir, Path.GetFileName(dir)));
    }
}
