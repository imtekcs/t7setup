using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class DetectionPolishTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7Setup.DetectionPolish", Guid.NewGuid().ToString("N"));

    public DetectionPolishTests()
    {
        Directory.CreateDirectory(root);
    }

    [Fact]
    public void Detected_patch_file_is_listed_once()
    {
        File.WriteAllText(Path.Combine(root, "t7patch.dll"), "x");

        var (installed, details) = GameValidator.DetectExistingPatch(root);

        Assert.True(installed);
        Assert.Equal("t7patch.dll", details);
    }

    [Fact]
    public void HasInstallRecord_reflects_the_manifest_file()
    {
        Assert.False(PatchInstaller.HasInstallRecord(root));

        File.WriteAllText(Path.Combine(root, "T7PatchInstaller.install.json"), "{}");

        Assert.True(PatchInstaller.HasInstallRecord(root));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}