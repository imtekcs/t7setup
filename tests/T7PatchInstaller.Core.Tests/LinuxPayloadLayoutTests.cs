using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Core.Tests;

public sealed class LinuxPayloadLayoutTests : IDisposable
{
    private readonly string root = Path.Combine(
        Path.GetTempPath(), "T7PatchInstaller.LayoutTests", Guid.NewGuid().ToString("N"));

    private static readonly string[] PayloadFiles =
    [
        "dsound.dll",
        "t7patch.conf",
        "t7patch.dll",
        "t7patchloader.dll"
    ];

    public LinuxPayloadLayoutTests() => Directory.CreateDirectory(root);

    private static void CreatePayload(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (var name in PayloadFiles)
            File.WriteAllText(Path.Combine(directory, name), name);
    }

    [Fact]
    public void Recognized_linux_payload_moves_to_root_and_preserves_nested_directories()
    {
        var linux = Path.Combine(root, "linux");
        CreatePayload(linux);
        Directory.CreateDirectory(Path.Combine(linux, "assets"));
        File.WriteAllText(Path.Combine(linux, "assets", "keep.txt"), "keep");

        GitHubDownloader.UnwrapLinuxPayloadFolder(root);

        foreach (var name in PayloadFiles)
            Assert.Equal(name, File.ReadAllText(Path.Combine(root, name)));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(root, "assets", "keep.txt")));
        Assert.False(Directory.Exists(linux));
    }

    [Fact]
    public void Direct_payload_is_unchanged()
    {
        CreatePayload(root);

        GitHubDownloader.UnwrapLinuxPayloadFolder(root);

        foreach (var name in PayloadFiles)
            Assert.Equal(name, File.ReadAllText(Path.Combine(root, name)));
    }

    [Fact]
    public void Unrecognized_linux_directory_is_not_unwrapped()
    {
        var linux = Path.Combine(root, "linux");
        Directory.CreateDirectory(linux);
        File.WriteAllText(Path.Combine(linux, "keep.txt"), "keep");

        GitHubDownloader.UnwrapLinuxPayloadFolder(root);

        Assert.True(File.Exists(Path.Combine(linux, "keep.txt")));
        Assert.False(File.Exists(Path.Combine(root, "keep.txt")));
    }

    [Fact]
    public void Mixed_root_contents_are_not_unwrapped()
    {
        CreatePayload(Path.Combine(root, "linux"));
        File.WriteAllText(Path.Combine(root, "README.txt"), "instructions");

        GitHubDownloader.UnwrapLinuxPayloadFolder(root);

        Assert.True(File.Exists(Path.Combine(root, "linux", "t7patch.dll")));
        Assert.False(File.Exists(Path.Combine(root, "t7patch.dll")));
        Assert.True(File.Exists(Path.Combine(root, "README.txt")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }
}
