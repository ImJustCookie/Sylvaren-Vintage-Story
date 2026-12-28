using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class RunePlaceTests
{
    static (Wood Wood, Leaves Leaves, HeartPlace Heart, IReadOnlyList<RunePlace> Places) Tree(int seed, int height)
    {
        var tree = new Skeleton(seed);
        var wood = new Wood(tree, height);
        var leaves = new Leaves(wood);
        var heart = HeartPlace.Facing(HeartPlace.FacingOf(tree), wood, leaves).First();
        return (wood, leaves, heart, RunePlace.Find(wood.Logs, heart, Reserve.Places(height), at => !leaves.Blocks.Contains(at)));
    }

    static IEnumerable<(int X, int Y, int Z)> Blocks(RunePlace place, (int X, int Y, int Z) side) =>
        from right in Enumerable.Range(0, place.Size)
        from up in Enumerable.Range(0, place.Size)
        select (place.At.X + side.Z * right, place.At.Y + up, place.At.Z - side.X * right);

    [Theory]
    [InlineData(10)]
    [InlineData(18)]
    [InlineData(28)]
    [InlineData(40)]
    [InlineData(54)]
    [InlineData(70)]
    public void EveryTreeHasRoomForItsRunes(int height) => Parallel.For(1, 13, seed =>
    {
        var (wood, leaves, heart, places) = Tree(seed, height);
        Assert.Equal(Reserve.Places(height), places.Count);
        var blocks = places.SelectMany(place => Blocks(place, heart.Side)).ToList();
        Assert.Equal(blocks.Count, blocks.Distinct().Count());
        Assert.Empty(blocks.Intersect(heart.Blocks));
        Assert.All(blocks, block =>
        {
            Assert.Contains(block, wood.Logs);
            Assert.DoesNotContain(Cell.Beside(block, heart.Side), wood.Logs);
            Assert.DoesNotContain(Cell.Beside(block, heart.Side), leaves.Blocks);
        });
        // beside the heart, not all over the trunk
        Assert.All(places, place => Assert.True(heart.Blocks.Min(part => Math.Abs(part.X - place.At.X) + Math.Abs(part.Y - place.At.Y) + Math.Abs(part.Z - place.At.Z)) <= 5));
    });

    [Fact]
    public void AlwaysTheSamePlaces() => Assert.Equal(Tree(7, 40).Places, Tree(7, 40).Places);

    [Fact]
    public void NoneWhereSomethingIsInTheWay()
    {
        var (wood, _, heart, _) = Tree(7, 40);
        Assert.Empty(RunePlace.Find(wood.Logs, heart, 4, _ => false));
    }
}
