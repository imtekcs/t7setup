using T7Setup.Core.Models;
using T7Setup.Core.Services;

namespace T7Setup.Core.Tests;

public sealed class DetectionHardeningTests : IDisposable
{
    private const string Bo3Folder = "Call of Duty Black Ops III";
    private const string AppId = "311210";
    private readonly string root = Path.Combine(Path.GetTempPath(), "T7Setup.Hardening", Guid.NewGuid().ToString("N"));

    public DetectionHardeningTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); } catch { /* best effort */ }
    }

    private static string Common(string library) => Path.Combine(library, "steamapps", "common");
    private static string Bo3(string library) => Path.Combine(Common(library), Bo3Folder);

    private static string WriteManifest(string library, string installDir, string stateFlags, string appId = AppId)
    {
        var steamapps = Path.Combine(library, "steamapps");
        Directory.CreateDirectory(steamapps);
        var path = Path.Combine(steamapps, $"appmanifest_{appId}.acf");
        File.WriteAllText(path,
            "\"AppState\"\n{\n" +
            $"\t\"appid\" \"{appId}\"\n" +
            $"\t\"name\" \"{Bo3Folder}\"\n" +
            $"\t\"StateFlags\" \"{stateFlags}\"\n" +
            $"\t\"installdir\" \"{installDir}\"\n" +
            "}\n");
        return path;
    }

    // ---- 1. healthy install ----
    [Fact]
    public void Healthy_install_with_StateFlags_4_yields_one_install_no_warning()
    {
        var lib = Path.Combine(root, "lib");
        Directory.CreateDirectory(Bo3(lib));
        File.WriteAllText(Path.Combine(Bo3(lib), "BlackOps3.exe"), "");
        WriteManifest(lib, Bo3Folder, "4");

        var installs = SteamPathFinder.FindInstalls(new[] { lib });

        var one = Assert.Single(installs);
        Assert.Null(one.Warning);
        Assert.Equal(InstallType.Steam, one.Type);
        Assert.EndsWith(Bo3Folder, Path.GetFullPath(one.Path), StringComparison.OrdinalIgnoreCase);
    }

    // ---- 2. installdir traversal / absolute rejected ----
    [Theory]
    [InlineData("../evil")]
    [InlineData("..\\evil")]
    [InlineData("..")]
    [InlineData(".")]
    public void installdir_traversal_gives_no_install(string installDir)
    {
        if (!OperatingSystem.IsWindows() && installDir.Contains('\\'))
            return; // backslash is a normal file-name character on Linux, not a separator
        var lib = Path.Combine(root, "lib2_" + Guid.NewGuid().ToString("N"));
        var common = Common(lib);
        Directory.CreateDirectory(common);
        // create the would-be target folder to prove rejection is not just "missing"
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(common, installDir)));
        WriteManifest(lib, installDir, "4");

        var installs = SteamPathFinder.FindInstalls(new[] { lib });

        Assert.DoesNotContain(installs, i => PathIdentity.Canonical(i.Path).Contains("evil", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(installs, i => i.Type == InstallType.Steam && !Directory.Exists(i.Path));
    }

    [Fact]
    public void installdir_absolute_gives_no_install()
    {
        var lib = Path.Combine(root, "lib3");
        Directory.CreateDirectory(Common(lib));
        var outside = Path.Combine(root, "outside_abs");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "BlackOps3.exe"), "");
        WriteManifest(lib, outside, "4"); // absolute installdir

        var installs = SteamPathFinder.FindInstalls(new[] { lib });

        Assert.DoesNotContain(installs, i => PathIdentity.Comparer.Equals(PathIdentity.Canonical(i.Path), PathIdentity.Canonical(outside)));
    }

    // ---- 3. StateFlags 6 / 1026 -> warning, no exception ----
    [Theory]
    [InlineData("6")]
    [InlineData("1026")]
    public void StateFlags_not_4_gives_install_with_warning(string stateFlags)
    {
        var lib = Path.Combine(root, "lib_" + stateFlags);
        Directory.CreateDirectory(Bo3(lib));
        File.WriteAllText(Path.Combine(Bo3(lib), "BlackOps3.exe"), "");
        WriteManifest(lib, Bo3Folder, stateFlags);

        var installs = SteamPathFinder.FindInstalls(new[] { lib }); // must not throw

        var inst = Assert.Single(installs);
        Assert.False(string.IsNullOrEmpty(inst.Warning));
    }

    [Theory]
    [InlineData("6")]
    [InlineData("1026")]
    public void StateFlags_not_4_missing_folder_no_install_no_exception(string stateFlags)
    {
        var lib = Path.Combine(root, "libm_" + stateFlags);
        Directory.CreateDirectory(Common(lib)); // folder itself missing
        WriteManifest(lib, Bo3Folder, stateFlags);

        var installs = SteamPathFinder.FindInstalls(new[] { lib });

        Assert.Empty(installs);
    }

    // ---- 4. library in libraryfolders.vdf (backslashes doubled) in another folder ----
    [Fact]
    public void Library_from_libraryfolders_vdf_is_found()
    {
        var libA = Path.Combine(root, "libA");
        var other = Path.Combine(root, "OtherLib");
        Directory.CreateDirectory(Path.Combine(libA, "steamapps"));
        Directory.CreateDirectory(Bo3(other));
        File.WriteAllText(Path.Combine(Bo3(other), "BlackOps3.exe"), "");

        var vdf = Path.Combine(libA, "steamapps", "libraryfolders.vdf");
        var escaped = other.Replace("\\", "\\\\");
        File.WriteAllText(vdf,
            "\"libraryfolders\"\n{\n" +
            "\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + libA.Replace("\\", "\\\\") + "\"\n\t}\n" +
            "\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + escaped + "\"\n\t}\n}\n");

        var installs = SteamPathFinder.FindInstalls(new[] { libA });

        Assert.Contains(installs, i => PathIdentity.Comparer.Equals(PathIdentity.Canonical(i.Path), PathIdentity.Canonical(Bo3(other))));
    }

    // ---- 5. symlink to Steam root + real root -> one install ----
    [Fact]
    public void Symlink_root_and_real_root_yield_one_install()
    {
        var real = Path.Combine(root, "realSteam");
        Directory.CreateDirectory(Bo3(real));
        File.WriteAllText(Path.Combine(Bo3(real), "BlackOps3.exe"), "");

        var link = Path.Combine(root, "linkSteam");
        try
        {
            Directory.CreateSymbolicLink(link, real);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException or NotSupportedException)
        {
            // OS refuses to create the link; skip cleanly.
            return;
        }

        var installs = SteamPathFinder.FindInstalls(new[] { real, link });

        Assert.Single(installs);
    }

    // ---- 6. two roots differing only in letter case ----
    [Fact]
    public void Case_only_roots_one_on_windows_two_on_linux()
    {
        if (OperatingSystem.IsWindows())
        {
            var wroot = Path.Combine(root, "SteamCase");
            Directory.CreateDirectory(Bo3(wroot));
            File.WriteAllText(Path.Combine(Bo3(wroot), "BlackOps3.exe"), "");

            var installs = SteamPathFinder.FindInstalls(new[] { wroot, wroot.ToLowerInvariant() });

            Assert.Single(installs);
        }
        else
        {
            var a = Path.Combine(root, "SteamCase");
            var b = Path.Combine(root, "steamcase");
            Directory.CreateDirectory(Bo3(a));
            Directory.CreateDirectory(Bo3(b));
            File.WriteAllText(Path.Combine(Bo3(a), "BlackOps3.exe"), "");
            File.WriteAllText(Path.Combine(Bo3(b), "BlackOps3.exe"), "");

            var installs = SteamPathFinder.FindInstalls(new[] { a, b });

            Assert.Equal(2, installs.Count);
        }
    }

    // ---- 7. PathIdentity.ResolveInstallDir ----
    [Fact]
    public void ResolveInstallDir_accepts_normal_and_subfolder()
    {
        var common = Path.Combine(root, "common");
        Assert.NotNull(PathIdentity.ResolveInstallDir(common, "Call of Duty Black Ops III"));
        Assert.NotNull(PathIdentity.ResolveInstallDir(common, Path.Combine("sub", "folder")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../x")]
    [InlineData("..\\x")]
    public void ResolveInstallDir_rejects_empty_dot_dotdot(string value)
    {
        if (!OperatingSystem.IsWindows() && value.Contains('\\'))
            return; // backslash is a normal file-name character on Linux, not a separator
        Assert.Null(PathIdentity.ResolveInstallDir(Path.Combine(root, "common"), value));
    }

    [Fact]
    public void ResolveInstallDir_rejects_rooted()
    {
        var common = Path.Combine(root, "common");
        var rooted = OperatingSystem.IsWindows() ? @"C:\evil" : "/evil";
        Assert.Null(PathIdentity.ResolveInstallDir(common, rooted));
    }

    // ---- 8. GameValidator Linux-style ----
    [Fact]
    public void GameValidator_rejects_lone_BlackOps_named_file()
    {
        var dir = Path.Combine(root, "linuxstyle1");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "BlackOps-notes.txt"), "notes");

        var result = GameValidator.Validate(dir);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void GameValidator_accepts_BlackOps3_exe()
    {
        var dir = Path.Combine(root, "linuxstyle2");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "BlackOps3.exe"), "");

        var result = GameValidator.Validate(dir);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void GameValidator_accepts_two_markers()
    {
        var dir = Path.Combine(root, "linuxstyle3");
        Directory.CreateDirectory(Path.Combine(dir, "zone"));
        Directory.CreateDirectory(Path.Combine(dir, "players"));

        var result = GameValidator.Validate(dir);

        Assert.True(result.IsValid);
    }
}
