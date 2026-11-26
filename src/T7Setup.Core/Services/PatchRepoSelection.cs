using T7Setup.Core.Models;

namespace T7Setup.Core.Services;

/// <summary>Chooses which patch source the CLI offers by default.</summary>
public static class PatchRepoSelection
{
    /// <summary>Index of the saved preferred source, or -1 when it is empty or unknown.</summary>
    public static int IndexOfPreferred(IReadOnlyList<PatchRepo> repos, string? preferred)
    {
        if (string.IsNullOrWhiteSpace(preferred))
            return -1;

        for (var i = 0; i < repos.Count; i++)
        {
            if (string.Equals(repos[i].FullName, preferred, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    /// <summary>Zero-based index for a typed 1-based choice; anything else uses the default.</summary>
    public static int ParseSelection(string? input, int count, int defaultIndex)
    {
        if (int.TryParse(input?.Trim(), out var number) && number >= 1 && number <= count)
            return number - 1;

        return defaultIndex;
    }
}