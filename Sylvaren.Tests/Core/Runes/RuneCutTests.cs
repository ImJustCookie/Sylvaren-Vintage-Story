using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class RuneCutTests
{
    static bool At(bool[] cut, double x, double y) => cut[(int)(y + 16) * RuneCut.Pixels + (int)(x + 16)];

    static (double X, double Y) Halfway(int a, int b)
    {
        if (a == Figure.Middle || b == Figure.Middle) return (RuneCut.DotUpwards(Math.Min(a, b)).X / 2, RuneCut.DotUpwards(Math.Min(a, b)).Y / 2);
        double turn = ((b == (a + 1) % Figure.RingDots ? a : b) + 0.5) * Math.PI / 3;
        return (RuneCut.PixelsToDot * Math.Sin(turn), RuneCut.PixelsToDot * Math.Cos(turn));
    }

    [Fact]
    public void EveryStrokeIsCutWhereItIsDrawnAndNowhereElse()
    {
        for (int drawn = 0; drawn < Figure.StrokeCount; drawn++)
        {
            var (a, b) = Figure.StrokeEnds(drawn);
            var cut = RuneCut.RowsFromBottom(default(Figure).With(a, b));
            for (int other = 0; other < Figure.StrokeCount; other++)
            {
                var (x, y) = Halfway(Figure.StrokeEnds(other).A, Figure.StrokeEnds(other).B);
                Assert.Equal(other == drawn, At(cut, x, y));
            }
        }
    }

    [Fact]
    public void NothingRunsThroughARing()
    {
        var cut = RuneCut.RowsFromBottom(default(Figure).With(0, Figure.Middle).WithMark(Figure.Middle, Mark.Ring));
        Assert.False(At(cut, 0, 0));
        Assert.True(At(RuneCut.RowsFromBottom(default(Figure).WithMark(Figure.Middle, Mark.DoubleRing)), 0, 0));
    }

    [Fact]
    public void RubbingAStrokeTakesOnlyThatOne()
    {
        var whole = new Figure((1 << Figure.StrokeCount) - 1, 0);
        for (int stroke = 0; stroke < Figure.StrokeCount; stroke++)
        {
            var (a, b) = Figure.StrokeEnds(stroke);
            var (x, y) = Halfway(a, b);
            Assert.Equal(whole.Without(a, b), RuneCut.RubbedAt(whole, whole, x, y));
        }
    }

    [Fact]
    public void RubbingWhereStrokesMeetTakesNone()
    {
        var figure = default(Figure).With(0, Figure.Middle).With(3, Figure.Middle);
        Assert.Equal(figure, RuneCut.RubbedAt(figure, figure, 0, 0));
    }

    [Fact]
    public void RubbingAMarkLeavesTheStrokeUnderIt()
    {
        var stroke = default(Figure).With(0, Figure.Middle);
        var marked = stroke.WithMark(0, Mark.Ring);
        Assert.Equal(stroke, RuneCut.RubbedAt(marked, marked, 0, RuneCut.PixelsToDot));
        Assert.Equal(stroke, RuneCut.RubbedAt(marked, stroke, 0, RuneCut.PixelsToDot));
    }

    [Fact]
    public void EveryMarkIsCentredOnItsDot()
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
        {
            var cut = RuneCut.RowsFromBottom(default(Figure).WithMark(dot, Mark.Ring));
            var (x, y) = RuneCut.DotUpwards(dot);
            for (double i = 0.5; i < 5; i++)
                for (double j = 0.5; j < 5; j++)
                {
                    Assert.Equal(At(cut, x + i, y + j), At(cut, x - i, y + j));
                    Assert.Equal(At(cut, x + i, y + j), At(cut, x + i, y - j));
                }
        }
    }

    [Fact]
    public void AnEmptyFigureIsNotCut() => Assert.DoesNotContain(true, RuneCut.RowsFromBottom(default));
}
