using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class CircleFitTests
{
    static List<(int X, int Z)> Ring(double cx, double cz, double radius, double from = 0, double to = 360, double wobble = 0)
    {
        var marks = new HashSet<(int, int)>();
        for (double degrees = from; degrees < to; degrees += 1)
        {
            double angle = degrees * Math.PI / 180;
            double r = radius + wobble * Math.Sin(angle * 5);
            marks.Add(((int)Math.Floor(cx + r * Math.Cos(angle)), (int)Math.Floor(cz + r * Math.Sin(angle))));
        }
        return [.. marks];
    }

    [Fact]
    public void ARoundRingFindsItsBlock() => Assert.Equal((5, 7), CircleFit.Centre(Ring(5 * 16 + 8, 7 * 16 + 8, 22.5)));

    [Fact]
    public void AShakyHandIsGoodEnough() => Assert.Equal((5, 7), CircleFit.Centre(Ring(5 * 16 + 9, 7 * 16 + 7, 21, wobble: 1.5)));

    [Fact]
    public void ItWorksOnBothSidesOfZero() => Assert.Equal((-3, -2), CircleFit.Centre(Ring(-3 * 16 + 8, -2 * 16 + 8, 22.5)));

    [Fact]
    public void ARingSpillingOutOfTheThreeByThreeIsNotACircle() => Assert.Null(CircleFit.Centre(Ring(5 * 16 + 13, 7 * 16 + 8, 22.5)));

    [Fact]
    public void AnArcIsNotACircle() => Assert.Null(CircleFit.Centre(Ring(88, 120, 22.5, to: 250)));

    [Fact]
    public void MostOfTheWayRoundIsEnough() => Assert.NotNull(CircleFit.Centre(Ring(88, 120, 22.5, to: 330)));

    [Theory]
    [InlineData(15)]
    [InlineData(28)]
    public void TheRingMustBeAboutThreeBlocksAcross(double radius) => Assert.Null(CircleFit.Centre(Ring(88, 120, radius)));

    [Fact]
    public void AStraightLineIsNotACircle() => Assert.Null(CircleFit.Centre([.. Enumerable.Range(0, 60).Select(x => (x, 3))]));

    [Fact]
    public void ScribblingAllOverIsNotACircle()
    {
        var marks = Ring(88, 120, 22.5);
        for (int x = 70; x < 106; x++)
            for (int z = 110; z < 130; z += 2) marks.Add((x, z));
        Assert.Null(CircleFit.Centre(marks));
    }

    [Fact]
    public void AFewMarksAreNotEnough() => Assert.Null(CircleFit.Centre(Ring(88, 120, 22.5).Take(20).ToList()));
}
