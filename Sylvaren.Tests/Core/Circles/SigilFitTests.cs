using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class SigilFitTests
{
    const double X = 5 * 16 + 8, Z = 7 * 16 + 8, R = 22.5;

    static HashSet<(int X, int Z)> Ring(double cx, double cz, double radius)
    {
        var marks = new HashSet<(int, int)>();
        for (double degrees = 0; degrees < 360; degrees += 1)
        {
            double angle = degrees * Math.PI / 180;
            marks.Add(((int)Math.Floor(cx + radius * Math.Cos(angle)), (int)Math.Floor(cz + radius * Math.Sin(angle))));
        }
        return marks;
    }

    // gap: a share of each side left out, starting halfway
    static HashSet<(int X, int Z)> Polygon(double cx, double cz, double reach, double tilt, int corners, double wobble = 0, double gap = 0)
    {
        var marks = new HashSet<(int, int)>();
        for (int side = 0; side < corners; side++)
        {
            double a = (tilt + side * 360.0 / corners) * Math.PI / 180, b = (tilt + (side + 1) * 360.0 / corners) * Math.PI / 180;
            double ax = cx + reach * Math.Cos(a), az = cz + reach * Math.Sin(a), bx = cx + reach * Math.Cos(b), bz = cz + reach * Math.Sin(b);
            double length = Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
            for (double t = 0; t <= 1; t += 0.25 / length)
            {
                if (t > 0.5 && t < 0.5 + gap) continue;
                double bow = wobble * Math.Sin(t * Math.PI * 3);
                double x = ax + (bx - ax) * t - (bz - az) / length * bow, z = az + (bz - az) * t + (bx - ax) / length * bow;
                marks.Add(((int)Math.Floor(x), (int)Math.Floor(z)));
            }
        }
        return marks;
    }

    static HashSet<(int X, int Z)> Square(double cx, double cz, double reach, double tilt, double wobble = 0, double gap = 0) =>
        Polygon(cx, cz, reach, tilt, 4, wobble, gap);

    static List<(int X, int Z)> Sigil(double tilt, double reach = R, double wobble = 0, double gap = 0, double offX = 0, double offZ = 0) =>
        [.. Square(X, Z, reach, tilt, wobble, gap).Union(Square(X + offX, Z + offZ, reach, tilt + 45, wobble, gap))];

    static int Tilt(List<(int X, int Z)> marks)
    {
        var (verdict, x, z, tilt) = SigilFit.Read(marks);
        Assert.Equal(RingVerdict.Fits, verdict);
        Assert.Equal((5, 7), (x, z));
        return tilt;
    }

    static void Near(int expected, int tilt) => Assert.InRange(((tilt - expected) % 45 + 45 + 22) % 45, 19, 25);

    static RingVerdict Verdict(IEnumerable<(int X, int Z)> marks) => SigilFit.Read([.. marks]).Verdict;

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    [InlineData(30)]
    [InlineData(44)]
    [InlineData(77)]
    public void ASigilFindsItsBlockAndHowItIsTurned(int tilt) => Near(tilt, Tilt(Sigil(tilt)));

    [Theory]
    [InlineData(5)]
    [InlineData(20)]
    [InlineData(38)]
    public void AShakyHandWithAGapOrTwoIsGoodEnough(int tilt)
    {
        var marks = Sigil(tilt, wobble: 1.5, gap: 0.05, offX: 1, offZ: 0.5);
        Near(tilt, Tilt(marks));
        Assert.Equal(marks.Count, CircleFit.JoinedTo(marks[0], marks.ToHashSet()).Count);
    }

    [Fact]
    public void SquaresALittleOffCentreStillCount() => Near(25, Tilt(Sigil(25, offX: 1.5, offZ: -1)));

    [Fact]
    public void SquaresTurnedALittleLessThanAnEighthStillCount() =>
        Near(8, Tilt([.. Square(X, Z, R, 10).Union(Square(X, Z, R, 51))]));

    [Theory]
    [InlineData(20)]
    [InlineData(26)]
    public void ItReadsAcrossTheSizeBand(double reach) => Near(15, Tilt(Sigil(15, reach, wobble: 1)));

    [Fact]
    public void OneSquareIsNotASigil() => Assert.Equal(RingVerdict.NotARing, Verdict(Square(X, Z, R, 10)));

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    public void SquaresNotTurnedAnEighthAreNotASigil(double turn) =>
        Assert.Equal(RingVerdict.NotARing, Verdict(Square(X, Z, R, 10).Union(Square(X, Z, R, 10 + turn))));

    [Fact]
    public void SquaresOfDifferentSizesAreNotASigil() =>
        Assert.Equal(RingVerdict.NotARing, Verdict(Square(X, Z, R, 10).Union(Square(X, Z, R * 0.75, 55))));

    [Fact]
    public void SquaresOfNearlyTheSameSizeStillCount() => Near(10, Tilt([.. Square(X, Z, 25, 10).Union(Square(X, Z, 23, 55))]));

    [Fact]
    public void SquaresApartAreNotASigil() =>
        Assert.Equal(RingVerdict.NotARing, Verdict(Square(X - 4, Z, R, 10).Union(Square(X + 4, Z, R, 55))));

    [Fact]
    public void APlainRingIsNotASigilAndASigilIsNotAPlainRing()
    {
        Assert.Equal(RingVerdict.NotARing, Verdict(Ring(X, Z, 22.5)));
        Assert.Equal(RingVerdict.Fits, CircleFit.Read([.. Ring(X, Z, 22.5)]).Verdict);
        foreach (int tilt in new[] { 0, 20, 35 })
            Assert.Equal(RingVerdict.NotARing, CircleFit.Read(Sigil(tilt)).Verdict);
    }

    [Fact]
    public void ARingWithATriangleIsNotASigil() =>
        Assert.Equal(RingVerdict.NotARing, Verdict(Ring(X, Z, 22.5).Union(Polygon(X, Z, 27, 30, 3))));

    [Fact]
    public void ASigilWithOneSideMissingIsNotASigil()
    {
        var open = Square(X, Z, R, 10).Union(Polygon(X, Z, R, 55, 4).Where(m => m.Item1 < X + 10)).ToList();
        Assert.Equal(RingVerdict.NotARing, Verdict(open));
    }

    [Fact]
    public void ScribblingOverItIsNotASigil()
    {
        var marks = Sigil(30);
        for (int x = (int)X - 12; x < X + 12; x++)
            for (int z = (int)Z - 8; z < Z + 8; z += 3) marks.Add((x, z));
        Assert.Equal(RingVerdict.NotARing, Verdict(marks.Distinct()));
    }

    [Fact]
    public void ScribblesInsideSpoilIt()
    {
        var scribble = Ring(X - 2, Z + 1, 7).ToList();
        Assert.Equal(RingVerdict.NotARing, SigilFit.Read(Sigil(30), scribble).Verdict);
    }

    [Fact]
    public void StraysSpoilItWhereverTheyAre()
    {
        var marks = Sigil(30);
        Assert.Equal(RingVerdict.Fits, SigilFit.Read(marks, null, marks.Count / 20).Verdict);
        Assert.Equal(RingVerdict.NotARing, SigilFit.Read(marks, null, marks.Count / 4).Verdict);
    }

    [Fact]
    public void ASmallSigilIsTooSmall() => Assert.Equal(RingVerdict.TooSmall, Verdict(Sigil(30, reach: 14)));

    [Fact]
    public void ASigilAcrossTheBlockLinesIsOffTheGrid() => Assert.Equal(RingVerdict.OffTheGrid,
        Verdict(Square(X + 7, Z, 26, 30).Union(Square(X + 7, Z, 26, 75))));

    [Fact]
    public void TheWidestLinesAreStillRead()
    {
        var wide = Sigil(0, CircleFit.MaxRadius).SelectMany(m => Enumerable.Range(0, 25).Select(n => (m.X + n % 5 - 2, m.Z + n / 5 - 2))).ToHashSet();
        Assert.InRange(wide.Count, 0, CircleFit.MostMarks);
    }
}
