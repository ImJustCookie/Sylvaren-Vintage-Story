using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class BreathTests
{
    const double Half = 0.5, Max = 40000;

    static double LeftAfter(double seconds, double share)
    {
        double oxygen = Max;
        for (int i = 0; i < seconds; i++)
            oxygen = Breath.Back(oxygen - Breath.SpentPerSecond, Max, false, 1, share);
        return oxygen;
    }

    [Fact]
    public void UnderWaterItLastsTwiceAsLong() => Assert.Equal(Max / 2, LeftAfter(Max / Breath.SpentPerSecond, Half));

    [Fact]
    public void ItFollowsTheShareAsked() => Assert.Equal(Max * 3 / 4, LeftAfter(Max / Breath.SpentPerSecond, 0.75));

    [Fact]
    public void ItNeverGoesAboveMax() => Assert.Equal(Max, Breath.Back(Max - 100, Max, false, 1, Half));

    [Fact]
    public void WithAirNothingIsGiven() => Assert.Equal(1000, Breath.Back(1000, Max, true, 1, Half));

    [Fact]
    public void OnceOutOfAirNothingIsGiven() => Assert.Equal(0, Breath.Back(0, Max, false, 1, Half));
}
