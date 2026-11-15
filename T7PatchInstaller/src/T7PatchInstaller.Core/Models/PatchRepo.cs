namespace T7PatchInstaller.Core.Models;

public class PatchRepo
{
    public required string Owner { get; init; }
    public required string Name { get; init; }
    public required string DisplayName { get; init; }
    public string FullName => $"{Owner}/{Name}";

    public static IReadOnlyList<PatchRepo> KnownRepos { get; } =
    [
        new PatchRepo
        {
            Owner = "Scroptss",
            Name = "T7Patch",
            DisplayName = "Scroptss/T7Patch (maintained, recommended)"
        },
        new PatchRepo
        {
            Owner = "shiversoftdev",
            Name = "t7patch",
            DisplayName = "shiversoftdev/t7patch (original)"
        }
    ];
}
