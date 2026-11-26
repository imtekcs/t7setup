using System.Collections.Generic;
using T7Setup.Core.Models;
using T7Setup.Core.Services;
using Xunit;

namespace T7Setup.Core.Tests;

public class PatchRepoSelectionTests
{
    private static IReadOnlyList<PatchRepo> Repos => PatchRepo.KnownRepos;

    [Fact]
    public void IndexOfPreferred_FindsSavedRepoIgnoringCase()
    {
        var second = Repos[1].FullName;
        Assert.Equal(1, PatchRepoSelection.IndexOfPreferred(Repos, second));
        Assert.Equal(1, PatchRepoSelection.IndexOfPreferred(Repos, second.ToUpperInvariant()));
        Assert.Equal(0, PatchRepoSelection.IndexOfPreferred(Repos, Repos[0].FullName));
    }

    [Fact]
    public void IndexOfPreferred_ReturnsMinusOneWhenMissing()
    {
        Assert.Equal(-1, PatchRepoSelection.IndexOfPreferred(Repos, "someone/else"));
        Assert.Equal(-1, PatchRepoSelection.IndexOfPreferred(Repos, ""));
        Assert.Equal(-1, PatchRepoSelection.IndexOfPreferred(Repos, null));
    }

    [Fact]
    public void ParseSelection_EmptyInputUsesDefault()
    {
        Assert.Equal(1, PatchRepoSelection.ParseSelection("", 2, 1));
        Assert.Equal(1, PatchRepoSelection.ParseSelection(null, 2, 1));
    }

    [Fact]
    public void ParseSelection_ValidNumberWinsOverDefault()
    {
        Assert.Equal(0, PatchRepoSelection.ParseSelection("1", 2, 1));
        Assert.Equal(1, PatchRepoSelection.ParseSelection(" 2 ", 2, 0));
    }

    [Fact]
    public void ParseSelection_InvalidInputUsesDefault()
    {
        Assert.Equal(1, PatchRepoSelection.ParseSelection("x", 2, 1));
        Assert.Equal(1, PatchRepoSelection.ParseSelection("0", 2, 1));
        Assert.Equal(1, PatchRepoSelection.ParseSelection("3", 2, 1));
    }
}