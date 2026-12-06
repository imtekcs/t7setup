namespace T7Setup.Core.Models;

public enum InstallType
{
    Steam,
    Native,
    Unknown,
    MicrosoftStore
}

public class GameInstall
{
    public required string Path { get; init; }
    public InstallType Type { get; init; }
    public string? DisplayName { get; init; }
    public string? Warning { get; init; }

    public override string ToString()
    {
        var typeStr = Type switch
        {
            InstallType.Steam => "Steam",
            InstallType.MicrosoftStore => "Microsoft Store",
            InstallType.Native => "Native / Other",
            _ => "Unknown"
        };
        return $"{typeStr}: {Path}";
    }
}
