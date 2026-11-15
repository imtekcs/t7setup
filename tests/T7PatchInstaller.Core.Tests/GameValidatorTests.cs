using T7PatchInstaller.Core.Services;

namespace T7PatchInstaller.Core.Tests;

public sealed class GameValidatorTests
{
    [Fact]
    public void Validate_rejects_missing_directory()
    {
        var result = GameValidator.Validate(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        Assert.False(result.IsValid);
        Assert.Equal("Path does not exist.", result.Reason);
    }

    [Fact]
    public void Validate_accepts_black_ops_executable()
    {
        var root = Path.Combine(Path.GetTempPath(), "T7PatchInstaller.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "BlackOps3.exe"), string.Empty);

            var result = GameValidator.Validate(root);

            Assert.True(result.IsValid);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
