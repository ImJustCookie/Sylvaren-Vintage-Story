using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class FigureTests
{
    [Fact]
    public void EveryStrokeHasItsOwnIndex()
    {
        var seen = new HashSet<int>();
        for (int a = 0; a < Figure.Dots; a++)
            for (int b = 0; b < Figure.Dots; b++)
                if (Figure.StrokeIndex(a, b) is int i)
                {
                    Assert.Equal(i, Figure.StrokeIndex(b, a));
                    var (x, y) = Figure.StrokeEnds(i);
                    Assert.True((x, y) == (a, b) || (x, y) == (b, a));
                    seen.Add(i);
                }
        Assert.Equal(Enumerable.Range(0, Figure.StrokeCount), seen.Order());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 0)]
    [InlineData(3, Figure.Middle)]
    public void ArcsAndSpokesAreStrokes(int a, int b) => Assert.NotNull(Figure.StrokeIndex(a, b));

    [Theory]
    [InlineData(0, 2)]
    [InlineData(0, 3)]
    [InlineData(4, 4)]
    [InlineData(0, 7)]
    public void OtherPairsAreNot(int a, int b) => Assert.Null(Figure.StrokeIndex(a, b));

    [Fact]
    public void DrawingOrderDoesNotMatter()
    {
        var a = default(Figure).With(0, 1).With(1, Figure.Middle).WithMark(3, Mark.DoubleRing);
        var b = default(Figure).WithMark(3, Mark.DoubleRing).With(Figure.Middle, 1).With(1, 0);
        Assert.Equal(a, b);
        Assert.Equal([(0, 1), (1, Figure.Middle)], a.StrokePairs());
    }

    [Fact]
    public void StrokesComeOff()
    {
        var figure = default(Figure).With(2, 3).With(3, 4).Without(3, 2);
        Assert.False(figure.Has(2, 3));
        Assert.True(figure.Has(3, 4));
    }

    [Fact]
    public void EachDotKeepsItsOwnMark()
    {
        var figure = default(Figure).WithMark(3, Mark.DoubleRing).WithMark(Figure.Middle, Mark.BigDot);
        Assert.Equal(Mark.DoubleRing, figure.MarkAt(3));
        Assert.Equal(Mark.BigDot, figure.MarkAt(Figure.Middle));
        Assert.Equal(Mark.None, figure.MarkAt(2));
        Assert.Equal(Mark.Dot, figure.WithMark(3, Mark.Dot).MarkAt(3));
    }

    [Fact]
    public void ClickingADotCyclesItsMark()
    {
        var marks = new List<Mark>();
        var figure = default(Figure);
        for (int i = 0; i < 6; i++)
        {
            figure = figure.WithNextMark(2);
            marks.Add(figure.MarkAt(2));
        }
        Assert.Equal([Mark.Dot, Mark.BigDot, Mark.Ring, Mark.DoubleRing, Mark.None, Mark.Dot], marks);
        Assert.Equal(Mark.None, figure.MarkAt(3));
    }

    [Fact]
    public void ValidFiguresHaveInkAndKnownParts()
    {
        Assert.False(default(Figure).IsValid);
        Assert.True(default(Figure).WithMark(1, Mark.Dot).IsValid);
        Assert.True(default(Figure).With(0, Figure.Middle).With(Figure.Middle, 3).With(3, 4).IsValid);
        Assert.False(new Figure(1 << 12, 0).IsValid);
        Assert.False(new Figure(0, 7u).IsValid);
        Assert.False(new Figure(0, 1u << 21).IsValid);
    }

    [Fact]
    public void AChordCannotBeDrawn() => Assert.Throws<ArgumentException>(() => default(Figure).With(0, 3));

    [Fact]
    public void EachNewStrokeAndMarkTakesChalk()
    {
        var before = default(Figure).With(0, 1).WithMark(2, Mark.Dot);
        var after = before.With(1, 2).With(3, Figure.Middle).WithMark(2, Mark.Ring).WithMark(4, Mark.Dot);
        Assert.Equal(4, Figure.ChalkFor(before, after));
    }

    [Fact]
    public void RubbingOutIsFree()
    {
        var before = default(Figure).With(0, 1).With(1, 2).WithMark(2, Mark.Ring);
        Assert.Equal(0, Figure.ChalkFor(before, default(Figure).With(0, 1)));
    }

    [Fact]
    public void TurningMovesStrokesAndMarksOneDotClockwise()
    {
        var figure = default(Figure).With(0, 1).With(5, Figure.Middle).WithMark(0, Mark.Ring).WithMark(Figure.Middle, Mark.Dot);
        var expected = default(Figure).With(1, 2).With(0, Figure.Middle).WithMark(1, Mark.Ring).WithMark(Figure.Middle, Mark.Dot);
        Assert.Equal(expected, figure.Turned(1));
    }

    [Fact]
    public void SixTurnsComeBackAround()
    {
        var figure = default(Figure).With(2, 3).With(4, Figure.Middle).WithMark(3, Mark.DoubleRing);
        Assert.Equal(figure, figure.Turned(Figure.RingDots));
        Assert.Equal(figure.Turned(-1), figure.Turned(5));
    }
}
