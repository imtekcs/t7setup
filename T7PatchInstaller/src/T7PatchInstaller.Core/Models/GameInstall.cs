namespace T7PatchInstaller.Core.Models;

public enum InstallType
{
    Steam,
    Epic,
    Native,
    Unknown
}

public class GameInstall
{
    public required string Path { get; init; }
    public InstallType Type { get; init; }
    public string? DisplayName { get; init; }

    public override string ToString()
    {
        var typeStr = Type switch
        {
            InstallType.Steam => "Steam",
            InstallType.Epic => "Epic Games",
            InstallType.Native => "Native / Other",
            _ => "Unknown"
        };
        return $"{typeStr}: {Path}";
    }
}
