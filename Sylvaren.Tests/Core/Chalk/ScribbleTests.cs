using Sylvaren.Core.Chalk;

namespace Sylvaren.Tests.Core.Chalk;

public class ScribbleTests
{
    [Fact]
    public void ANewFaceIsClean() => Assert.True(new Scribble().IsEmpty);

    [Fact]
    public void ADotIsALineOfOne()
    {
        var scribble = new Scribble();
        Assert.Equal(1, scribble.Draw(3, 4, 3, 4));
        Assert.True(scribble.Has(3, 4));
        Assert.Equal(0, scribble.Draw(3, 4, 3, 4));
    }

    [Fact]
    public void ALineLeavesNoGaps()
    {
        var scribble = new Scribble();
        Assert.Equal(11, scribble.Draw(2, 1, 12, 6));
        for (int u = 2; u <= 12; u++) Assert.Contains(scribble.Marks(), m => m.U == u);
    }

    [Fact]
    public void ALineOverTheEdgeStopsAtTheEdge()
    {
        var scribble = new Scribble();
        Assert.Equal(6, scribble.Draw(10, 5, 20, 5));
        Assert.True(scribble.Has(15, 5));
    }

    [Fact]
    public void FarAwayLinesAreIgnored() => Assert.Equal(0, new Scribble().Draw(0, 0, 100000, 0));

    [Fact]
    public void RubbingOutTakesOnlyThePath()
    {
        var scribble = new Scribble();
        for (int v = 0; v < Scribble.Size; v++) scribble.Draw(0, v, 15, v);
        Assert.Equal(5, scribble.RubOut(7, 7, 11, 7));
        Assert.False(scribble.Has(9, 7));
        Assert.True(scribble.Has(6, 7));
        Assert.True(scribble.Has(9, 6));
        Assert.True(scribble.Has(9, 8));
    }

    [Fact]
    public void ABroadRubTakesAWideStrip()
    {
        var scribble = new Scribble();
        for (int v = 0; v < Scribble.Size; v++) scribble.Draw(0, v, 15, v);
        Assert.Equal(21, scribble.RubOut(7, 7, 11, 7, reach: 1));
        Assert.False(scribble.Has(6, 6));
        Assert.False(scribble.Has(12, 8));
        Assert.True(scribble.Has(5, 7));
        Assert.True(scribble.Has(9, 9));
    }

    [Fact]
    public void AScribbleSurvivesBeingSaved()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 15);
        scribble.Draw(15, 0, 0, 15);
        Assert.Equal(scribble.Marks(), Scribble.FromBytes(scribble.ToBytes()).Marks());
    }

    [Fact]
    public void BrokenBytesGiveACleanFace() => Assert.True(Scribble.FromBytes([1, 2, 3]).IsEmpty);

    static readonly ChalkInk blue = new(true, ChalkColour.Blue);

    [Fact]
    public void AMarkKeepsTheInkItWasDrawnWith()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 3, 0, blue);
        Assert.Equal(blue, scribble.InkAt(2, 0));
    }

    [Fact]
    public void DrawingOverInAnotherInkTakesItAndCounts()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 3, 0);
        Assert.Equal(2, scribble.Draw(2, 0, 3, 0, blue));
        Assert.Equal(blue, scribble.InkAt(3, 0));
        Assert.Equal(default, scribble.InkAt(1, 0));
        Assert.Equal(0, scribble.Draw(2, 0, 3, 0, blue));
    }

    [Fact]
    public void InksSurviveBeingSaved()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 15, blue);
        Assert.Equal(blue, Scribble.FromBytes(scribble.ToBytes()).InkAt(7, 7));
    }

    [Fact]
    public void ScribblesFromBeforeInksArePlainWhite()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 15, blue);
        var old = Scribble.FromBytes(scribble.ToBytes()[..(Scribble.Size * 2)]);
        Assert.True(old.Has(7, 7));
        Assert.Equal(new ChalkInk(false, ChalkColour.White), old.InkAt(7, 7));
    }

    [Fact]
    public void AOneInkFaceSavesSmall()
    {
        var scribble = new Scribble();
        for (int v = 0; v < Scribble.Size; v++) scribble.Draw(0, v, 15, v, blue);
        Assert.Equal(Scribble.Size * 2 + 2, scribble.ToBytes().Length);
    }

    [Fact]
    public void MixedInksSurviveBeingSaved()
    {
        var red = new ChalkInk(false, ChalkColour.Red);
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 0, blue);
        scribble.Draw(0, 5, 15, 5, red);
        var loaded = Scribble.FromBytes(scribble.ToBytes());
        Assert.Equal(blue, loaded.InkAt(3, 0));
        Assert.Equal(red, loaded.InkAt(3, 5));
    }

    [Fact]
    public void BrokenInksGiveACleanFace()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 0, blue);
        Assert.True(Scribble.FromBytes([.. scribble.ToBytes(), 0]).IsEmpty);
    }

    [Fact]
    public void OnlyLinesCrossingTheFaceTouchIt()
    {
        Assert.True(Scribble.Touches(-5, 3, 2, 3));
        Assert.False(Scribble.Touches(-5, 3, -1, 3));
    }

    [Fact]
    public void ASavedScribbleIsTheSameAsItself()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 15, blue);
        scribble.RubOut(3, 3, 5, 5);
        Assert.True(Scribble.FromBytes(scribble.ToBytes()).SameAs(scribble));
    }

    [Fact]
    public void AnotherInkIsNotTheSame()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 0, 15, 15, blue);
        var other = Scribble.FromBytes(scribble.ToBytes());
        other.Draw(4, 4, 4, 4);
        Assert.False(other.SameAs(scribble));
    }
}
