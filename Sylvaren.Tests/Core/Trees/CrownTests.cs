using System.Numerics;
using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class CrownTests
{
    static readonly Vector3 fork = new(0.1f, 0.28f, 0);
    static readonly Crown[] crowns = [.. Enumerable.Range(1, 40).Select(seed => new Crown(new Random(seed), fork))];

    [Fact]
    public void OneSeedIsAlwaysTheSameCrown() => Assert.Equal(crowns[6].Tips, new Crown(new Random(7), fork).Tips);

    [Fact]
    public void EveryTwigEndsSomewhereElse() => Assert.All(crowns, crown => Assert.Equal(Crown.TwigCount, crown.Tips.Distinct().Count()));

    [Fact]
    public void ItIsHalfADome() => Assert.All(crowns, crown =>
    {
        Assert.InRange(crown.Tips.Max(tip => tip.Y), 0.8f, 1);
        Assert.InRange(crown.Tips.Min(tip => tip.Y), 0.2f, 0.5f);
        Assert.All(crown.Tips, tip => Assert.InRange(new Vector2(tip.X - crown.Middle.X, tip.Z - crown.Middle.Z).Length(), 0, crown.Wide * 1.35f));
    });

    [Fact]
    public void TheFirstTwigsAreSpreadAllAround() => Assert.All(crowns, crown =>
    {
        var first = crown.Tips.Take(8).Select(tip => tip - crown.Middle).ToList();
        Assert.True(first.Any(way => way.X > 0.15f) && first.Any(way => way.X < -0.15f));
        Assert.True(first.Any(way => way.Z > 0.15f) && first.Any(way => way.Z < -0.15f));
    });
}
