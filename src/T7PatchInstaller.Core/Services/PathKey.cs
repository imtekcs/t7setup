namespace T7PatchInstaller.Core.Services;

/// <summary>Normalizes and compares folder paths so equivalent spellings count as the same folder.</summary>
public static class PathKey
{
    public static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }

    public static bool AreSame(string? a, string? b)
    {
        var x = Normalize(a);
        var y = Normalize(b);
        return x.Length > 0 && string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
    }
}
