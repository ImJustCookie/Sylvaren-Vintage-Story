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
        return (height, wood, leaves, HeartPlace.OtherPlaces(wood, leaves));
    }

    [Fact]
    public void EveryTreeHasAPlaceForItsHeart() => Assert.All(trees, tree => Assert.NotEmpty(tree.Places));

    [Fact]
    public void AHandReachesItFromTheGround() => Assert.All(trees, tree => Assert.All(tree.Places, place => Assert.InRange(place.Lowest, 1, HeartPlace.HighestInReach(tree.Height))));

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

    [Theory]
    [InlineData(1, 10.5, 8.5, true)]
    [InlineData(1, 11.4, 8.5, false)]
    [InlineData(1, 10.5, 6.5, false)]
    [InlineData(1, 10.5, 11.5, false)]
    [InlineData(2, 11, 8.5, true)]
    [InlineData(2, 10, 8.5, false)]
    [InlineData(4, 12, 8.5, true)]
    public void ItIsFacedFromStraightAhead(int width, double x, double z, bool isFaced)
    {
        Assert.Equal(isFaced, new HeartPlace((10, 5, 10), (0, 0, -1), width).IsFacedFrom(21 - x, 4, z));
        Assert.Equal(isFaced, new HeartPlace((10, 5, 10), (0, 0, 1), width).IsFacedFrom(x, 4, 21 - z));
    }

    [Theory]
    [InlineData(1, 4, true)]
    [InlineData(1, 3, false)]
    [InlineData(1, 5, true)]
    [InlineData(1, 6, false)]
    [InlineData(4, 3, true)]
    [InlineData(4, 2, false)]
    [InlineData(4, 7, true)]
    [InlineData(4, 8, false)]
    public void ItIsFacedFromItsOwnHeight(int width, double feet, bool isFaced) =>
        Assert.Equal(isFaced, new HeartPlace((10, 5, 10), (0, 0, 1), width).IsFacedFrom(width == 4 ? 11 : 10.5, feet, 12.5));

    [Fact]
    public void TheSameTreeHasTheSamePlaces() => Assert.Equal(trees[5].Places, Grow(1, 70).Item4);

    static readonly Func<int, int, int?>[] lands =
    [
        (_, _) => 0,
        (x, z) => Math.Clamp((x + z) / 4, -Footing.DeepestFoot, Footing.HighestRoot - 1),
        (x, z) => (int)Math.Floor(Math.Sin(x * 0.5) * 1.4 + Math.Cos(z * 0.6) * 1.4 - 1.39),
    ];

    static readonly HeartPlace[][] lives = [.. from seed in Enumerable.Range(1, 10) from land in lands select Growth.Heights.Select(height => new Wood(new Skeleton(seed), height).OnGround(land).Heart!).ToArray()];

    [Fact]
    public void ItNeverTurnsAsTheTreeGrows() => Assert.All(lives, life => Assert.Single(life.Select(heart => heart.Side).Distinct()));

    [Fact]
    public void ItGrowsWithTheTree() => Assert.All(lives, life =>
    {
        Assert.All(life.Zip(life.Skip(1)), next => Assert.True(next.Second.Width >= next.First.Width));
        Assert.Equal([1, 2, 3, 4], new[] { life[0].Width, life[2].Width, life[4].Width, life[5].Width });
    });

    [Fact]
    public void ItIsInTheMiddleOfTheTrunk()
    {
        var asides = trees.Select(tree =>
        {
            var heart = tree.Wood.Heart!;
            int Right(Spot at) => at.X * heart.Side.Z - at.Z * heart.Side.X;
            var trunk = heart.Blocks.Select(at => at.Y).Distinct().Select(y => tree.Wood.Trunk.Where(log => log.Y == y).Select(Right).ToList());
            return Math.Abs(heart.Blocks.Average(Right) - trunk.Average(row => (row.Min() + row.Max()) / 2.0));
        }).ToList();
        Assert.True(asides.Average() < 0.35);
        Assert.True(asides.Max() <= 1.5);
    }

    [Fact]
    public void ItIsNotDownInTheGrass() => Assert.All(trees, tree => Assert.InRange(tree.Wood.Heart!.Lowest, 1, HeartPlace.HighestInReach(tree.Height)));

    [Fact]
    public void ItKeepsItsSideWhenTheLandChanges() => Assert.All(Cell.Sides.Where(side => side.Y == 0), side =>
        Assert.Equal(side, new Wood(new Skeleton(4), 54).OnGround(lands[2], side).Heart!.Side));
}
