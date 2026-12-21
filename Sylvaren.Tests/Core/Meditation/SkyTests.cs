using Sylvaren.Core.Meditation;

namespace Sylvaren.Tests.Core.Meditation;

public class SkyTests
{
    [Fact]
    public void TheMoonShowsOnAClearNight() => Assert.True(Sky.MoonVisible(-0.5, 0.7, true, 0, 0.1));

    [Theory]
    [InlineData(0.2, 0.7, true, 0, 0.1)]
    [InlineData(-0.5, -0.1, true, 0, 0.1)]
    [InlineData(-0.5, 0.7, false, 0, 0.1)]
    [InlineData(-0.5, 0.7, true, 0.4, 0.1)]
    [InlineData(-0.5, 0.7, true, 0, 0.8)]
    public void DayMoonsetRoofsRainAndCloudsHideIt(double sun, double moon, bool open, double precipitation, double clouds) =>
        Assert.False(Sky.MoonVisible(sun, moon, open, precipitation, clouds));
}
