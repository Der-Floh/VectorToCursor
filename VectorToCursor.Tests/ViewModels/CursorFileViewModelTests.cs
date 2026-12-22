using VectorToCursor.Domain;
using VectorToCursor.Rendering;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Tests.ViewModels;

public sealed class CursorFileViewModelTests
{
    [Theory]
    [InlineData("left-half.svg", "left-half.cur", "32 × 32 units, saves as left-half.cur")]
    [InlineData("css-blink.svg", "css-blink.ani", "Animated, 0.2 s loop, 32 × 32 units, saves as css-blink.ani")]
    public void Load_UsableSvg_DescribesWhatItBecomes(string svgName, string expectedCursorName, string expectedDetails)
    {
        using CursorFileViewModel file = Load(svgName);

        Assert.Equal(expectedCursorName, file.CursorName);
        Assert.Equal(expectedDetails, file.Details);
        Assert.Equal("Needs a hotspot", file.Status);
        Assert.Equal($"{svgName}, Needs a hotspot", file.ToString());
    }

    [Fact]
    public void Load_UnusableSvg_KeepsTheProblem()
    {
        using CursorFileViewModel file = Load("malformed.svg");

        Assert.NotNull(file.Problem);
        Assert.False(file.NeedsHotspot);
        Assert.Equal("Can't be converted", file.Status);
    }

    [Fact]
    public void Hotspot_SetOnTheCanvas_IsShownInTheTextBoxes()
    {
        using CursorFileViewModel file = Load("css-blink.svg");

        file.PickHotspot(0.25, 0.4, snapDistance: 0, tolerance: 0.01);

        Assert.Equal(("8", "12.8"), (file.HotspotXText, file.HotspotYText));
        Assert.Equal("Hotspot 8, 12.8 · Animated", file.Status);
    }

    [Fact]
    public void HotspotText_Typed_SetsTheHotspotAndStaysAsTypedUntilTypingEnds()
    {
        using CursorFileViewModel file = Load("left-half.svg");

        file.HotspotXText = "3";
        Assert.Null(file.Hotspot);
        file.HotspotYText = "2,50";

        Assert.Equal(new SvgPoint(3, 2.5), file.Hotspot);
        Assert.Equal("2,50", file.HotspotYText);

        file.FinishTypingHotspot();
        Assert.Equal("2.5", file.HotspotYText);
    }

    [Theory]
    [InlineData("40")]
    [InlineData("left")]
    public void HotspotText_Unusable_KeepsTheHotspotAndExplainsWhatIsAllowed(string text)
    {
        using CursorFileViewModel file = Load("left-half.svg");
        file.Hotspot = new SvgPoint(3, 2);

        file.HotspotXText = text;

        Assert.Equal(new SvgPoint(3, 2), file.Hotspot);
        Assert.True(file.HasHotspotXError);
        Assert.False(file.HasHotspotYError);
        Assert.Equal("Enter numbers within x 0 to 32 and y 0 to 32.", file.HotspotError);

        file.FinishTypingHotspot();
        Assert.Equal("3", file.HotspotXText);
        Assert.Null(file.HotspotError);
    }

    [Fact]
    public void HotspotText_Cleared_IsNoError()
    {
        using CursorFileViewModel file = Load("left-half.svg");
        file.Hotspot = new SvgPoint(3, 2);

        file.HotspotXText = "";

        Assert.Null(file.HotspotError);
        Assert.Equal(new SvgPoint(3, 2), file.Hotspot);
    }

    [Theory]
    [InlineData("left-half.svg", true)]
    [InlineData("left-half-offset.svg", false)]
    public void TakeHotspotFrom_KeepsItOnlyInsideTheNewArtwork(string newSvg, bool isKept)
    {
        using CursorFileViewModel older = Load("left-half.svg");
        using CursorFileViewModel newer = Load(newSvg);
        older.Hotspot = new SvgPoint(30, 2);

        newer.TakeHotspotFrom(older);

        Assert.Equal(isKept ? older.Hotspot : null, newer.Hotspot);
    }

    [Fact]
    public void IsSameFileAs_ComparesPathsAndOnlyNamesWithoutThem()
    {
        using CursorFileViewModel withPath = CursorFileViewModel.Load(new SkiaSvgLoader(), new SvgSource("a.svg", [], "/cursors/a.svg"));
        using CursorFileViewModel withoutPath = CursorFileViewModel.Load(new SkiaSvgLoader(), new SvgSource("a.svg", []));

        Assert.True(withPath.IsSameFileAs(new SvgSource("a.svg", [1], "/cursors/A.svg")));
        Assert.False(withPath.IsSameFileAs(new SvgSource("a.svg", [], "/other/a.svg")));
        Assert.False(withPath.IsSameFileAs(new SvgSource("a.svg", [])));
        Assert.True(withoutPath.IsSameFileAs(new SvgSource("a.svg", [1])));
        Assert.False(withoutPath.IsSameFileAs(new SvgSource("b.svg", [])));
    }

    private static CursorFileViewModel Load(string testFile) => CursorFileViewModel.Load(new SkiaSvgLoader(), TestFiles.Load(testFile));
}
