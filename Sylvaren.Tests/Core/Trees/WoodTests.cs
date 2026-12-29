using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class WoodTests
{
    static readonly int[] heights = [10, 18, 28, 40, 54, 70];
    static readonly Wood[][] trees = [.. Enumerable.Range(1, 20).Select(seed => new Skeleton(seed)).Select(tree => heights.Select(height => new Wood(tree, height)).ToArray())];

    static IEnumerable<Wood> All => trees.SelectMany(ages => ages);

    [Fact]
    public void AllTheWoodHoldsToTheFoot() => Assert.All(All, wood =>
    {
        Assert.Equal(wood.Logs.Count, Held(wood.Logs));
        Assert.Equal(wood.Logs.Count + wood.Twigs.Count, Held(wood.Logs.Union(wood.Twigs).ToHashSet()));
    });

    [Fact]
    public void ABlockIsALogOrATwig() => Assert.All(All, wood => Assert.False(wood.Logs.Overlaps(wood.Twigs)));

    [Fact]
    public void ATreeKeepsGrowing() => Assert.All(trees, ages =>
    {
        for (int i = 1; i < ages.Length; i++)
        {
            Assert.True(ages[i].Logs.Count > ages[i - 1].Logs.Count);
            Assert.True(Top(ages[i]) > Top(ages[i - 1]));
        }
    });

    [Fact]
    public void ATreeStaysUnderItsHeight() => Assert.All(trees, ages =>
    {
        for (int i = 0; i < ages.Length; i++) Assert.InRange(Top(ages[i]), heights[i] * 0.7f, heights[i]);
    });

    static int Top(Wood wood) => wood.Logs.Concat(wood.Twigs).Max(block => block.Y);

    static int Held(IReadOnlySet<(int X, int Y, int Z)> wood) => Cell.Reached([(0, 0, 0)], wood.Contains).Count;
}
