using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class DiagnosticsExporterTests
{
    [Fact]
    public void Export_redacts_full_paths()
    {
        var root = Path.Combine(Path.GetTempPath(), "T7Setup.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var report = Path.Combine(root, "diagnostics.txt");
            DiagnosticsExporter.Export(report, Path.Combine(root, "Game"));

            var text = File.ReadAllText(report);
            Assert.Contains("Selected game folder name: Game", text);
            Assert.DoesNotContain(root, text);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
