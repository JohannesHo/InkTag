using System.IO;
using InkTag.Core;
using InkTag.Gui.ViewModels;
using Xunit;

namespace InkTag.Tests;

public class ComicStatusFlagsTests
{
    private static ComicItemViewModel Make(ComicInfo info, bool hasXml = true) =>
        new(Path.Combine(Path.GetTempPath(), "x.cbz"), info, hasXml);

    private static void AssertOnly(ComicItemViewModel c, string expected)
    {
        Assert.Equal(expected == "ERROR", c.IsStatusError);
        Assert.Equal(expected == "UNTAGGED", c.IsStatusUntagged);
        Assert.Equal(expected == "MODIFIED", c.IsStatusModified);
        Assert.Equal(expected == "TAGGED", c.IsStatusTagged);
        Assert.Equal(expected, c.StatusBadgeText);
    }

    [Fact]
    public void NoMetadata_IsUntaggedOnly() =>
        AssertOnly(Make(new ComicInfo(), hasXml: false), "UNTAGGED");

    [Fact]
    public void TaggedComic_IsTaggedOnly() =>
        AssertOnly(Make(new ComicInfo { Series = "Batman", Title = "Issue" }), "TAGGED");

    [Fact]
    public void EditingTaggedComic_BecomesModified()
    {
        var c = Make(new ComicInfo { Series = "Batman", Title = "Issue" });
        c.IsDirty = true;
        AssertOnly(c, "MODIFIED");
    }

    [Fact]
    public void ReadError_WinsOverEverything()
    {
        var c = Make(new ComicInfo { Series = "Batman" });
        c.IsDirty = true;
        c.HasReadError = true;
        AssertOnly(c, "ERROR");
    }

    [Fact]
    public void StatusChanges_DoNotMarkComicDirty()
    {
        var c = Make(new ComicInfo { Series = "Batman", Title = "Issue" });
        Assert.False(c.IsDirty);

        c.HasReadError = true;
        c.HasReadError = false;

        Assert.False(c.IsDirty);
    }

    [Fact]
    public void RowSelection_IsActiveToggle_DoesNotMarkComicDirty()
    {
        // Regression: clicking a row in the main grid moves ActiveComic, which flips IsActive
        // on the outgoing and the incoming item. IsActive is pure UI state — the badge must
        // stay TAGGED, not MODIFIED.
        var c = Make(new ComicInfo { Series = "Batman", Title = "Issue" });
        Assert.False(c.IsDirty);

        c.IsActive = true;
        Assert.False(c.IsDirty);

        c.IsActive = false;
        Assert.False(c.IsDirty);
        AssertOnly(c, "TAGGED");
    }

    [Fact]
    public void RealMetadataEdit_StillMarksComicDirty()
    {
        // Counterpart of the IsActive exemption: genuine field edits must keep setting the flag.
        var c = Make(new ComicInfo { Series = "Batman", Title = "Issue" });
        c.Series = "Batman Beyond";
        Assert.True(c.IsDirty);
    }
}
