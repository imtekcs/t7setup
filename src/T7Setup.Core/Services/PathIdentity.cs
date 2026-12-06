namespace T7Setup.Core.Services;

internal static class PathIdentity
{
    public static StringComparer Comparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public static string Canonical(string path)
    {
        var full = TrimEnd(Path.GetFullPath(path));
        try
        {
            var target = new DirectoryInfo(full).ResolveLinkTarget(returnFinalTarget: true);
            if (target is not null)
                full = TrimEnd(target.FullName);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return full;
    }

    public static string? ResolveInstallDir(string commonPath, string installDir)
    {
        if (string.IsNullOrWhiteSpace(installDir) || Path.IsPathRooted(installDir))
            return null;

        var common = Path.GetFullPath(commonPath);
        var resolved = Path.GetFullPath(Path.Combine(common, installDir));
        var rel = Path.GetRelativePath(common, resolved);
        if (rel == "." || rel == ".." || Path.IsPathRooted(rel)
            || rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return null;

        return resolved;
    }

    private static string TrimEnd(string full)
    {
        var root = Path.GetPathRoot(full) ?? string.Empty;
        return full.Length > root.Length
            ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            : full;
    }
}
