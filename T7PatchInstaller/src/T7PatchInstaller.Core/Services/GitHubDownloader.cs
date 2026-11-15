using System.IO.Compression;
using System.Runtime.InteropServices;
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
            // Official Windows flow: standalone "Windows.Only" package (run the exe; do not dump into BO3)
            asset = release.Assets.FirstOrDefault(a =>
                a.Name.Contains("Windows.Only", StringComparison.OrdinalIgnoreCase) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

            // Fallback: manual/game-folder package
            asset ??= release.Assets.FirstOrDefault(a =>
                a.Name.Contains("Manual.Windows", StringComparison.OrdinalIgnoreCase) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            asset = release.Assets.FirstOrDefault(a =>
                (a.Name.Contains("Linux", StringComparison.OrdinalIgnoreCase) ||
                 a.Name.Contains("Steamdeck", StringComparison.OrdinalIgnoreCase) ||
                 a.Name.Contains("Manual.Windows", StringComparison.OrdinalIgnoreCase)) &&
                a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        asset ??= release.Assets.FirstOrDefault(a => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

        if (asset is null)
            throw new InvalidOperationException($"No suitable .zip asset found in {repo.FullName} release {release.TagName}.");

        Logger.Info($"Selected asset: {asset.Name} ({asset.Size / 1024.0:F1} KB)");
        return (release.TagName, asset.Name, asset.BrowserDownloadUrl);
    }

    public async Task<string> DownloadAndExtractAsync(
        string downloadUrl,
        string destinationFolder,
        IProgress<double>? downloadProgress = null,
        IProgress<string>? status = null)
    {
        Directory.CreateDirectory(destinationFolder);

        status?.Report("Downloading patch...");
        Logger.Info($"Downloading: {downloadUrl}");

        byte[] data;
        using (var http = new HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("T7PatchInstaller");
            http.Timeout = TimeSpan.FromMinutes(10);

            using var response = await http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength ?? -1L;
            await using var remote = await response.Content.ReadAsStreamAsync();
            using var ms = new MemoryStream();
            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await remote.ReadAsync(buffer)) > 0)
            {
                await ms.WriteAsync(buffer.AsMemory(0, read));
                readTotal += read;
                if (total > 0)
                    downloadProgress?.Report(readTotal * 100.0 / total);
            }
            data = ms.ToArray();
        }

        status?.Report("Extracting...");
        Logger.Info("Extracting archive from memory...");

        using (var ms = new MemoryStream(data))
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith('/'))
                    continue;

                var relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                var destPath = Path.Combine(destinationFolder, relative);
                var destDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(destDir))
                    Directory.CreateDirectory(destDir);

                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                // Skip junk / nested native build artifacts if present
                if (IsIgnoredEntry(relative))
                    continue;

                entry.ExtractToFile(destPath, overwrite: true);
            }
        }

        UnwrapSingleRootFolder(destinationFolder);

        Logger.Info($"Extracted to: {destinationFolder}");
        downloadProgress?.Report(100);
        return destinationFolder;
    }

    private static bool IsIgnoredEntry(string relativePath)
    {
        var name = Path.GetFileName(relativePath);
        // Never ship XML doc files into the game folder
        if (name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            return true;
        return false;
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
