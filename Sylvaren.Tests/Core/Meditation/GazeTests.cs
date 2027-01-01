using Sylvaren.Core.Meditation;

namespace Sylvaren.Tests.Core.Meditation;

public class GazeTests
{
    static readonly (double, double, double) eyes = (10, 5, 10), north = Gaze.Direction(0, 0);

    [Fact]
    public void StraightAheadIsNorthAndUpIsUp()
    {
        Assert.Equal((0, 0, -1), north);
        Assert.Equal(1, Gaze.Direction(Math.PI / 2, 0).Y, 6);
        Assert.Equal(-1, Gaze.Direction(0, Math.PI / 2).X, 6);
    }

    [Theory]
    [InlineData(10, 5, 6, true)]
    [InlineData(10.4, 5, 6, true)]
    [InlineData(10.5, 5, 6, false)]
    [InlineData(10.4, 5, 9, false)]
    [InlineData(10, 5, 14, false)]
    [InlineData(10, 5, 10, false)]
    public void OnlyWhatIsNearTheMiddleIsLookedAt(double x, double y, double z, bool isLookedAt) =>
        Assert.Equal(isLookedAt, Gaze.On((x, y, z), eyes, north) > 0);

    [Fact]
    public void TheStraighterOneWins() => Assert.True(Gaze.On((10.1, 5, 6), eyes, north) > Gaze.On((10.3, 5, 6), eyes, north));
}
