using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class CrownLightTests
{
    static readonly (Wood Wood, Leaves Leaves, CrownLight Glow)[] trees = [.. Enumerable.Range(1, 5).SelectMany(seed => new[] { 10, 18, 28, 40, 54, 70 }.Select(height => Grow(seed, height)))];

    static (Wood, Leaves, CrownLight) Grow(int seed, int height)
    {
        var wood = new Wood(new Skeleton(seed), height);
        var leaves = new Leaves(wood);
        return (wood, leaves, new CrownLight(wood, leaves));
    }

    [Fact]
    public void OnlyLeavesGlow() => Assert.All(trees, tree => Assert.True(tree.Glow.Blocks.IsSubsetOf(tree.Leaves.Blocks)));

    [Fact]
    public void NoLeafIsLeftInTheDark() => Assert.All(trees, tree => Assert.True(tree.Leaves.Blocks.Min(tree.Glow.LightAt) >= CrownLight.Dimmest));

    [Fact]
    public void FewLeavesGlow() => Assert.All(trees, tree => Assert.InRange(tree.Glow.Blocks.Count, 1, tree.Leaves.Blocks.Count / 10));

    [Fact]
    public void LightFadesFromTheGlowingLeaves() => Assert.All(trees, tree => Assert.All(tree.Leaves.Blocks, leaf =>
    {
        int light = tree.Glow.LightAt(leaf);
        if (tree.Glow.Blocks.Contains(leaf)) Assert.Equal(CrownLight.Level, light);
        else Assert.Equal(light, Cell.Around(leaf).Where(near => !tree.Wood.Logs.Contains(near)).Max(near => tree.Glow.LightAt(near) - (tree.Leaves.Blocks.Contains(near) || tree.Wood.Twigs.Contains(near) ? 2 : 1)));
    }));
}
