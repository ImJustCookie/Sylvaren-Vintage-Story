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

    [Fact]
    public void ANewCircleIsBlank() => Assert.True(new Circle().IsBlank);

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
