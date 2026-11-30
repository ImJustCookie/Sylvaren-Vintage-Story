using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class CircleTests
{
    static Circle Written()
    {
        var circle = new Circle();
        circle.SetFigure(Layout.Heart, default(Figure).With(0, 1).WithMark(2, Mark.Ring));
        circle.SetFigure(3, default(Figure).With(4, Figure.Middle));
        circle.AddLine(3, Layout.Heart);
        return circle;
    }

    static IEnumerable<(int X, int Z)> Ring() =>
        from x in Enumerable.Range(0, Layout.Size)
        from z in Enumerable.Range(0, Layout.Size)
        where Layout.InRing(x, z)
        select (x, z);

    static Circle Traced()
    {
        var circle = new Circle();
        foreach (var (x, z) in Ring()) circle.Paint(x, z);
        return circle;
    }

    [Fact]
    public void ANewCircleIsBlank() => Assert.True(new Circle().IsBlank);

    [Fact]
    public void ANewCircleIsOnlyASketch() => Assert.False(new Circle().IsClosed);

    [Fact]
    public void ChalkGoesOnAndComesOff()
    {
        var circle = new Circle();
        Assert.True(circle.Paint(3, 4));
        Assert.False(circle.Paint(3, 4));
        Assert.True(circle.HasChalk(3, 4));
        Assert.True(circle.RubOut(3, 4));
        Assert.False(circle.HasChalk(3, 4));
        Assert.False(circle.RubOut(3, 4));
    }

    [Fact]
    public void ChalkStaysOnTheGrid() => Assert.False(new Circle().Paint(Layout.Size, 0));

    [Fact]
    public void TracingTheWholeRingClosesTheCircle()
    {
        var circle = Traced();
        Assert.True(circle.IsClosed);
        Assert.False(circle.HasChalk(Ring().First().X, Ring().First().Z));
    }

    static int Enough => (int)Math.Ceiling(Circle.Enough * Ring().Count());

    [Fact]
    public void MostOfTheRingIsEnough()
    {
        var circle = new Circle();
        foreach (var (x, z) in Ring().Take(Enough - 1)) circle.Paint(x, z);
        Assert.False(circle.IsClosed);
        var (lx, lz) = Ring().ElementAt(Enough - 1);
        circle.Paint(lx, lz);
        Assert.True(circle.IsClosed);
    }

    [Fact]
    public void StrayMarksCountAgainstTheRing()
    {
        var circle = new Circle();
        for (int x = 20; x < 25; x++) circle.Paint(x, 24);
        foreach (var (x, z) in Ring().Take(Enough + 4)) circle.Paint(x, z);
        Assert.False(circle.IsClosed);
        circle.RubOut(20, 24);
        Assert.True(circle.IsClosed);
    }

    [Fact]
    public void AClosedCircleTakesNoMoreChalk() => Assert.False(Traced().Paint(24, 24));

    [Fact]
    public void AHalfDrawnSketchSurvivesBeingSaved()
    {
        var circle = new Circle();
        foreach (var (x, z) in Ring().Take(30)) circle.Paint(x, z);
        circle.Paint(10, 40);
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.False(loaded.IsClosed);
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
                Assert.Equal(circle.HasChalk(x, z), loaded.HasChalk(x, z));
    }

    [Fact]
    public void AClosedCircleSurvivesBeingSaved() => Assert.True(Circle.FromBytes(Traced().ToBytes()).IsClosed);

    [Fact]
    public void ALineJoinsTwoPlacesOnce()
    {
        var circle = new Circle();
        Assert.True(circle.AddLine(2, 5));
        Assert.False(circle.AddLine(5, 2));
        Assert.True(circle.HasLine(5, 2));
        Assert.Single(circle.Lines);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(-1, 2)]
    [InlineData(2, Layout.Places)]
    public void ALineNeedsTwoRealPlaces(int a, int b) => Assert.False(new Circle().AddLine(a, b));

    [Fact]
    public void LinesComeOff()
    {
        var circle = Written();
        Assert.True(circle.RemoveLine(Layout.Heart, 3));
        Assert.Empty(circle.Lines);
    }

    [Fact]
    public void ACircleSurvivesBeingSaved()
    {
        var circle = Written();
        var loaded = Circle.FromBytes(circle.ToBytes());
        for (int place = 0; place < Layout.Places; place++) Assert.Equal(circle.FigureAt(place), loaded.FigureAt(place));
        Assert.Equal(circle.Lines, loaded.Lines);
    }

    [Fact]
    public void BrokenBytesGiveABlankCircle()
    {
        var bytes = Written().ToBytes();
        Assert.True(Circle.FromBytes(bytes[..10]).IsBlank);
        Assert.True(Circle.FromBytes([]).IsBlank);

        bytes[^1] = 200;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }
}
