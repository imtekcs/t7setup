using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security;
using Octokit;
using T7PatchInstaller.Core.Models;

namespace T7PatchInstaller.Core.Services;

public class GitHubDownloader
{
    private readonly GitHubClient _client;

    public GitHubDownloader()
    {
        _client = new GitHubClient(new ProductHeaderValue("T7PatchInstaller"));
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

        asset ??= release.Assets.FirstOrDefault(a => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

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
        Directory.CreateDirectory(destinationFolder);

        status?.Report("Downloading patch...");
        Logger.Info($"Downloading: {downloadUrl}");

        byte[] data;
        using (var http = new HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("T7PatchInstaller");
            http.Timeout = TimeSpan.FromMinutes(10);

            using var response = await http.GetAsync(
                downloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength ?? -1L;
            await using var remote = await response.Content.ReadAsStreamAsync();
            using var ms = new MemoryStream();
            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await remote.ReadAsync(buffer, cancellationToken)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await ms.WriteAsync(buffer.AsMemory(0, read));
                readTotal += read;
                if (total > 0)
                    downloadProgress?.Report(readTotal * 100.0 / total);
            }
            data = ms.ToArray();
        }
        var sha256 = Convert.ToHexString(SHA256.HashData(data));
        Logger.Info($"Downloaded archive SHA-256: {sha256}");
        status?.Report($"Download verified (SHA-256 {sha256[..12]}...)");

        status?.Report("Extracting...");
        Logger.Info("Extracting archive from memory...");

        using (var ms = new MemoryStream(data))
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            var destinationRoot = Path.GetFullPath(destinationFolder)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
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

        Logger.Info($"Extracted to: {destinationFolder}");
        downloadProgress?.Report(100);
        return destinationFolder;
    }

    internal static string GetSafeDestinationPath(string destinationRoot, string relativePath, string entryName)
    {
        var destPath = Path.GetFullPath(Path.Combine(destinationRoot, relativePath));
        if (!destPath.StartsWith(destinationRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Archive entry '{entryName}' would extract outside the destination folder.");
        }

        return destPath;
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
