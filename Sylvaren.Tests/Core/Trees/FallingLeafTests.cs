using System.Numerics;
using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class FallingLeafTests
{
    static FallingLeaf After(float seconds, double wind = 0)
    {
        var leaf = new FallingLeaf(0, 40, 0, 1, 1.5f);
        for (float passed = 0; passed < seconds; passed += 0.05f) leaf.Advance(0.05f, wind, 0);
        return leaf;
    }

    [Fact]
    public void ItFallsSlowly() => Assert.InRange(After(10).Y, 26, 32);

    [Fact]
    public void TheWindTakesIt() => Assert.True(After(10, 0.5).X > After(10).X + 5);

    [Fact]
    public void OnceDownItLiesStillAndFlat()
    {
        var leaf = After(10);
        leaf.LandOn(3);
        var (x, z) = (leaf.X, leaf.Z);
        leaf.Advance(2, 1, 1);
        Assert.Equal((x, 3.015, z), (leaf.X, leaf.Y, leaf.Z));
        Assert.Equal(0, leaf.Axes().Across.Y);
        Assert.Equal(0, leaf.Axes().Along.Y);
    }

    [Fact]
    public void ItGoesAfterAWhile()
    {
        var leaf = After(10);
        leaf.LandOn(3);
        leaf.Advance(6.5f, 0, 0);
        Assert.InRange(leaf.Size, 0.1f, 0.9f);
        Assert.False(leaf.IsGone);
        leaf.Advance(1, 0, 0);
        Assert.True(leaf.IsGone);
    }

    [Fact]
    public void ItKeepsItsShape() => Assert.All(Enumerable.Range(1, 40), second =>
    {
        var (across, along) = After(second).Axes();
        Assert.Equal(1, across.Length(), 3);
        Assert.Equal(1, along.Length(), 3);
        Assert.Equal(0, Vector3.Dot(across, along), 3);
    });
}
