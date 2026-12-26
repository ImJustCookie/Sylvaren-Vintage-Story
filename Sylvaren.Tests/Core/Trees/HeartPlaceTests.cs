using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class HeartPlaceTests
{
    static readonly int[] heights = [10, 18, 28, 40, 54, 70];
    static readonly (int Height, Wood Wood, Leaves Leaves, IReadOnlyList<HeartPlace> Places)[] trees = [.. Enumerable.Range(1, 8).SelectMany(seed => heights.Select(height => Grow(seed, height)))];

    static (int, Wood, Leaves, IReadOnlyList<HeartPlace>) Grow(int seed, int height)
    {
        var wood = new Wood(new Skeleton(seed), height);
        var leaves = new Leaves(wood);
        return (height, wood, leaves, HeartPlace.Find(wood, leaves));
    }

    [Fact]
    public void EveryTreeHasAPlaceForItsHeart() => Assert.All(trees, tree => Assert.NotEmpty(tree.Places));

    [Fact]
    public void AHeartSitsOnBareBark() => Assert.All(trees, tree => Assert.All(tree.Places, place =>
    {
        Assert.Equal(place.Width * place.Width, place.Blocks.Distinct().Count());
        Assert.All(place.Blocks, block =>
        {
            var ahead = Cell.Beside(block, place.Side);
            Assert.Contains(block, tree.Wood.Logs);
            Assert.False(tree.Wood.Logs.Contains(ahead) || tree.Wood.Twigs.Contains(ahead) || tree.Leaves.Blocks.Contains(ahead));
        });
    }));

    [Fact]
    public void AHeartGrowsWithItsTree() => Assert.All(trees, tree =>
    {
        int width = tree.Places[0].Width;
        // two by two would be off centre on a trunk three wide
        if (tree.Height <= 28) Assert.InRange(width, 1, 2);
        else if (tree.Height == 40) Assert.InRange(width, 2, 3);
        else if (tree.Height == 54) Assert.Equal(3, width);
        else Assert.Equal(4, width);
    });

    [Fact]
    public void TheSameTreeHasTheSamePlaces() => Assert.Equal(trees[5].Places, Grow(1, 70).Item4);
}
