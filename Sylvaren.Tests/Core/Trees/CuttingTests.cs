using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class CuttingTests
{
    static double With(params (Life Life, string Kind, int Count)[] living) =>
        Cutting.ChanceToRoot(new(living.ToDictionary(some => (some.Life, some.Kind), some => some.Count)));

    [Fact]
    public void BareLandIsSeldomEnough() => Assert.Equal(0.1, With(), 6);

    [Fact]
    public void AnOakAlwaysIs() => Assert.Equal(1, With((Life.Tree, "oak", 600)), 6);

    [Fact]
    public void ASmallMeadowAlwaysIs() => Assert.Equal(1, With((Life.Flower, "catmint", 10), (Life.WildPlant, "eaglefern", 10)), 6);

    [Fact]
    public void AFewFlowersHelp() => Assert.InRange(With((Life.Flower, "catmint", 5)), 0.2, 0.5);

    [Fact]
    public void AForestIsNoSurerThanSure() => Assert.Equal(1, With((Life.Tree, "oak", 9999), (Life.Tree, "pine", 9999)), 6);
}
