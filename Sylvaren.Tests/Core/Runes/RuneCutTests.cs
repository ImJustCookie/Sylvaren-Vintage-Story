using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class RuneCutTests
{
    static bool At(bool[] cut, double x, double y) => cut[(int)(y + 16) * RuneCut.Pixels + (int)(x + 16)];

    static (double X, double Y) Halfway(int a, int b)
    {
        if (a == Figure.Middle || b == Figure.Middle) return (RuneCut.Dot(Math.Min(a, b)).X / 2, RuneCut.Dot(Math.Min(a, b)).Y / 2);
        double turn = ((b == (a + 1) % Figure.RingDots ? a : b) + 0.5) * Math.PI / 3;
        return (RuneCut.Radius * Math.Sin(turn), RuneCut.Radius * Math.Cos(turn));
    }

    [Fact]
    public void EveryStrokeIsCutWhereItIsDrawnAndNowhereElse()
    {
        for (int drawn = 0; drawn < Figure.StrokeCount; drawn++)
        {
            var (a, b) = Figure.StrokeEnds(drawn);
            var cut = RuneCut.Of(default(Figure).With(a, b));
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
        var cut = RuneCut.Of(default(Figure).With(0, Figure.Middle).WithMark(Figure.Middle, Mark.Ring));
        Assert.False(At(cut, 0, 0));
        Assert.True(At(RuneCut.Of(default(Figure).WithMark(Figure.Middle, Mark.DoubleRing)), 0, 0));
    }

    [Fact]
    public void AnEmptyFigureIsNotCut() => Assert.DoesNotContain(true, RuneCut.Of(default));
}
