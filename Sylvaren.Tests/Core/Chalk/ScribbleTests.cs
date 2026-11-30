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
    public void RubbingOutTakesAWideStrip()
    {
        var scribble = new Scribble();
        for (int v = 0; v < Scribble.Size; v++) scribble.Draw(0, v, 15, v);
        Assert.Equal(21, scribble.RubOut(7, 7, 11, 7));
        Assert.False(scribble.Has(6, 6));
        Assert.False(scribble.Has(12, 8));
        Assert.True(scribble.Has(5, 7));
        Assert.True(scribble.Has(8, 9));
    }

    [Fact]
    public void ChalkSometimesLeavesASpeckBesideTheLine()
    {
        var scribble = new Scribble();
        for (int v = 1; v < Scribble.Size; v += 3) scribble.Draw(0, v, 15, v);
        var specks = scribble.Bleed(42).ToList();
        Assert.InRange(specks.Count, 1, 32);
        Assert.All(specks, s => Assert.False(scribble.Has(s.U, s.V)));
        Assert.All(specks, s => Assert.True(scribble.Has(s.U, s.V - 1) || scribble.Has(s.U, s.V + 1)));
    }

    [Fact]
    public void TheSpecksStayPut()
    {
        var scribble = new Scribble();
        scribble.Draw(0, 7, 15, 7);
        Assert.Equal(scribble.Bleed(7), scribble.Bleed(7));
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
}
