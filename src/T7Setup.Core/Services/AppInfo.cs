namespace T7Setup.Core.Services;

/// <summary>Fixed project identity shown in the GUI and CLI and used by the update check.</summary>
public static class AppInfo
{
    public const string RepositoryOwner = "imtekcs";
    public const string RepositoryName = "t7setup";
    public const string ProjectUrl = $"https://github.com/{RepositoryOwner}/{RepositoryName}";
}