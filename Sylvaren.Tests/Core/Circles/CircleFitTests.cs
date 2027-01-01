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

    static RingVerdict Verdict(List<(int X, int Z)> marks) => CircleFit.Read(marks).Verdict;

    static (int, int) Block(List<(int X, int Z)> marks)
    {
        var (verdict, x, z) = CircleFit.Read(marks);
        Assert.Equal(RingVerdict.Fits, verdict);
        return (x, z);
    }

    [Fact]
    public void ARoundRingFindsItsBlock() => Assert.Equal((5, 7), Block(Ring(5 * 16 + 8, 7 * 16 + 8, 22.5)));

    [Fact]
    public void AShakyHandIsGoodEnough() => Assert.Equal((5, 7), Block(Ring(5 * 16 + 9, 7 * 16 + 7, 21, wobble: 1.5)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, -1)]
    [InlineData(-1, 1)]
    public void ARingTouchingTheEdgesOfTheThreeByThreeCounts(int offX, int offZ) =>
        Assert.Equal((5, 7), Block(Ring(5 * 16 + 8 + offX, 7 * 16 + 8 + offZ, 23.4, wobble: 0.6)));

    [Fact]
    public void ItWorksOnBothSidesOfZero() => Assert.Equal((-3, -2), Block(Ring(-3 * 16 + 8, -2 * 16 + 8, 22.5)));

    [Fact]
    public void ARingAcrossTheBlockLinesIsOffTheGrid() => Assert.Equal(RingVerdict.OffTheGrid, Verdict(Ring(5 * 16 + 15, 7 * 16 + 8, 22.5)));

    [Fact]
    public void ATwoBlockRingIsTooSmall() => Assert.Equal(RingVerdict.TooSmall, Verdict(Ring(88, 120, 16)));

    [Fact]
    public void AFourBlockRingIsTooBig() => Assert.Equal(RingVerdict.TooBig, Verdict(Ring(88, 120, 31)));

    [Fact]
    public void AnArcIsNotARing() => Assert.Equal(RingVerdict.NotARing, Verdict(Ring(88, 120, 22.5, to: 250)));

    [Fact]
    public void AFewSpecksInsideAreForgiven()
    {
        var specks = Line(80, 118, 87, 118).ToList();
        Assert.Equal(RingVerdict.Fits, CircleFit.Read(Ring(88, 120, 22.5), specks).Verdict);
    }

    [Fact]
    public void ScribblesInsideTheRingSpoilIt()
    {
        var scribble = Line(75, 110, 100, 115).Concat(Line(100, 115, 78, 130)).ToList();
        Assert.Equal(RingVerdict.NotARing, CircleFit.Read(Ring(88, 120, 22.5), scribble).Verdict);
    }

    [Fact]
    public void ChalkOutsideTheRingIsNoneOfItsBusiness()
    {
        var outside = Line(120, 90, 150, 140).ToList();
        Assert.Equal(RingVerdict.Fits, CircleFit.Read(Ring(88, 120, 22.5), outside).Verdict);
    }

    [Fact]
    public void ATinyGapIsStillARing() => Block(Ring(88, 120, 22.5, to: 350));

    [Fact]
    public void ARingWithABiteOutOfItIsNotARing()
    {
        var marks = Ring(88, 120, 22.5, from: 40).Concat(Line(110, 120, 96, 112)).Concat(Line(96, 112, 105, 134)).ToList();
        Assert.Equal(RingVerdict.NotARing, Verdict(marks));
    }

    static IEnumerable<(int X, int Z)> Line(int x0, int z0, int x1, int z1)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(z1 - z0));
        for (int i = 0; i <= steps; i++) yield return (x0 + (x1 - x0) * i / steps, z0 + (z1 - z0) * i / steps);
    }

    [Fact]
    public void AStraightLineIsNotARing() => Assert.Equal(RingVerdict.NotARing, Verdict([.. Enumerable.Range(0, 60).Select(x => (x, 3))]));

    [Fact]
    public void ScribblingAllOverIsNotARing()
    {
        var marks = Ring(88, 120, 22.5);
        for (int x = 70; x < 106; x++)
            for (int z = 110; z < 130; z += 2) marks.Add((x, z));
        Assert.Equal(RingVerdict.NotARing, Verdict(marks));
    }

    [Fact]
    public void AFewMarksAreNotARing() => Assert.Equal(RingVerdict.NotARing, Verdict(Ring(88, 120, 22.5).Take(20).ToList()));

    [Fact]
    public void OnlyTheRingJustDrawnIsRead()
    {
        var mine = Ring(5 * 16 + 8, 7 * 16 + 8, 22.5);
        var all = mine.Concat(Ring(8 * 16 + 8, 7 * 16 + 8, 22.5)).Concat(Ring(6 * 16 + 8, 4 * 16 + 8, 16)).ToHashSet();
        var joined = CircleFit.JoinedTo(mine[0], all);
        Assert.Equal(mine.ToHashSet(), joined.ToHashSet());
        Assert.Equal((5, 7), Block(joined));
    }

    [Fact]
    public void SmallGapsBetweenStrokesStillJoin()
    {
        var ring = Ring(88, 120, 22.5, to: 175).Concat(Ring(88, 120, 22.5, from: 181)).ToHashSet();
        Assert.Equal(ring.Count, CircleFit.JoinedTo(ring.First(), ring).Count);
    }

    [Fact]
    public void StraysSpoilARingWhereverTheyAre()
    {
        var ring = Ring(88, 120, 22.5);
        Assert.Equal(RingVerdict.Fits, CircleFit.Read(ring, null, ring.Count / 20).Verdict);
        Assert.Equal(RingVerdict.NotARing, CircleFit.Read(ring, null, ring.Count / 4).Verdict);
    }

    [Fact]
    public void AFloorFullOfChalkIsGivenUp()
    {
        var floor = Enumerable.Range(0, 144 * 144).Select(n => (n % 144, n / 144)).ToHashSet();
        Assert.InRange(CircleFit.JoinedTo((70, 70), floor).Count, CircleFit.MostMarks + 1, CircleFit.MostMarks + 25);
    }
}
