using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class LeavesTests
{
    static readonly int[] heights = [10, 18, 28, 40, 54, 70];
    // tree 135 once had a leaf in the air
    static readonly (int Height, Wood Wood, Leaves Leaves)[] trees = [.. new[] { 1, 2, 3, 4, 5, 6, 135 }.SelectMany(seed => heights.Select(height => Grow(seed, height)))];

    static (int, Wood, Leaves) Grow(int seed, int height)
    {
        var wood = new Wood(new Skeleton(seed), height);
        return (height, wood, new Leaves(wood));
    }

    [Fact]
    public void OneSeedAlwaysHasTheSameLeaves() => Assert.True(Grow(3, 40).Item3.Blocks.SetEquals(trees.Single(tree => tree.Height == 40 && tree.Wood.Seed == 3).Leaves.Blocks));

    [Fact]
    public void LeavesNeverReplaceWood() => Assert.All(trees, tree =>
    {
        Assert.False(tree.Leaves.Blocks.Overlaps(tree.Wood.Logs));
        Assert.False(tree.Leaves.Blocks.Overlaps(tree.Wood.Twigs));
    });

    [Fact]
    public void NoLeafFloats() => Assert.All(trees, tree =>
    {
        var held = tree.Wood.Logs.Concat(tree.Wood.Twigs).ToHashSet();
        int wood = held.Count;
        var next = new Queue<(int X, int Y, int Z)>(held);
        while (next.TryDequeue(out var b))
            foreach (var near in new[] { (b.X + 1, b.Y, b.Z), (b.X - 1, b.Y, b.Z), (b.X, b.Y + 1, b.Z), (b.X, b.Y - 1, b.Z), (b.X, b.Y, b.Z + 1), (b.X, b.Y, b.Z - 1) })
                if (tree.Leaves.Blocks.Contains(near) && held.Add(near)) next.Enqueue(near);
        Assert.Equal(tree.Leaves.Blocks.Count, held.Count - wood);
    });

    [Fact]
    public void EveryTwigEndsInLeaves() => Assert.All(trees, tree => Assert.All(tree.Wood.Tips, tip =>
        Assert.Contains(tree.Leaves.Blocks, leaf => Math.Abs(leaf.X - tip.At.X) < 4 && Math.Abs(leaf.Y - tip.At.Y) < 5 && Math.Abs(leaf.Z - tip.At.Z) < 4)));

    [Fact]
    public void AnyTreeCanBeWalkedUnder() => Assert.All(trees, tree => Assert.True(tree.Leaves.Blocks.Min(leaf => leaf.Y) >= 2));
}
