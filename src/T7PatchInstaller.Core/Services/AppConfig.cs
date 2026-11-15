using System.Text.Json;
using System.Text.Json.Serialization;

namespace T7PatchInstaller.Core.Services;

public class AppConfig
{
    public string? LastGamePath { get; set; }
    public string PreferredRepo { get; set; } = "Scroptss/T7Patch";
    public bool CreateBackupByDefault { get; set; } = true;

    private static string ConfigPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "T7PatchInstaller",
            "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize(json, AppJsonSerializerContext.Default.AppConfig)
                    ?? new AppConfig();
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to load config: {ex.Message}");
        }
        return new AppConfig();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(ConfigPath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, AppJsonSerializerContext.Default.AppConfig);
            File.WriteAllText(ConfigPath, json);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to save config: {ex.Message}");
        }
    }

}

[JsonSerializable(typeof(AppConfig))]
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}
