using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class SwimTests
{
    [Fact]
    public void BesideItsCasterItFloatsStill() => Assert.Equal((0, 0, 0), Swim.StepToward(1, 0.2, 0.5, 1.5, 0.04));

    [Fact]
    public void ItHeadsStraightForItsCaster()
    {
        var (x, _, z) = Swim.StepToward(3, 0, 4, 1.5, 0.05);
        Assert.Equal(0.03, x, 9);
        Assert.Equal(0.04, z, 9);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(12)]
    public void ItKeepsOnePace(double far)
    {
        var (x, _, z) = Swim.StepToward(far, 0, 0, 1.5, 0.04);
        Assert.Equal(0.04, System.Math.Sqrt(x * x + z * z), 9);
    }

    [Fact]
    public void CloseByItStillRisesToItsCaster()
    {
        var (x, y, z) = Swim.StepToward(0.5, 2, 0, 1.5, 0.04);
        Assert.Equal((0, 0.04, 0), (x, y, z));
    }

    [Fact]
    public void ItEasesInAsItGetsLevel() => Assert.Equal(-0.02, Swim.StepToward(0, -0.5, 0, 1.5, 0.04).Y, 9);
}
