using Sylvaren.Core.Meditation;

namespace Sylvaren.Tests.Core.Meditation;

public class VisionTests
{
    static readonly (double X, double Y, double Z) centre = (0, 0, 0);

    static List<Point> See(IEnumerable<(Trace, (double, double, double))>? traces = null,
        IEnumerable<(string, (double, double, double))>? creatures = null, (double, double, double)? moon = null,
        int perRune = 2, int total = 8) =>
        Vision.Points(centre, 16, perRune, total, traces ?? [], creatures ?? [], moon);

    [Theory]
    [InlineData(Trace.Remains, "eli")]
    [InlineData(Trace.Fire, "fael")]
    [InlineData(Trace.Dark, "thal")]
    [InlineData(Trace.Trunk, "silva")]
    [InlineData(Trace.Flowers, "daelen")]
    [InlineData(Trace.Water, "avaen")]
    public void EachTraceShowsItsRune(Trace trace, string rune) =>
        Assert.Equal([new Point(rune, (3, 1, 0))], See([(trace, (3, 1, 0))]));

    [Fact]
    public void TwoBeastsSideBySideShowTogetherBetweenThem() =>
        Assert.Equal([new Point("niraen", (4, 0, 1))], See(creatures: [("deer", (3, 0, 1)), ("deer", (5, 0, 1))]));

    [Fact]
    public void BeastsOfTwoKindsAreNotTogether() => Assert.Empty(See(creatures: [("deer", (3, 0, 1)), ("wolf", (4, 0, 1))]));

    [Fact]
    public void BeastsFurtherApartAreNotTogether() => Assert.Empty(See(creatures: [("deer", (3, 0, 1)), ("deer", (5.5, 0, 1))]));

    [Fact]
    public void ABeastIsInOnlyOnePair()
    {
        Assert.Single(See(creatures: [("deer", (0, 0, 1)), ("deer", (1.5, 0, 1)), ("deer", (3, 0, 1))]));
        Assert.Equal(2, See(creatures: [("deer", (0, 0, 1)), ("deer", (1.5, 0, 1)), ("deer", (9, 0, 1)), ("deer", (10.5, 0, 1))]).Count);
    }

    [Fact]
    public void ThingsOutOfRangeAreNotSeen() => Assert.Empty(See([(Trace.Fire, (17, 0, 0))]));

    [Fact]
    public void OnlyTheNearestOfARuneAreKept() =>
        Assert.Equal([(1.0, 0.0, 0.0), (8.0, 0.0, 0.0)], See([(Trace.Fire, (15, 0, 0)), (Trace.Fire, (1, 0, 0)), (Trace.Fire, (8, 0, 0))]).Select(p => p.At));

    [Fact]
    public void ARuneIsNotShownTwiceSideBySide() =>
        Assert.Equal([(1.0, 0.0, 0.0), (9.0, 0.0, 0.0)], See([(Trace.Fire, (1, 0, 0)), (Trace.Fire, (2, 0, 0)), (Trace.Fire, (3, 0, 0)), (Trace.Fire, (9, 0, 0))]).Select(p => p.At));

    [Fact]
    public void OnlyTheNearestOfAllAreKept() =>
        Assert.Equal(["eli", "thal"], See([(Trace.Fire, (9, 0, 0)), (Trace.Remains, (1, 0, 0)), (Trace.Dark, (2, 0, 0))], total: 2).Select(p => p.Rune));

    [Fact]
    public void AVisibleMoonShowsInItsDirection() =>
        Assert.Equal([new Point("luna", (0, Vision.MoonAway, 0))], See(moon: (0, 1, 0)));

    [Fact]
    public void TheMoonStaysPutWhileItMovesALittle() =>
        Assert.Equal(See(moon: (0.30, 0.95, 0.10)), See(moon: (0.31, 0.95, 0.11)));

    [Fact]
    public void NoMoonNoLuna() => Assert.Empty(See());

    [Fact]
    public void TheMoonShowsOnAClearNight() => Assert.True(Vision.MoonVisible(-0.5, 0.7, true, 0, 0.1));

    [Theory]
    [InlineData(0.2, 0.7, true, 0, 0.1)]
    [InlineData(-0.5, -0.1, true, 0, 0.1)]
    [InlineData(-0.5, 0.7, false, 0, 0.1)]
    [InlineData(-0.5, 0.7, true, 0.4, 0.1)]
    [InlineData(-0.5, 0.7, true, 0, 0.8)]
    public void DayMoonsetRoofsRainAndCloudsHideTheMoon(double sun, double moon, bool open, double precipitation, double clouds) =>
        Assert.False(Vision.MoonVisible(sun, moon, open, precipitation, clouds));

    [Theory]
    [InlineData(0, 0, 9, false, true)]
    [InlineData(0, 1, 9, false, true)]
    [InlineData(1, 0, 9, false, false)]
    [InlineData(0, 9, 0, false, false)]
    [InlineData(0, 0, 9, true, false)]
    public void OnlyAClosedRoomWithNoLightIsDark(int exits, int underSky, int underRoof, bool lit, bool dark) =>
        Assert.Equal(dark, Vision.IsDarkRoom(exits, underSky, underRoof, lit));

    [Fact]
    public void TheDarkGathersNearTheMiddleButNotInYourFace()
    {
        (double, double, double)[] room = [(0, 0, 0), (1, 0, 0), (3, 0, 0), (6, 0, 0)];
        Assert.Equal((1, 0, 0), Vision.DarkSpot(room, (1, 0, 0), (6, 0, 0)));
        Assert.Equal((3, 0, 0), Vision.DarkSpot(room, (1, 0, 0), (0, 0, 0)));
        Assert.Equal((0, 0, 0), Vision.DarkSpot([(0, 0, 0)], (0, 0, 0), (0, 0, 0)));
    }

    [Theory]
    [InlineData(5, 2, 1, 0)]
    [InlineData(-5, 2, -1, 0)]
    [InlineData(1, -2, 0, -1)]
    public void ATrunkShowsItsRuneOnYourSide(double x, double z, int towardsX, int towardsZ) => Assert.Equal((towardsX, towardsZ), Vision.SideFacing(x, z));

    [Fact]
    public void ALoneFlowerIsNoMeadow()
    {
        Assert.False(Vision.IsAmongFlowers(2));
        Assert.True(Vision.IsAmongFlowers(3));
    }

    static readonly List<Point> shown = [new("fael", (1, 0, 0)), new("thal", (2, 0, 0))];

    [Theory]
    [InlineData("fael", 4, true)]
    [InlineData("thal", 3, true)]
    [InlineData("fael", 2.9, false)]
    [InlineData("luna", 4, false)]
    public void AShownRuneChargedLongEnoughIsRevealed(string rune, double since, bool revealed) =>
        Assert.Equal(revealed, Vision.CanReveal(rune, shown, since, 3));

    [Fact]
    public void NothingShownRevealsNothing() => Assert.False(Vision.CanReveal("fael", [], 10, 3));
}
