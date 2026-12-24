using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class CalmTests
{
    const double Half = 0.5;

    static double Loss(double here) => here - 1;

    [Theory]
    [InlineData(0.6)]
    [InlineData(0.2)]
    [InlineData(0)]
    public void CavesDrainLess(double here) =>
        Assert.Equal(Loss(here) * Half, Loss(here + Calm.Share(here, 0, 0, Half)), 9);

    [Theory]
    [InlineData(1)]
    [InlineData(1.3)]
    public void ItNeverRefills(double here) => Assert.Equal(0, Calm.Share(here, 0, 0, Half));

    [Fact]
    public void OurOwnShareIsNotCountedTwice()
    {
        double first = Calm.Share(0.6, 0, 0, Half);
        Assert.Equal(first, Calm.Share(0.6 + first, first, 0, Half), 9);
    }

    [Fact]
    public void OthersOffsetsAreKept() => Assert.Equal(0, Calm.Share(0.8 + 0.5, 0, 0, Half));

    [Fact]
    public void ItFollowsTheSlowingAsked() => Assert.Equal(2 * Calm.Share(0.6, 0, 0, 0.25), Calm.Share(0.6, 0, 0, Half), 9);

    [Fact]
    public void StormsAreNotEased() => Assert.Equal(0, Calm.Share(0.4, 0, 0.6, Half), 9);

    [Fact]
    public void InAStormOnlyThePlaceIsEased() =>
        Assert.Equal(Calm.Share(0.6, 0, 0, Half), Calm.Share(0.6 - 0.3, 0, 0.3, Half), 9);
}
